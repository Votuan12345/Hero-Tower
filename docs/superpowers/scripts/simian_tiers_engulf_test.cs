// Ảnh thử Trap (CloudEngulf / LotusEngulf / GourdEngulf ở 0.25, 0.55, 0.9s) + đồ cưỡi 2/3 đang bay (FlyTrail). Nền be.
var outPath = @"C:\Users\VoTuan\AppData\Local\Temp\claude\s\405071078441\scratchpad\simian_engulf.png";
const string CP = "Assets/_Game/Prefabs/Character/Heroes/DivineSimian/Cloud/";
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 2.8f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.91f, 0.88f, 0.78f, 1f);
const int W = 240;
var rt = new UnityEngine.RenderTexture(W, W, 24); cam.targetTexture = rt;
var rows = new[] { "Simian_CloudEngulf", "Simian_LotusEngulf", "Simian_GourdEngulf" };
var times = new[] { 0.25f, 0.55f, 0.9f };
var sheet = new UnityEngine.Texture2D(W * 4, W * 3, UnityEngine.TextureFormat.RGBA32, false);
void shot(int col, int row)
{
    cam.Render(); UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
    sheet.SetPixels(col * W, (2 - row) * W, W, W, tex.GetPixels());
}
for (int r = 0; r < 3; r++)
    for (int c = 0; c < 3; c++)
    {
        var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(CP + rows[r] + ".prefab"), scene);
        foreach (var ps in go.GetComponentsInChildren<UnityEngine.ParticleSystem>()) ps.Simulate(times[c], true, true);
        cam.transform.position = new UnityEngine.Vector3(0, 0, -20f);
        shot(c, r);
        UnityEngine.Object.DestroyImmediate(go);
    }
// cột 4: đồ cưỡi 2 và 3 bay sang phải 0.6s
for (int t = 2; t <= 3; t++)
{
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(CP + "Simian_Cloud" + t + ".prefab"), scene);
    go.transform.position = new UnityEngine.Vector3(-3f, 0, 0);
    var trail = go.transform.Find("FlyTrail").GetComponentsInChildren<UnityEngine.ParticleSystem>();
    foreach (var ps in trail) ps.Simulate(0f, false, true);
    for (int f = 0; f < 36; f++) { go.transform.position += UnityEngine.Vector3.right * 6f / 60f; foreach (var ps in trail) ps.Simulate(1f / 60f, false, false, false); }
    cam.orthographicSize = 4f; cam.transform.position = new UnityEngine.Vector3(go.transform.position.x - 2f, 0.3f, -20f);
    shot(3, t - 1); cam.orthographicSize = 2.8f;
    UnityEngine.Object.DestroyImmediate(go);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outPath, sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
