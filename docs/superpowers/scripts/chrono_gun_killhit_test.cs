// Ảnh test: hàng 1 hit thường (chỗ đạn chạm, giữa thân), hàng 2 cụm kết liễu ở chân quái (vạch vàng = mặt đất, vạch xám = thân quái cao 6).
var outDir = @"C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/e8fab47f-f88f-4932-98a7-1b2aa0544695/scratchpad/";
const string G = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Gun/";
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>(); cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 4.5f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.16f, 0.18f, 0.22f, 1f);
cam.transform.position = new UnityEngine.Vector3(0f, 3f, -20f);
const int W = 240; var rt = new UnityEngine.RenderTexture(W, W, 24); cam.targetTexture = rt;
var times = new[] { 0.03f, 0.08f, 0.15f, 0.22f, 0.3f, 0.45f };
var sheet = new UnityEngine.Texture2D(W * times.Length, W * 2, UnityEngine.TextureFormat.RGBA32, false);
UnityEngine.GameObject Bar(UnityEngine.Vector3 pos, UnityEngine.Vector3 scl, UnityEngine.Color c)
{
    var b = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Quad); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(b, scene);
    b.transform.position = pos; b.transform.localScale = scl;
    var m = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Unlit") ?? UnityEngine.Shader.Find("Unlit/Color")); m.color = c; b.GetComponent<UnityEngine.Renderer>().sharedMaterial = m;
    return b;
}
var ground = Bar(new UnityEngine.Vector3(0, -0.03f, 2), new UnityEngine.Vector3(9, 0.06f, 1), new UnityEngine.Color(0.9f, 0.75f, 0.3f));
var body = Bar(new UnityEngine.Vector3(-2.5f, 3f, 2), new UnityEngine.Vector3(0.12f, 6f, 1), new UnityEngine.Color(0.5f, 0.5f, 0.55f));
for (int row = 0; row < 2; row++)
for (int ci = 0; ci < times.Length; ci++)
{
    var pf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(G + (row == 0 ? "Gun_Hit_Chrono" : "Gun_HitBoss_Chrono") + ".prefab");
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(pf, scene);
    go.transform.position = row == 0 ? new UnityEngine.Vector3(0, 2.75f, 0) : UnityEngine.Vector3.zero;
    go.GetComponent<UnityEngine.ParticleSystem>().Simulate(times[ci], true, true);
    cam.Render(); UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
    sheet.SetPixels(ci * W, (1 - row) * W, W, W, tex.GetPixels());
    UnityEngine.Object.DestroyImmediate(go);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "killhit_test.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
