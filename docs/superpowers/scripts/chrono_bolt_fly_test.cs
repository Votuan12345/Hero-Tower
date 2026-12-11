// Ảnh thử mũi tên nỏ Chrono đang bay (mô phỏng di chuyển để hạt rateOverDistance phát ra). Hàng: nền be / nền tối; cột: Chrono thường, Chrono cuối, băng thường, băng cuối (so sánh).
var outPath = @"C:\Users\VoTuan\AppData\Local\Temp\claude\s\405071078441\scratchpad\bolt_fly_test.png";
var O = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Crossbow/";
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 3f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
const int W = 560, H = 280;
var rt = new UnityEngine.RenderTexture(W, H, 24); cam.targetTexture = rt; cam.aspect = 2f;
var AR = "Assets/_Game/Prefabs/Arrow/";
var cols = new[] { O + "Chrono_BoltFly", O + "Chrono_BoltFly_Final", AR + "Ice_ProjectileFly", AR + "Ice_ProjectileFly_Final" };
var bgs = new[] { new UnityEngine.Color(0.91f, 0.88f, 0.78f, 1f), new UnityEngine.Color(0.16f, 0.18f, 0.23f, 1f) };
var sheet = new UnityEngine.Texture2D(W * cols.Length, H * 2, UnityEngine.TextureFormat.RGBA32, false);
for (int row = 0; row < 2; row++)
    for (int ci = 0; ci < cols.Length; ci++)
    {
        cam.backgroundColor = bgs[row];
        var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(cols[ci] + ".prefab"), scene);
        go.transform.position = new UnityEngine.Vector3(-6f, 0f, 0f); go.transform.rotation = UnityEngine.Quaternion.Euler(0, 0, 8f);
        var systems = go.GetComponentsInChildren<UnityEngine.ParticleSystem>();
        foreach (var ps in systems) { ps.Simulate(0f, false, true); }
        const float dt = 1f / 60f; const float speed = 18f;
        for (int f = 0; f < 22; f++)
        {
            go.transform.position += go.transform.right * speed * dt * 1f;
            foreach (var ps in systems) ps.Simulate(dt, false, false, false);
        }
        cam.transform.position = new UnityEngine.Vector3(go.transform.position.x - 2.5f, go.transform.position.y, -20f);
        cam.Render(); UnityEngine.RenderTexture.active = rt;
        var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
        tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply();
        sheet.SetPixels(ci * W, (1 - row) * H, W, H, tex.GetPixels());
        UnityEngine.Object.DestroyImmediate(go);
    }
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outPath, sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
