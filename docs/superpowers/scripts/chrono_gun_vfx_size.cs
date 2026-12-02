// Cỡ VFX súng Chrono sau ảnh test 1 (idempotent): tia sao nòng x2.2, vòng sóng Boss x1.3 (scale event), hit thường root 2.4.
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Gun_Chrono.asset");
foreach (var seq in new[] { w.attackA, w.attackB, w.attackTrap, w.attackC })
{
    if (seq == null || seq.steps.Count == 0) continue;
    var s = seq.steps[0];
    foreach (var e in s.releaseVfxEvents) e.localScale = UnityEngine.Vector3.one * 2.2f;
    if (s.finalReleaseVfxEvents != null) foreach (var e in s.finalReleaseVfxEvents) e.localScale = UnityEngine.Vector3.one * 1.3f;
}
UnityEditor.EditorUtility.SetDirty(w);
const string P = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Gun/Gun_Hit_Chrono.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(P);
root.transform.localScale = UnityEngine.Vector3.one * 2.4f;
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, P); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
UnityEditor.AssetDatabase.SaveAssets();
return "ok";
