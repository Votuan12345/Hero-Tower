// Cỡ sau ảnh test dựng lại: vòng sóng nòng A/B/Trap scale 1.0, xoáy tụ lực root 3.5. Idempotent.
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Gun_Chrono.asset");
foreach (var seq in new[] { w.attackA, w.attackB, w.attackTrap })
    foreach (var e in seq.steps[0].releaseVfxEvents) e.localScale = UnityEngine.Vector3.one;
UnityEditor.EditorUtility.SetDirty(w);
const string P = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Gun/Gun_Charge_Chrono.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(P);
root.transform.localScale = UnityEngine.Vector3.one * 3.5f;
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, P); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
UnityEditor.AssetDatabase.SaveAssets();
return "ok";
