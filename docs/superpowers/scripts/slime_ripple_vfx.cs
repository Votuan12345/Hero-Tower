// Slime: bỏ nước bắn (SplashCrown + giọt bắn lên), thay bằng gợn nước 3 vòng toả lần lượt (Ground đã ép dẹt scale Y 0.3).
// Chạy: unity command eval_file <file> --detach. Chạy lại an toàn (idempotent). Chỉ sửa Slime_Ripple + Slime_WinLand.
var vfxDir = "Assets/_Game/Prefabs/Pet/Vfx/";
var log = new System.Text.StringBuilder();

System.Func<UnityEngine.GameObject, string, UnityEngine.ParticleSystem> find = (root, child) =>
{
    var tr = root.transform.Find(child);
    if (tr == null) { log.AppendLine("MISSING " + root.name + "/" + child); return null; }
    return tr.GetComponent<UnityEngine.ParticleSystem>();
};
System.Action<UnityEngine.ParticleSystem, float, float, float, UnityEngine.Color> ring = (p, delay, size, life, c) =>
{
    var m = p.main;
    m.duration = 1f; m.loop = false; m.startLifetime = life; m.startSpeed = 0f; m.startColor = c;
    m.startSize3D = false; m.startSize = size;
    var em = p.emission; em.rateOverTime = 0f;
    em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(delay, (short)1) });
    var sz = p.sizeOverLifetime; sz.enabled = true; sz.separateAxes = false;
    sz.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(
        new UnityEngine.Keyframe(0f, 0.15f, 3f, 3f), new UnityEngine.Keyframe(0.5f, 0.82f, 0.6f, 0.6f), new UnityEngine.Keyframe(1f, 1f, 0.2f, 0.2f)));
    var col = p.colorOverLifetime; col.enabled = true;
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(1f, 0f), new UnityEngine.GradientAlphaKey(0.65f, 0.5f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    col.color = new UnityEngine.ParticleSystem.MinMaxGradient(g);
};
System.Func<UnityEngine.GameObject, string, string, UnityEngine.ParticleSystem> ensureCopy = (root, src, name) =>
{
    var tr = root.transform.Find(name);
    if (tr != null) return tr.GetComponent<UnityEngine.ParticleSystem>();
    var s = find(root, src);
    if (s == null) return null;
    var go = UnityEngine.Object.Instantiate(s.gameObject, s.transform.parent);
    go.name = System.IO.Path.GetFileName(name);
    return go.GetComponent<UnityEngine.ParticleSystem>();
};
System.Action<UnityEngine.GameObject, string> remove = (root, child) =>
{
    var tr = root.transform.Find(child);
    if (tr != null) { UnityEngine.Object.DestroyImmediate(tr.gameObject); log.AppendLine("removed " + root.name + "/" + child); }
};
System.Action<UnityEngine.GameObject, string> hide = (root, child) =>
{
    var tr = root.transform.Find(child);
    if (tr != null) tr.gameObject.SetActive(false);
};
System.Action<UnityEngine.GameObject> setDuration = root =>
{
    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) { var m = ps.main; m.duration = 1f; }
};

var blue = new UnityEngine.Color(0.45f, 0.85f, 1f, 1f);
var blueSoft = new UnityEngine.Color(0.45f, 0.85f, 1f, 0.6f);
var white = UnityEngine.Color.white;

{
    var path = vfxDir + "Slime_Ripple.prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    remove(root, "SplashCrown");
    hide(root, "Droplets");
    var r1 = find(root, "Ground/RingInner"); if (r1 != null) ring(r1, 0f, 1.8f, 0.5f, white);
    var r2 = find(root, "Ground/RingOuter"); if (r2 != null) ring(r2, 0.12f, 2.8f, 0.6f, blue);
    var r3 = ensureCopy(root, "Ground/RingOuter", "Ground/RingFar"); if (r3 != null) ring(r3, 0.24f, 3.6f, 0.65f, blueSoft);
    setDuration(root);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine("saved Slime_Ripple");
}
{
    var path = vfxDir + "Slime_WinLand.prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    remove(root, "SplashCrown");
    hide(root, "Splash");
    var r1 = find(root, "Ground/RingMid"); if (r1 != null) ring(r1, 0f, 2.4f, 0.55f, white);
    var gold = find(root, "Ground/RingGold"); if (gold != null) ring(gold, 0.06f, 2.2f, 0.5f, new UnityEngine.Color(1f, 0.82f, 0.35f, 1f));
    var r2 = find(root, "Ground/RingBig"); if (r2 != null) ring(r2, 0.14f, 3.6f, 0.62f, blue);
    var r3 = ensureCopy(root, "Ground/RingBig", "Ground/RingFar"); if (r3 != null) ring(r3, 0.28f, 4.8f, 0.7f, blueSoft);
    setDuration(root);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine("saved Slime_WinLand");
}
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
