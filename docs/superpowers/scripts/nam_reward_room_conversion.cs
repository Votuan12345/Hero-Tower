// Tạo Trap_Nam_II_Ambush (copy Trap_Goblin_II_Ambush, ambush = Enemy_Nam_2) và điền EnemyThemeConversionMap.rewardRoomGroups
// (Trap_I_Ambush: Goblin/Demon/Skeleton/Nam; Trap_II_Ambush: Goblin/Demon/Skeleton/Nam). Chạy lại được.
var log = new System.Text.StringBuilder();
string step = "trapII";
try {
const string R = "Assets/_Game/Data/Configs/Items/Reward/LevelReward/";
const string E = "Assets/_Game/Data/Configs/Enemies/";
var trapII = R + "PharaolTrap/Trap_Nam_II_Ambush.asset";
if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(trapII) == null)
    UnityEditor.AssetDatabase.CopyAsset(R + "PharaolTrap/Trap_Goblin_II_Ambush.asset", trapII);
var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(trapII));
so.FindProperty("entityId").stringValue = "Trap_Nam_II_Ambush";
so.FindProperty("displayName").stringValue = "Trap_Nam_II_Ambush";
so.FindProperty("ambushEnemyData").objectReferenceValue = UnityEditor.AssetDatabase.LoadMainAssetAtPath(E + "Enemy_Nam_2.asset");
so.ApplyModifiedPropertiesWithoutUndo();

step = "groups";
var map = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyThemeConversionMapSO>("Assets/_Game/Data/Configs/Create Map/ConverTheme/EnemyThemeConversionMap.asset");
map.rewardRoomGroups.Clear();
var themes = new[] { ("Goblin", HeroTower.Shared.EnemyTheme.Goblin), ("Demon", HeroTower.Shared.EnemyTheme.Demon), ("Skeleton", HeroTower.Shared.EnemyTheme.Skeleton), ("Nam", HeroTower.Shared.EnemyTheme.Nam) };
foreach (var (label, folder, tier) in new[] { ("Trap_I_Ambush", "ChestTrap", "I"), ("Trap_II_Ambush", "PharaolTrap", "II") })
{
    var g = new RewardRoomConversionGroup { label = label };
    foreach (var (n, t) in themes)
    {
        var room = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.RewardRoomDataSO>(R + folder + "/Trap_" + n + "_" + tier + "_Ambush.asset");
        if (room == null) { log.AppendLine("MISSING " + folder + "/Trap_" + n + "_" + tier); continue; }
        g.variants.Add(new RewardRoomThemeVariant { theme = t, data = room });
        log.AppendLine(label + " " + t + " = " + room.name + " (ambush " + (room.ambushEnemyData ? room.ambushEnemyData.name : "-") + ")");
    }
    map.rewardRoomGroups.Add(g);
}
UnityEditor.EditorUtility.SetDirty(map);
UnityEditor.AssetDatabase.SaveAssets();
} catch (System.Exception ex) { log.AppendLine("FAIL at " + step + ": " + ex); }
return log.ToString();
