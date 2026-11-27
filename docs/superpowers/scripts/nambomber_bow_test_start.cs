// Test thật Nam_Bomber (bản cung): Node_2 (kề chỗ xuất phát) cũng thành Nam Bomber 200. Copy Level_33 → Level_NamBomberTest (Goblin Bomber → Nam Bomber, chỉ trong bản copy), rồi Play qua tab Test của Level Authoring.
// Xoá asset test sau khi xong: Assets/_Game/Data/Configs/Normal/Levels/Level_NamBomberTest.asset
var src = "Assets/_Game/Data/Configs/Normal/Levels/Level_33.asset";
var dst = "Assets/_Game/Data/Configs/Normal/Levels/Level_NamBomberTest.asset";
UnityEditor.AssetDatabase.DeleteAsset(dst);
UnityEditor.AssetDatabase.CopyAsset(src, dst);
var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Level.LevelConfigSO>(dst);
var goblin = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Enemies/Enemy_Goblin_Bomber.asset");
var nam = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Enemies/Enemy_Nam_Bomber.asset");
int n = 0;
var nodeTwo = cfg.spawnConfigs.Find(x => x.nodeId == "Node_2"); nodeTwo.entities[0].data = nam; nodeTwo.entities[0].powerOverride = 200;
foreach (var sc in cfg.spawnConfigs)
    foreach (var en in sc.entities)
        if (en.data == goblin) { en.data = nam; n++; }
UnityEditor.EditorUtility.SetDirty(cfg);
UnityEditor.AssetDatabase.SaveAssets();
var m = typeof(HeroTower.Editor.LevelTestTab).GetMethod("StartTest", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
m.Invoke(null, new object[] { cfg, false });
return "replaced " + n + ", test started";
