// Lưới thử hướng vệt SlashB_Chrono (lật flipX + startRotation) trên hero nhìn phải (scale -1 như game). Mỗi hàng 1 ứng viên, cột = thời điểm anim.
var outDir = @"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\9ba340b5-37b6-45c4-b227-2f9986f21c40\scratchpad\";
var args = System.IO.File.ReadAllLines(outDir + "orient_args.txt");
var anim = args[0];
var vfxDelay = float.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture);
var times = System.Array.ConvertAll(args[2].Split(','), s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture));
var cands = new System.Collections.Generic.List<(float flip, float rot, UnityEngine.Vector3 off)>();
for (int i = 4; i < args.Length; i++)
{
    if (string.IsNullOrWhiteSpace(args[i])) continue;
    var p = System.Array.ConvertAll(args[i].Split(','), s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture));
    cands.Add((p[0], p[1], new UnityEngine.Vector3(p[2], p[3], 0f)));
}
var outName = args[3];
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 7f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.78f, 0.69f, 0.58f, 1f);
int W = cands.Count <= 4 ? 360 : 200;
var rt = new UnityEngine.RenderTexture(W, W, 24);
cam.targetTexture = rt;
var vfx = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Sword/SlashB_Chrono.prefab");
var heroPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab");
var sheet = new UnityEngine.Texture2D(W * times.Length, W * cands.Count, UnityEngine.TextureFormat.RGBA32, false);
for (int ri = 0; ri < cands.Count; ri++)
{
    var c = cands[ri];
    for (int ci = 0; ci < times.Length; ci++)
    {
        var t = times[ci];
        var model = new UnityEngine.GameObject("Model");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(model, scene);
        model.transform.localScale = new UnityEngine.Vector3(-1f, 1f, 1f);
        var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(heroPrefab, scene);
        hero.transform.SetParent(model.transform, false); if (outName.EndsWith("_nohero")) hero.SetActive(false); foreach (var wn in new[] { "WingVfx_Front", "WingVfx_Back" }) { var wt = hero.transform.Find(wn); if (wt) wt.gameObject.SetActive(false); }
        var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>(); sa.Initialize(true);
        var skin = new Spine.Skin("combo");
        foreach (var n in new[] { "default", "clothes/skin_giap", "weapon/sword_kiem" }) { var sk = sa.Skeleton.Data.FindSkin(n); if (sk != null) skin.AddSkin(sk); }
        sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
        var te = sa.AnimationState.SetAnimation(0, anim, false); te.MixDuration = 0f; te.TrackTime = t; te.TimeScale = 0f;
        sa.Update(0f); sa.LateUpdate();
        if (t >= vfxDelay)
        {
            var inst = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(vfx, model.transform);
            UnityEditor.PrefabUtility.UnpackPrefabInstance(inst, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
            inst.transform.localPosition = c.off; inst.transform.localScale = new UnityEngine.Vector3(-1f, 1f, 1f);
            var arc = inst.transform.Find("Finisher arc");
            var r = arc.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.flip = new UnityEngine.Vector3(c.flip, 0f, 0f);
            var m = arc.GetComponent<UnityEngine.ParticleSystem>().main; m.startRotation = c.rot * UnityEngine.Mathf.Deg2Rad;
            inst.GetComponent<UnityEngine.ParticleSystem>().Simulate(t - vfxDelay, true, true);
        }
        cam.transform.position = new UnityEngine.Vector3(2.5f, 3.2f, -20f);
        cam.Render();
        UnityEngine.RenderTexture.active = rt;
        var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
        tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
        sheet.SetPixels(ci * W, (cands.Count - 1 - ri) * W, W, W, tex.GetPixels());
        UnityEngine.Object.DestroyImmediate(model);
    }
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + outName + ".png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
