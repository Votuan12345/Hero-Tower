// Test thật Boss/MiniBoss Nấm (SO lấy từ scratchpad/boss_so.txt, mặc định Boss_Nam): copy Level_3 → Level_BossNamTest (Boss_Goblin → Boss_Nam, chỉ trong bản copy), rồi Play qua tab Test của Level Authoring.
// Xoá asset test sau khi xong: Assets/_Game/Data/Configs/Normal/Levels/Level_BossNamTest.asset
var src = "Assets/_Game/Data/Configs/Normal/Levels/Level_3.asset";
var dst = "Assets/_Game/Data/Configs/Normal/Levels/Level_BossNamTest.asset";
UnityEditor.AssetDatabase.DeleteAsset(dst);
UnityEditor.AssetDatabase.CopyAsset(src, dst);
var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Level.LevelConfigSO>(dst);
var goblin = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Boss/Boss_Goblin.asset");
var S = "C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/faa43cde-d71d-4333-bee3-09f4760d54e6/scratchpad/";
var soPath = System.IO.File.Exists(S + "boss_so.txt") ? System.IO.File.ReadAllText(S + "boss_so.txt").Trim() : "Assets/_Game/Data/Configs/Boss/Boss_Nam.asset";
var nam = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>(soPath);
int n = 0;
foreach (var sc in cfg.spawnConfigs)
    foreach (var en in sc.entities)
        if (en.data == goblin) { en.data = nam; n++; }
UnityEditor.EditorUtility.SetDirty(cfg);
UnityEditor.AssetDatabase.SaveAssets();
var m = typeof(HeroTower.Editor.LevelTestTab).GetMethod("StartTest", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
m.Invoke(null, new object[] { cfg, false });
return "replaced " + n + ", test started";
