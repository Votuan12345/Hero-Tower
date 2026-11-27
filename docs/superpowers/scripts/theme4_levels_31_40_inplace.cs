// Chốt Theme4 lâu dài cho Level 31–40 (Normal + TapJoy) — SỬA TRỰC TIẾP config/graph gốc, map dùng prefab riêng ở Prefabs/Maps/Theme4 (*_T4).
// Chạy sau theme4_levels_31_40_copy(.cs/_tj.cs) + _ambush.cs (cần prefab _T4 + graph _T4 để lấy reference prefab).
// - Config gốc (Level_XX, Level_XX_TJ, Level_35/40_P1..P3): quái → Nấm, trap phục kích → Trap_Nam_I_Ambush, ambush override → Nấm, enemyTheme=Nam, mapType=Map4.
// - Graph gốc: mapPrefabReference + mapPrefabEditor → prefab _T4 (lấy từ graph _T4 tương ứng).
// - DB Normal/TapJoy slot 31–40 → config gốc. Sau đó xoá thư mục Data/Theme4Test.
var log = new System.Text.StringBuilder();
string step = "load";
try {
const string DataDir = "Assets/_Game/Data/Theme4Test";
const string TrapDir = "Assets/_Game/Data/Configs/Items/Reward/LevelReward/ChestTrap/";
var enemyMap = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyThemeConversionMapSO>("Assets/_Game/Data/Configs/Create Map/ConverTheme/EnemyThemeConversionMap.asset");
var namTrap = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EntityDataSO>(TrapDir + "Trap_Nam_I_Ambush.asset");
var oldTraps = new System.Collections.Generic.HashSet<UnityEngine.Object>();
foreach (var n in new[] { "Goblin", "Demon", "Skeleton" }) oldTraps.Add(UnityEditor.AssetDatabase.LoadMainAssetAtPath(TrapDir + "Trap_" + n + "_I_Ambush.asset"));
var nam = HeroTower.Shared.EnemyTheme.Nam;
var enemyGroup = new System.Collections.Generic.Dictionary<HeroTower.Entities.EnemyDataSO, EnemyConversionGroup>();
foreach (var g in enemyMap.groups) foreach (var v in g.variants) if (v.data != null && !enemyGroup.ContainsKey(v.data)) enemyGroup[v.data] = g;
System.Func<HeroTower.Entities.EnemyDataSO, HeroTower.Entities.EnemyDataSO> toNam = src =>
{
    if (src == null || !enemyGroup.TryGetValue(src, out var g)) return null;
    foreach (var v in g.variants) if (v.theme == nam && v.data != null) return v.data;
    return null;
};
if (namTrap == null) throw new System.Exception("missing Trap_Nam_I_Ambush");

var done = new System.Collections.Generic.HashSet<HeroTower.Level.LevelConfigSO>();
System.Action<HeroTower.Level.LevelConfigSO> convert = null;
convert = cfg =>
{
    if (cfg == null || !done.Add(cfg)) return;
    step = cfg.name;
    int en = 0, tr = 0, ov = 0, miss = 0;
    foreach (var sc in cfg.spawnConfigs)
    {
        if (sc?.entities == null) continue;
        foreach (var e in sc.entities)
        {
            if (e == null) continue;
            if (e.data is HeroTower.Entities.EnemyDataSO se)
            {
                var to = se.name.Contains("Nam") ? se : toNam(se);
                if (to == null) { miss++; log.AppendLine("  !! " + cfg.name + " node " + sc.nodeId + ": no Nam mapping for " + se.name); }
                else if (to != se) { e.data = to; en++; }
            }
            else if (e.data != null && oldTraps.Contains(e.data)) { e.data = namTrap; tr++; }
            var a = e.rewardRoomAmbushEnemyDataOverride;
            if (a != null) { var to = toNam(a); if (to != null && to != a) { e.rewardRoomAmbushEnemyDataOverride = to; ov++; } }
        }
    }
    cfg.enemyTheme = nam;
    cfg.mapType = HeroTower.Shared.MapType.Map4;
    UnityEditor.EditorUtility.SetDirty(cfg);

    var graph = cfg.mapGraphSO;
    var t4Graph = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Map.MapGraphSO>(DataDir + "/MapGraphs/" + graph.name + "_T4.asset");
    string gmsg;
    if (t4Graph != null)
    {
        var so = new UnityEditor.SerializedObject(graph);
        var src = new UnityEditor.SerializedObject(t4Graph);
        so.FindProperty("mapPrefabReference").FindPropertyRelative("m_AssetGUID").stringValue = src.FindProperty("mapPrefabReference").FindPropertyRelative("m_AssetGUID").stringValue;
        so.FindProperty("mapPrefabEditor").objectReferenceValue = src.FindProperty("mapPrefabEditor").objectReferenceValue;
        so.ApplyModifiedPropertiesWithoutUndo();
        gmsg = graph.name + " → " + UnityEditor.AssetDatabase.GUIDToAssetPath(graph.MapPrefabReference.AssetGUID).Replace("Assets/_Game/Prefabs/Maps/", "");
    }
    else gmsg = graph.name + " (prefab giữ nguyên: " + UnityEditor.AssetDatabase.GUIDToAssetPath(graph.MapPrefabReference.AssetGUID).Replace("Assets/_Game/Prefabs/Maps/", "") + ")";
    log.AppendLine("  " + cfg.name + ": enemies " + en + ", traps " + tr + ", ambushOv " + ov + (miss > 0 ? ", MISS " + miss : "") + " | " + gmsg);
    foreach (var p in cfg.nextPhases) convert(p);
};

var dbPaths = new[] { "Assets/_Game/Data/Configs/LevelDatabase_Normal.asset", "Assets/_Game/Data/Configs/LevelDatabase_TapJoy.asset" };
for (int d = 0; d < 2; d++)
{
    var sdb = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(dbPaths[d]));
    var levels = sdb.FindProperty("levels");
    log.AppendLine(System.IO.Path.GetFileNameWithoutExtension(dbPaths[d]));
    for (int i = 31; i <= 40; i++)
    {
        step = dbPaths[d] + " " + i;
        string orig;
        if (i == 35 || i == 40) orig = "Assets/_Game/Data/MultiPhase Map/Phase 1/Levels/Level_" + i + "_P1.asset";
        else if (d == 0) orig = "Assets/_Game/Data/Configs/Normal/Levels/Level_" + i + ".asset";
        else orig = "Assets/_Game/Data/Configs/TapJoy/Levels/Level_" + i + "_TJ.asset";
        var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Level.LevelConfigSO>(orig);
        if (cfg == null) throw new System.Exception("missing " + orig);
        convert(cfg);
        levels.GetArrayElementAtIndex(i - 1).objectReferenceValue = cfg;
    }
    sdb.ApplyModifiedPropertiesWithoutUndo();
}
UnityEditor.AssetDatabase.SaveAssets();

step = "delete";
var leftover = new System.Collections.Generic.List<string>();
foreach (var guid in UnityEditor.AssetDatabase.FindAssets("", new[] { DataDir }))
{
    var p = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
    foreach (var dep in new[] { dbPaths[0], dbPaths[1] })
        if (System.Array.IndexOf(UnityEditor.AssetDatabase.GetDependencies(dep, false), p) >= 0) leftover.Add(p);
}
if (leftover.Count == 0) { UnityEditor.AssetDatabase.DeleteAsset(DataDir); log.AppendLine("Deleted " + DataDir); }
else log.AppendLine("NOT deleted, still referenced: " + string.Join(", ", leftover));
} catch (System.Exception ex) { log.AppendLine("FAIL at " + step + ": " + ex); }
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/82dfe98d-d6c0-4e78-8518-bba2a9d45611/scratchpad/theme4_inplace.log", log.ToString());
return log.ToString();
