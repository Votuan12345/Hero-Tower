// Bổ sung cho Theme4Test: quái phục kích trong rương bẫy → Nấm.
// - Tạo Trap_Nam_I_Ambush (copy Trap_Goblin_I_Ambush, ambushEnemyData = Enemy_Nam_1).
// - Mọi config trong Data/Theme4Test/Levels: entity Trap_*_I_Ambush → Trap_Nam_I_Ambush; rewardRoomAmbushEnemyDataOverride → bản Nấm theo EnemyThemeConversionMap.
var log = new System.Text.StringBuilder();
string step = "trap";
try {
const string TrapDir = "Assets/_Game/Data/Configs/Items/Reward/LevelReward/ChestTrap/";
var namTrapPath = TrapDir + "Trap_Nam_I_Ambush.asset";
var nam1 = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Enemies/Enemy_Nam_1.asset");
if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(namTrapPath) == null)
    UnityEditor.AssetDatabase.CopyAsset(TrapDir + "Trap_Goblin_I_Ambush.asset", namTrapPath);
var namTrap = UnityEditor.AssetDatabase.LoadMainAssetAtPath(namTrapPath);
var st = new UnityEditor.SerializedObject(namTrap);
st.FindProperty("entityId").stringValue = "Trap_Nam_I_Ambush";
st.FindProperty("displayName").stringValue = "Trap_Nam_I_Ambush";
st.FindProperty("ambushEnemyData").objectReferenceValue = nam1;
st.ApplyModifiedPropertiesWithoutUndo();
var oldTraps = new System.Collections.Generic.HashSet<UnityEngine.Object>();
foreach (var n in new[] { "Goblin", "Demon", "Skeleton" }) oldTraps.Add(UnityEditor.AssetDatabase.LoadMainAssetAtPath(TrapDir + "Trap_" + n + "_I_Ambush.asset"));

step = "map";
var enemyMap = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyThemeConversionMapSO>("Assets/_Game/Data/Configs/Create Map/ConverTheme/EnemyThemeConversionMap.asset");
var nam = HeroTower.Shared.EnemyTheme.Nam;
var enemyGroup = new System.Collections.Generic.Dictionary<HeroTower.Entities.EnemyDataSO, EnemyConversionGroup>();
foreach (var g in enemyMap.groups) foreach (var v in g.variants) if (v.data != null && !enemyGroup.ContainsKey(v.data)) enemyGroup[v.data] = g;

foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:LevelConfigSO", new[] { "Assets/_Game/Data/Theme4Test/Levels" }))
{
    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
    step = path;
    var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Level.LevelConfigSO>(path);
    int traps = 0, overrides = 0;
    foreach (var sc in cfg.spawnConfigs)
    {
        if (sc?.entities == null) continue;
        foreach (var e in sc.entities)
        {
            if (e == null) continue;
            if (e.data != null && oldTraps.Contains(e.data)) { e.data = (HeroTower.Entities.EntityDataSO)namTrap; traps++; }
            var ov = e.rewardRoomAmbushEnemyDataOverride;
            if (ov != null && enemyGroup.TryGetValue(ov, out var g))
            {
                foreach (var v in g.variants) if (v.theme == nam && v.data != null) { if (v.data != ov) { e.rewardRoomAmbushEnemyDataOverride = v.data; overrides++; } break; }
            }
        }
    }
    if (traps + overrides > 0) { UnityEditor.EditorUtility.SetDirty(cfg); log.AppendLine(cfg.name + ": traps " + traps + ", ambush overrides " + overrides); }
}
UnityEditor.AssetDatabase.SaveAssets();
} catch (System.Exception ex) { log.AppendLine("FAIL at " + step + ": " + ex); }
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/82dfe98d-d6c0-4e78-8518-bba2a9d45611/scratchpad/theme4_ambush.log", log.ToString());
return log.ToString();
