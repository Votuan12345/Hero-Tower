// Đạn Chrono: lõi = Gun_Bolt (alignment Local để xoay theo hướng bay, loop suốt đường bay). Idempotent.
const string Ps = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
var bolt = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(Ps + "Materials/Gun_Bolt_Add.mat");
var log = "";
foreach (var (n, sx, sy) in new[] { ("Chrono_Bullet", 2.0f, 0.8f), ("Chrono_Bullet_Final", 3.4f, 1.35f) })
{
    var path = Ps + n + ".prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    var core = root.transform.Find("Core").GetComponent<UnityEngine.ParticleSystem>();
    var m = core.main; m.loop = true; m.duration = 0.5f; m.startLifetime = 0.5f; m.startSize3D = true; m.startSizeX = sx; m.startSizeY = sy; m.startSizeZ = 1f; m.startColor = UnityEngine.Color.white;
    var r = core.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.sharedMaterial = bolt; r.alignment = UnityEngine.ParticleSystemRenderSpace.Local; r.maxParticleSize = 5f;
    foreach (var c in new[] { "Glow", "Trail" }) { var t = root.transform.Find(c); if (t) t.gameObject.SetActive(false); }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    var chk = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path).transform.Find("Core").GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial;
    log += n + "=" + chk.name + "; ";
}
return log;
