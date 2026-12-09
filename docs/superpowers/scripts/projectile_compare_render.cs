// So sánh đạn phép đang bay: mô phỏng bay ngang từ phải sang trái 8 đơn vị trong FlyT giây (trail world-space cần dịch dần),
// chụp ở 3 mốc. Mỗi hàng 1 prefab, cột = mốc × nền (tối / be). Scale prefab = 1 (như lúc bắn).
var outPath = @"G:/Project Unity/Hero Tower/docs/superpowers/vfx-briefs/shadow_prince/projectile_compare.png";
var paths = new[]
{
    "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/Shadow_OrbProjectile.prefab",
    "Assets/_Game/Prefabs/Arrow/ArcaneOrb_NamEnemy.prefab",
    "Assets/_Game/Prefabs/Arrow/PoisonOrb_NamEnemy.prefab",
    "Assets/_Game/Prefabs/Arrow/FireBall_GoblinEnemy.prefab",
    "Assets/_Game/Prefabs/Arrow/FireBall_SkeletonEnemy.prefab",
};
const float FlyT = 0.35f, Dist = 8f, Dt = 1f / 60f;
var shots = new[] { 0.12f, 0.24f, 0.35f };
var bgs = new[] { new UnityEngine.Color(0.16f, 0.18f, 0.23f), new UnityEngine.Color(0.91f, 0.88f, 0.78f) };
const int W = 360, H = 200;
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 3f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
var rt = new UnityEngine.RenderTexture(W, H, 24); cam.targetTexture = rt;
var cols = shots.Length * bgs.Length;
var sheet = new UnityEngine.Texture2D(W * cols, H * paths.Length, UnityEngine.TextureFormat.RGBA32, false);
var log = new System.Text.StringBuilder();
for (int pi = 0; pi < paths.Length; pi++)
for (int si = 0; si < shots.Length; si++)
for (int bi = 0; bi < bgs.Length; bi++)
{
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(paths[pi]);
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
    var ap = go.GetComponent<HeroTower.Player.ArrowProjectile>(); if (ap != null) UnityEngine.Object.DestroyImmediate(ap);
    if (pi == 0) go.transform.localScale = UnityEngine.Vector3.one * 1.4f; // flyArrowTransformOverride của step cầu
    var start = new UnityEngine.Vector3(Dist * 0.5f, 0f, 0f);
    go.transform.position = start;
    go.transform.rotation = UnityEngine.Quaternion.Euler(0f, 0f, 180f);
    var systems = go.GetComponentsInChildren<UnityEngine.ParticleSystem>();
    foreach (var ps in systems) { ps.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear); ps.useAutoRandomSeed = false; }
    float t = 0f;
    bool first = true;
    while (t < shots[si] - 1e-4f)
    {
        t += Dt;
        go.transform.position = start + UnityEngine.Vector3.left * (Dist * UnityEngine.Mathf.Min(1f, t / FlyT));
        foreach (var ps in systems)
            if (ps.transform.parent == null || ps.GetComponentInParent<UnityEngine.ParticleSystem>() == ps)
                ps.Simulate(Dt, false, first, false);
        first = false;
    }
    cam.transform.position = new UnityEngine.Vector3(go.transform.position.x + 1.2f, 0f, -20f);
    cam.backgroundColor = bgs[bi];
    cam.Render();
    UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply();
    sheet.SetPixels((si * bgs.Length + bi) * W, (paths.Length - 1 - pi) * H, W, H, tex.GetPixels());
    if (si == 0 && bi == 0)
    {
        var b = new UnityEngine.Bounds(go.transform.position, UnityEngine.Vector3.zero);
        foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>()) if (r.enabled) b.Encapsulate(r.bounds);
        log.AppendLine($"{pi} {prefab.name} systems={systems.Length} bounds={b.size}");
    }
    UnityEngine.Object.DestroyImmediate(go);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outPath, sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return log.ToString();
