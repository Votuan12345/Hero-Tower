// Chụp tư thế anim fight của Boss_Nam (edit mode, preview scene) ra PNG để xem vị trí sách/quả cầu + VFX.
var outDir = "C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/faa43cde-d71d-4333-bee3-09f4760d54e6/scratchpad/";
var log = "";
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Boss/Boss_Nam.prefab");
var e = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
var sa = e.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(true);
sa.Initialize(true);
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 14f;
cam.transform.position = new UnityEngine.Vector3(-6f, 9f, -20f);
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.18f, 0.2f, 0.24f, 1f);
var rt = new UnityEngine.RenderTexture(440, 440, 24);
cam.targetTexture = rt;
var anims = new[] { "fight", "fight", "fight", "fight", "fight", "fight", "fight", "fight" }; var times = new[] { 0.25f, 0.7f, 1.0f, 1.17f, 1.4f, 1.6f, 1.7f, 1.85f };
var sheet = new UnityEngine.Texture2D(440 * times.Length, 440, UnityEngine.TextureFormat.RGBA32, false);
for (int i = 0; i < times.Length; i++)
{
    sa.AnimationState.ClearTracks(); sa.Skeleton.SetToSetupPose(); var te = sa.AnimationState.SetAnimation(0, anims[i], false); te.MixDuration = 0f;
    te.TrackTime = times[i]; te.TimeScale = 0f;
    sa.Update(0f); sa.LateUpdate();
    var b = sa.Skeleton.FindBone("ik_body"); var w = sa.transform.TransformPoint(new UnityEngine.Vector3(b.WorldX, b.WorldY, 0)); log += anims[i] + "@" + times[i] + " qua_cau=" + e.transform.InverseTransformPoint(w) + " eff=" + e.transform.InverseTransformPoint(sa.transform.TransformPoint(new UnityEngine.Vector3(sa.Skeleton.FindBone("bone2").WorldX, sa.Skeleton.FindBone("bone2").WorldY, 0))) + " | ";
    cam.Render();
    UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(440, 440, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, 440, 440), 0, 0); tex.Apply();
    sheet.SetPixels(i * 440, 0, 440, 440, tex.GetPixels());
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "boss_fight.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return log;
