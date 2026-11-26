// Chạy SAU theme4_levels_31_40_copy.cs. Áp Theme4 cho DB TapJoy slot 31–40:
// - Slot dùng Level_XX_TJ riêng → copy thành Level_XX_TJ_T4 (giữ khác biệt TJ), trỏ MapGraph_Layout_XX_T4, quái → Nấm, Nam/Map4.
// - Slot 35/40 (dùng chung Level_35_P1/Level_40_P1 với Normal) → trỏ cùng bản _T4 của DB Normal.
var log = new System.Text.StringBuilder();
string step = "load";
try {
const string DataDir = "Assets/_Game/Data/Theme4Test";
var enemyMap = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyThemeConversionMapSO>("Assets/_Game/Data/Configs/Create Map/ConverTheme/EnemyThemeConversionMap.asset");
var dbN = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Level.LevelDatabaseSO>("Assets/_Game/Data/Configs/LevelDatabase_Normal.asset");
var dbT = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Level.LevelDatabaseSO>("Assets/_Game/Data/Configs/LevelDatabase_TapJoy.asset");
var nam = HeroTower.Shared.EnemyTheme.Nam;
var enemyGroup = new System.Collections.Generic.Dictionary<HeroTower.Entities.EnemyDataSO, EnemyConversionGroup>();
foreach (var g in enemyMap.groups) foreach (var v in g.variants) if (v.data != null && !enemyGroup.ContainsKey(v.data)) enemyGroup[v.data] = g;

var sdb = new UnityEditor.SerializedObject(dbT);
var levels = sdb.FindProperty("levels");
for (int i = 31; i <= 40; i++)
{
    step = "level " + i;
    var src = dbT.GetConfig(i - 1);
    var normal = dbN.GetConfig(i - 1);
    if (src.name.EndsWith("_T4")) { log.AppendLine("TJ" + i + " already T4, skip"); continue; }
    if (!normal.name.EndsWith("_T4")) { log.AppendLine("TJ" + i + " Normal slot not T4 — run theme4_levels_31_40_copy.cs first"); continue; }

    HeroTower.Level.LevelConfigSO dst;
    if (src.name + "_T4" == normal.name)
    {
        dst = normal;
        log.AppendLine("TJ" + i + ": shared config " + src.name + " → " + dst.name);
    }
    else
    {
        var newPath = DataDir + "/Levels/" + src.name + "_T4.asset";
        UnityEditor.AssetDatabase.CopyAsset(UnityEditor.AssetDatabase.GetAssetPath(src), newPath);
        dst = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Level.LevelConfigSO>(newPath);
        var graph = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Map.MapGraphSO>(DataDir + "/MapGraphs/" + src.mapGraphSO.name + "_T4.asset");
        if (graph == null) { log.AppendLine("TJ" + i + " !! missing graph copy for " + src.mapGraphSO.name); continue; }
        dst.mapGraphSO = graph;
        int conv = 0;
        foreach (var sc in dst.spawnConfigs)
        {
            if (sc?.entities == null) continue;
            foreach (var e in sc.entities)
            {
                if (!(e?.data is HeroTower.Entities.EnemyDataSO se)) continue;
                HeroTower.Entities.EnemyDataSO to = null;
                if (enemyGroup.TryGetValue(se, out var g)) foreach (var v in g.variants) if (v.theme == nam && v.data != null) { to = v.data; break; }
                if (to == null) { log.AppendLine("  !! " + dst.name + " node " + sc.nodeId + ": no Nam mapping for " + se.name); continue; }
                e.data = to; conv++;
            }
        }
        dst.enemyTheme = nam;
        dst.mapType = HeroTower.Shared.MapType.Map4;
        UnityEditor.EditorUtility.SetDirty(dst);
        log.AppendLine("TJ" + i + ": " + dst.name + " enemies " + conv + " graph " + graph.name);
    }
    levels.GetArrayElementAtIndex(i - 1).objectReferenceValue = dst;
}
sdb.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.AssetDatabase.SaveAssets();
} catch (System.Exception ex) { log.AppendLine("FAIL at " + step + ": " + ex); }
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/82dfe98d-d6c0-4e78-8518-bba2a9d45611/scratchpad/theme4_tj.log", log.ToString());
return log.ToString();
