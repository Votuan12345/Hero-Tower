// Ảnh thử VFX Shadow theo bậc: hàng = bậc 1/2/3; cột = chém A, lốc B, vòng chém Boss, tụ lực sách, đạn cầu, nổ cầu (+ cổng bí ngô / ấn trúng bậc 3 nếu có). Nửa trái nền be, nửa phải nền tối.
var outPath = @"C:\Users\VoTuan\AppData\Local\Temp\claude\s\421345566131\scratchpad\shadow_tiers_vfx.png";
const string SPS = "Assets/_Game/Model_Spine/Character/Shadow Prince/Particle Systems/";
const string VFX = "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/";
// (đường dẫn bậc 1, đường dẫn bậc 2/3 có {0} = số bậc, scale event, thời điểm chụp theo tỉ lệ duration)
var cols = new (string, string, float, float)[]
{
    (SPS + "Scythe/Shadow_ScytheSlashA.prefab", SPS + "Tiers/Shadow_ScytheSlashA_T{0}.prefab", 1.3f, 0.45f),
    (SPS + "vfx_attack2.prefab", SPS + "Tiers/vfx_attack2_T{0}.prefab", 1.5f, 0.4f),
    (SPS + "vfx_attack3.prefab", SPS + "Tiers/vfx_attack3_T{0}.prefab", 1.1f, 0.3f),
    (VFX + "Shadow_BookCharge.prefab", VFX + "Tiers/Shadow_BookCharge_T{0}.prefab", 1f, 0.6f),
    (VFX + "Shadow_OrbProjectile.prefab", VFX + "Tiers/Shadow_OrbProjectile_T{0}.prefab", 0f, 0.5f),
    (VFX + "Shadow_OrbBurstAir.prefab", VFX + "Tiers/Shadow_OrbBurstAir_T{0}.prefab", 0f, 0.3f),
    (VFX + "Shadow_PumpkinDrop.prefab", VFX + "Tiers/Shadow_PumpkinDrop_T{0}.prefab", 0f, 0.35f),
    ("", "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/Tiers/Shadow_TierSigil.prefab", 0f, 0.3f),
};
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
const int W = 220;
var rt = new UnityEngine.RenderTexture(W, W, 24); cam.targetTexture = rt;
var bgs = new[] { new UnityEngine.Color(0.91f, 0.88f, 0.78f, 1f), new UnityEngine.Color(0.16f, 0.18f, 0.23f, 1f) };
var sheet = new UnityEngine.Texture2D(W * cols.Length * 2, W * 3, UnityEngine.TextureFormat.RGBA32, false);
var empty = new UnityEngine.Color[W * W];
for (int tier = 1; tier <= 3; tier++)
    for (int b = 0; b < 2; b++)
        for (int ci = 0; ci < cols.Length; ci++)
        {
            var (p1, pt, sc, at) = cols[ci];
            var path = tier == 1 ? p1 : string.Format(pt, tier);
            var asset = string.IsNullOrEmpty(path) ? null : UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
            if (asset == null && tier == 3 && ci >= 6) asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(pt.Contains("{0}") ? string.Format(pt, 3) : pt);
            if (asset == null) { sheet.SetPixels((b * cols.Length + ci) * W, (3 - tier) * W, W, W, empty); continue; }
            cam.backgroundColor = bgs[b];
            var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(asset, scene);
            go.transform.position = UnityEngine.Vector3.zero;
            if (sc > 0f) go.transform.localScale = new UnityEngine.Vector3(sc, sc, sc);
            var systems = go.GetComponentsInChildren<UnityEngine.ParticleSystem>(true);
            float dur = 0f; foreach (var ps in systems) dur = UnityEngine.Mathf.Max(dur, ps.main.duration);
            var pump = go.GetComponent<HeroTower.Hero.PumpkinDropView>();
            float simT = pump != null ? pump.LandTime * at : dur * at;
            foreach (var ps in systems) if (ps.transform.parent == null || ps.transform.parent.GetComponent<UnityEngine.ParticleSystem>() == null) ps.Simulate(simT, true, true);
            var bnd = new UnityEngine.Bounds(UnityEngine.Vector3.zero, UnityEngine.Vector3.one);
            foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>()) if (r.enabled && r.bounds.size.sqrMagnitude > 0.0001f && r.bounds.size.magnitude < 60f) bnd.Encapsulate(r.bounds);
            cam.transform.position = new UnityEngine.Vector3(bnd.center.x, bnd.center.y, -20f);
            cam.orthographicSize = UnityEngine.Mathf.Max(1f, UnityEngine.Mathf.Max(bnd.extents.x, bnd.extents.y) * 1.05f);
            cam.Render(); UnityEngine.RenderTexture.active = rt;
            var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
            tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
            sheet.SetPixels((b * cols.Length + ci) * W, (3 - tier) * W, W, W, tex.GetPixels());
            UnityEngine.Object.DestroyImmediate(go);
        }
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outPath, sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
