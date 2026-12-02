// Súng Chrono sửa lần 3 (idempotent, sửa tại chỗ để giữ chỉnh tay của user):
//  - Tia sao nòng sát hơn (Muzzle flash x = -0.1).
//  - Đạn to thêm 20% (thường 2.4x0.96, cuối 4.08x1.62).
//  - Hit: thêm lại Ground fissure + Ground ripple (hit thường), Ground fissure + Ground ripple + Crackling dome (hit Boss), lấy từ eff_ban_sung3,
//    vị trí/nhịp tương đối so với Impact flash như bản 2D (lùi 0.2s, dời về gốc).
const string Ps = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
var log = "";
{
    var P = Ps + "Gun/Gun_Muzzle_Chrono.prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(P);
    root.transform.Find("Muzzle flash").localPosition = new UnityEngine.Vector3(-0.1f, 0f, 0f);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, P); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log += "muzzle; ";
}
foreach (var (n, sx, sy) in new[] { ("Chrono_Bullet", 2.4f, 0.96f), ("Chrono_Bullet_Final", 4.08f, 1.62f) })
{
    var P = Ps + n + ".prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(P);
    var m = root.transform.Find("Core").GetComponent<UnityEngine.ParticleSystem>().main;
    m.startSize3D = true; m.startSizeX = sx; m.startSizeY = sy;
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, P); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log += n + "; ";
}
var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Ps + "eff_ban_sung3.prefab");
void AddLayers(string prefab, string[] names)
{
    var P = Ps + "Gun/" + prefab + ".prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(P);
    foreach (var name in names)
    {
        var old = root.transform.Find(name);
        if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var srcChild = src.transform.Find(name);
        var c = UnityEngine.Object.Instantiate(srcChild.gameObject, root.transform, false);
        c.name = name;
        c.transform.localPosition = srcChild.localPosition - new UnityEngine.Vector3(4.2f, 0.02f, 0f);
        var ps = c.GetComponent<UnityEngine.ParticleSystem>();
        var mm = ps.main; mm.loop = false; mm.playOnAwake = true; mm.startDelay = UnityEngine.Mathf.Max(0f, srcChild.GetComponent<UnityEngine.ParticleSystem>().main.startDelay.constant - 0.2f);
        c.GetComponent<UnityEngine.ParticleSystemRenderer>().maxParticleSize = 5f;
    }
    var rm = root.GetComponent<UnityEngine.ParticleSystem>().main; rm.duration = 0.8f;
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, P); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log += prefab + "+" + string.Join(",", names) + "; ";
}
AddLayers("Gun_Hit_Chrono", new[] { "Ground fissure", "Ground ripple" });
AddLayers("Gun_HitBoss_Chrono", new[] { "Ground fissure", "Ground ripple", "Crackling dome" });
UnityEditor.AssetDatabase.SaveAssets();
return log;
