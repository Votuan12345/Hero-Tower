// Chụp phóng to anim fly: cột 1 không VFX cánh, các cột sau có VFX cánh (lửa đẩy) ở vài thời điểm.
var outDir = @"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\";
var log = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 4f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.16f, 0.18f, 0.22f, 1f);
const int W = 420;
var rt = new UnityEngine.RenderTexture(W, W, 24);
cam.targetTexture = rt;
var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab");
var shots = new (bool vfx, float t)[] { (false, 0.2f), (true, 0.2f), (true, 0.45f), (true, 0.7f) };
var sheet = new UnityEngine.Texture2D(W * shots.Length, W, UnityEngine.TextureFormat.RGBA32, false);
for (int i = 0; i < shots.Length; i++)
{
    var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, scene);
    var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>();
    sa.Initialize(true);
    var skin = new Spine.Skin("combo");
    foreach (var n in new[] { "default", "clothes/skin_swing", "weapon/gun" }) skin.AddSkin(sa.Skeleton.Data.FindSkin(n));
    sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
    var te = sa.AnimationState.SetAnimation(0, "anim_vk_moi/fly", true); te.MixDuration = 0f; te.TrackTime = shots[i].t; te.TimeScale = 0f;
    sa.Update(0f); sa.LateUpdate();
    foreach (var bf in hero.GetComponentsInChildren<Spine.Unity.BoneFollower>(true)) { bf.Initialize(); bf.LateUpdate(); }
    foreach (var wn in new[] { "WingVfx_Front", "WingVfx_Back" })
    {
        var w = hero.transform.Find(wn);
        w.gameObject.SetActive(shots[i].vfx);
        if (shots[i].vfx) foreach (var ps in w.GetComponentsInChildren<UnityEngine.ParticleSystem>()) ps.Simulate(1.2f + shots[i].t, false, true);
        if (i == 1) foreach (var r in w.GetComponentsInChildren<UnityEngine.ParticleSystemRenderer>()) log.AppendLine(wn + "/" + r.name + " enabled=" + r.enabled + " mat=" + (r.sharedMaterial ? r.sharedMaterial.name : "null") + " layer=" + r.sortingLayerName + " bounds=" + r.bounds.size + " center=" + r.bounds.center);
    }
    cam.transform.position = new UnityEngine.Vector3(0.2f, 4.2f, -20f);
    cam.Render();
    UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
    sheet.SetPixels(i * W, 0, W, W, tex.GetPixels());
    UnityEngine.Object.DestroyImmediate(hero);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "chrono_wing_test.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
System.IO.File.WriteAllText(outDir + "chrono_wing_test.txt", log.ToString());
return "ok";
