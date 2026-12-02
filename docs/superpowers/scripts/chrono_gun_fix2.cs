// Súng Chrono sửa lần 2 (idempotent): đạn phóng từ đầu nòng (PlayerSpineAnimator.alwaysLaunchFromLaunchPoint + flyArrowTransform = 0),
// đạn chỉ còn Gun_Bolt (tắt Glow/Trail), tia sao nòng kéo sát nòng hơn.
const string Ps = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
var log = "";
{
    const string P = "Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(P);
    var psa = root.GetComponentInChildren<HeroTower.Player.PlayerSpineAnimator>(true);
    var so = new UnityEditor.SerializedObject(psa);
    var prop = so.FindProperty("alwaysLaunchFromLaunchPoint");
    if (prop == null) { UnityEditor.PrefabUtility.UnloadPrefabContents(root); return "field missing (not compiled?)"; }
    prop.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, P); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log += "hero flag; ";
}
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Gun_Chrono.asset");
w.flyArrowTransform.localPosition = UnityEngine.Vector3.zero;
w.flyArrowTransform.localRotation = UnityEngine.Vector3.zero;
UnityEditor.EditorUtility.SetDirty(w);
void Bullet(string path, float sx, float sy)
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    foreach (var n in new[] { "Glow", "Trail" }) { var t = root.transform.Find(n); if (t) t.gameObject.SetActive(false); }
    var core = root.transform.Find("Core").GetComponent<UnityEngine.ParticleSystem>();
    var m = core.main; m.startSize3D = true; m.startSizeX = sx; m.startSizeY = sy; m.startSizeZ = 1f; m.startColor = UnityEngine.Color.white;
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log += System.IO.Path.GetFileNameWithoutExtension(path) + "; ";
}
Bullet(Ps + "Chrono_Bullet.prefab", 2.0f, 0.8f);
Bullet(Ps + "Chrono_Bullet_Final.prefab", 3.4f, 1.35f);
{
    var P = Ps + "Gun/Gun_Muzzle_Chrono.prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(P);
    var f = root.transform.Find("Muzzle flash"); f.localPosition = new UnityEngine.Vector3(0.15f, 0f, 0f);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, P); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log += "muzzle x=0.15; ";
}
UnityEditor.AssetDatabase.SaveAssets();
return log;
