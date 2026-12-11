// Ảnh thử VFX Khỉ theo bậc: hàng = bậc 1/2/3, cột = attack1, attack2.3, attack4.1 (giữa đòn). Nửa trái nền be, nửa phải nền tối.
var outPath = @"C:\Users\VoTuan\AppData\Local\Temp\claude\s\405071078441\scratchpad\simian_tiers_vfx.png";
const string PS = "Assets/_Game/Model_Spine/Character/Divine Simian/Particle Systems/";
var names = new[] { "vfx_attack1", "vfx_attack2.3", "vfx_attack4.1" };
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 3f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
const int W = 240;
var rt = new UnityEngine.RenderTexture(W, W, 24); cam.targetTexture = rt;
var bgs = new[] { new UnityEngine.Color(0.91f, 0.88f, 0.78f, 1f), new UnityEngine.Color(0.16f, 0.18f, 0.23f, 1f) };
var sheet = new UnityEngine.Texture2D(W * names.Length * 2, W * 3, UnityEngine.TextureFormat.RGBA32, false);
for (int tier = 1; tier <= 3; tier++)
    for (int b = 0; b < 2; b++)
        for (int ci = 0; ci < names.Length; ci++)
        {
            cam.backgroundColor = bgs[b];
            var path = tier == 1 ? PS + names[ci] + ".prefab" : PS + "Tiers/" + names[ci] + "_T" + tier + ".prefab";
            var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path), scene);
            go.transform.position = UnityEngine.Vector3.zero;
            go.transform.localScale = UnityEngine.Vector3.one * (ci == 2 ? 0.4f : 0.35f); // scale event thật
            var systems = go.GetComponentsInChildren<UnityEngine.ParticleSystem>();
            float dur = 0f; foreach (var ps in systems) dur = UnityEngine.Mathf.Max(dur, ps.main.duration);
            foreach (var ps in systems) ps.Simulate(dur * 0.3f + 0.15f, true, true);
            var bnd = new UnityEngine.Bounds(UnityEngine.Vector3.zero, UnityEngine.Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>()) bnd.Encapsulate(r.bounds);
            cam.transform.position = new UnityEngine.Vector3(bnd.center.x, bnd.center.y, -20f);
            cam.orthographicSize = UnityEngine.Mathf.Max(1f, UnityEngine.Mathf.Max(bnd.extents.x, bnd.extents.y) * 1.1f);
            cam.Render(); UnityEngine.RenderTexture.active = rt;
            var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
            tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
            sheet.SetPixels((b * names.Length + ci) * W, (3 - tier) * W, W, W, tex.GetPixels());
            UnityEngine.Object.DestroyImmediate(go);
        }
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outPath, sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
