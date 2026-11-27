// Chụp contact sheet các prefab VFX (mỗi hàng 1 prefab, mỗi cột 1 thời điểm simulate) — chỉ đọc.
var outPath = "C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/faa43cde-d71d-4333-bee3-09f4760d54e6/scratchpad/boss_cand.png";
var J = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/";
var paths = new[] {
    J + "Impacts/CFXR2 Ground Hit.prefab",
    J + "Impacts/Variants/CFXR2 Ground Hit (Contrast) + Debris (Lit).prefab",
    J + "Impacts/CFXR2 Ground Hit (Alt).prefab",
    J + "Impacts/Variants/CFXR2 Debris Hit (Unlit, Wide).prefab",
    J + "Impacts/Variants/CFXR Impact Glowing HDR (Orange).prefab",
    J + "Fire/Variants/CFXR2 Firewall C (Green).prefab",
    J + "Misc/CFXR Lines Poof.prefab",
};
var times = new[] { 0.08f, 0.2f, 0.4f, 0.7f, 1.1f };
int S = 220;
var sheet = new UnityEngine.Texture2D(S * times.Length, S * paths.Length, UnityEngine.TextureFormat.RGBA32, false);
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 3.5f;
cam.transform.position = new UnityEngine.Vector3(0, 0.5f, -20f);
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.18f, 0.2f, 0.24f, 1f);
var rt = new UnityEngine.RenderTexture(S, S, 24); cam.targetTexture = rt;
var tex = new UnityEngine.Texture2D(S, S, UnityEngine.TextureFormat.RGBA32, false);
for (int r = 0; r < paths.Length; r++)
{
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(paths[r]), scene);
    var root = go.GetComponent<UnityEngine.ParticleSystem>() ?? go.GetComponentInChildren<UnityEngine.ParticleSystem>();
    for (int c = 0; c < times.Length; c++)
    {
        foreach (var ps in go.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) { if (ps.transform.parent == null || ps.transform.parent.GetComponent<UnityEngine.ParticleSystem>() == null) ps.Simulate(times[c], true, true, true); }
        cam.Render();
        UnityEngine.RenderTexture.active = rt;
        tex.ReadPixels(new UnityEngine.Rect(0, 0, S, S), 0, 0); tex.Apply();
        sheet.SetPixels(c * S, (paths.Length - 1 - r) * S, S, S, tex.GetPixels());
    }
    UnityEngine.Object.DestroyImmediate(go);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outPath, sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
