// Chụp tư thế anim idle/fight của Nam_Range (edit mode, preview scene) ra PNG để xem vị trí sách/quả cầu + VFX.
var outDir = "C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/f094bd06-0b03-4a28-9f75-0ca4b1e28658/scratchpad/";
var log = "";
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Enemies/Nam_Range.prefab");
var e = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
var sa = e.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(true);
sa.Initialize(true);
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 5.5f;
cam.transform.position = new UnityEngine.Vector3(0.5f, 4.5f, -20f);
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.18f, 0.2f, 0.24f, 1f);
var rt = new UnityEngine.RenderTexture(440, 440, 24);
cam.targetTexture = rt;
var anims = new[] { "idle", "idle", "fight", "fight", "fight", "fight" }; var times = new[] { 0f, 0.6f, 0f, 0.07f, 0.14f, 0.2f };
var sheet = new UnityEngine.Texture2D(440 * times.Length, 440, UnityEngine.TextureFormat.RGBA32, false);
for (int i = 0; i < times.Length; i++)
{
    sa.AnimationState.ClearTracks(); sa.Skeleton.SetToSetupPose(); var te = sa.AnimationState.SetAnimation(0, anims[i], false); te.MixDuration = 0f;
    te.TrackTime = times[i]; te.TimeScale = 0f;
    sa.Update(0f); sa.LateUpdate();
    var b = sa.Skeleton.FindBone("qua_cau"); var w = sa.transform.TransformPoint(new UnityEngine.Vector3(b.WorldX, b.WorldY, 0)); log += anims[i] + "@" + times[i] + " qua_cau=" + e.transform.InverseTransformPoint(w) + " eff=" + e.transform.InverseTransformPoint(sa.transform.TransformPoint(new UnityEngine.Vector3(sa.Skeleton.FindBone("eff_qua_cau").WorldX, sa.Skeleton.FindBone("eff_qua_cau").WorldY, 0))) + " | ";
    cam.Render();
    UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(440, 440, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, 440, 440), 0, 0); tex.Apply();
    sheet.SetPixels(i * 440, 0, 440, 440, tex.GetPixels());
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "namrange_fight.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return log;
