// Ảnh thử hồn ma: chém A T2, lốc B T2, vòng chém T3, nổ cầu T2, đạn cầu T2 đang bay sang phải (đầu ma phải đi trước). Hàng trên nền be, hàng dưới nền tối.
var outPath = @"C:\Users\VoTuan\AppData\Local\Temp\claude\s\421345566131\scratchpad\shadow_ghost_test.png";
const string SO = "Assets/_Game/Model_Spine/Character/Shadow Prince/Particle Systems/Tiers/";
const string VO = "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/Tiers/";
var cols = new (string, float, float, bool)[]
{
    (SO + "Shadow_ScytheSlashA_T2.prefab", 1.3f, 0.45f, false),
    (SO + "vfx_attack2_T2.prefab", 1.5f, 0.55f, false),
    (SO + "vfx_attack3_T3.prefab", 1.1f, 0.6f, false),
    (VO + "Shadow_OrbBurstAir_T2.prefab", 0f, 0.3f, false),
    (VO + "Shadow_OrbProjectile_T3.prefab", 3f, 0.45f, true),
};
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
const int W = 300;
var rt = new UnityEngine.RenderTexture(W, W, 24); cam.targetTexture = rt;
var bgs = new[] { new UnityEngine.Color(0.91f, 0.88f, 0.78f, 1f), new UnityEngine.Color(0.16f, 0.18f, 0.23f, 1f) };
var sheet = new UnityEngine.Texture2D(W * cols.Length, W * 2, UnityEngine.TextureFormat.RGBA32, false);
for (int b = 0; b < 2; b++)
    for (int ci = 0; ci < cols.Length; ci++)
    {
        var (path, sc, t, moving) = cols[ci];
        cam.backgroundColor = bgs[b];
        var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path), scene);
        go.transform.position = UnityEngine.Vector3.zero;
        if (sc > 0f) go.transform.localScale = new UnityEngine.Vector3(sc, sc, sc);
        var systems = go.GetComponentsInChildren<UnityEngine.ParticleSystem>(true);
        if (!moving) { foreach (var ps in systems) if (ps.transform.parent == null || ps.transform.parent.GetComponent<UnityEngine.ParticleSystem>() == null) ps.Simulate(t, true, true); }
        else
        {
            // bay sang phải: Simulate từng bước (bắt đầu từ restart) để rateOverDistance sinh hạt
            const float step = 1f / 60f;
            bool first = true;
            for (float e = 0f; e < t; e += step)
            {
                go.transform.position += new UnityEngine.Vector3(16f * step, 0f, 0f);
                foreach (var ps in systems) ps.Simulate(step, false, first, false);
                first = false;
            }
        }
        var c = moving ? go.transform.position - new UnityEngine.Vector3(2.5f, 0f, 0f) : UnityEngine.Vector3.zero;
        cam.transform.position = new UnityEngine.Vector3(c.x, c.y, -20f);
        cam.orthographicSize = moving ? 4f : (ci == 3 ? 3.5f : 5f);
        cam.Render(); UnityEngine.RenderTexture.active = rt;
        var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
        tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
        sheet.SetPixels(ci * W, (1 - b) * W, W, W, tex.GetPixels());
        UnityEngine.Object.DestroyImmediate(go);
    }
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outPath, sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
