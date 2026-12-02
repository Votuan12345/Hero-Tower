// Chỉnh nhịp VFX chém bổ Chrono (user 2026-12-02: VFX bắt đầu hơi sớm so với anim → dời muộn hơn, KHÔNG đổi tốc độ).
// Trả simulationSpeed về 1; dời slash / ground / hit / audio thêm Shift giây (hit trùng nổ đất). Chạy lại với Shift khác để chỉnh.
const float Speed = 1f;
const float Slash = 0.85f, Impact = 0.89f; // gốc 0.8 / 0.84; user chốt +0.05
var log = "";
foreach (var path in new[] {
    "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Sword/Chop3_Slash_Chrono.prefab",
    "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Sword/Chop4_Ground_Chrono.prefab" })
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) { var m = ps.main; m.simulationSpeed = Speed; }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset");
var step = w.attackA.steps.Find(s => s.animationName == "sword_attacks_1");
foreach (var h in step.hitEvents) h.delay = Impact;
foreach (var e in step.vfxEvents)
{
    if (e.vfxPrefab == null) continue;
    if (e.vfxPrefab.name.StartsWith("Chop3_Slash")) e.delay = Slash;
    else if (e.vfxPrefab.name.StartsWith("Chop4_Ground")) e.delay = Impact;
}
foreach (var a in step.audioEvents) a.delay = Impact - 0.6f; // tiếng nổ trong Explosive Arrow ở 0.6s
UnityEditor.EditorUtility.SetDirty(w);
UnityEditor.AssetDatabase.SaveAssets();
log += "hit=" + step.hitEvents[0].delay + " audio=" + step.audioEvents[0].delay + "; ";
foreach (var e in step.vfxEvents) log += e.vfxPrefab.name + "=" + e.delay + "; ";
return log;
