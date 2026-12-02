// Chụp riêng Chop4_Ground_Chrono (không hero) trên nền màu sàn: các thời điểm sau chạm đất.
var outDir = @"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\";
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 2.4f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
const int W = 320, H = 200;
var rt = new UnityEngine.RenderTexture(W, H, 24); cam.targetTexture = rt;
var pf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Sword/Chop4_Ground_Chrono.prefab");
var times = new[] { 0.01f, 0.03f, 0.06f, 0.1f, 0.2f, 0.35f, 0.6f, 1.0f };
var bgs = new[] { new UnityEngine.Color(0.78f, 0.69f, 0.58f, 1f), new UnityEngine.Color(0.16f, 0.18f, 0.22f, 1f) };
var sheet = new UnityEngine.Texture2D(W * times.Length, H * bgs.Length, UnityEngine.TextureFormat.RGBA32, false);
for (int bi = 0; bi < bgs.Length; bi++)
for (int ti = 0; ti < times.Length; ti++)
{
    cam.backgroundColor = bgs[bi];
    var inst = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(pf, scene);
    inst.GetComponent<UnityEngine.ParticleSystem>().Simulate(times[ti], true, true);
    cam.transform.position = new UnityEngine.Vector3(0f, 0.6f, -20f);
    cam.Render();
    UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply();
    sheet.SetPixels(ti * W, (bgs.Length - 1 - bi) * H, W, H, tex.GetPixels());
    UnityEngine.Object.DestroyImmediate(inst);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "ground_only.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
System.IO.File.WriteAllText(outDir + "ground_only.txt", "ok");
return "ok";
