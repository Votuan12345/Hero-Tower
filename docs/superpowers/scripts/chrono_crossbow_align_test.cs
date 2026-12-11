// Ảnh căn chỉnh nỏ Chrono: hero cầm nỏ ở các thời điểm bow_attacks_1/3 + idle arrow (đúng idleArrowTransform) + VFX tụ (IceAArrowFlash) gắn BowVfxAnchor.
// Ghi thêm toạ độ (model space) của bone arrow / charge_point / đầu nỏ ra file txt.
var outDir = @"C:\Users\VoTuan\AppData\Local\Temp\claude\s\405071078441\scratchpad\";
var heroPath = "Assets/_Game/Prefabs/Character/Heroes/ChronoKnight/Hero_ChronoKnight.prefab";
var weapon = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Crossbow_Chrono.asset");
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam");
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 6f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.91f, 0.88f, 0.78f, 1f);
const int W = 300;
var rt = new UnityEngine.RenderTexture(W, W, 24); cam.targetTexture = rt;
var shots = new (string anim, float t)[] { ("bow_attacks_1", 0.3f), ("bow_attacks_1", 0.45f), ("bow_attacks_1", 0.55f), ("bow_attacks_1", 0.62f), ("bow_attacks_3", 0.45f), ("bow_attacks_3", 0.9f), ("bow_attacks_3", 1.6f), ("bow_attacks_3", 1.75f) };
var sheet = new UnityEngine.Texture2D(W * shots.Length, W, UnityEngine.TextureFormat.RGBA32, false);
var info = new System.Text.StringBuilder();
for (int ci = 0; ci < shots.Length; ci++)
{
    var model = new UnityEngine.GameObject("Model"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(model, scene);
    var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(heroPath), scene);
    hero.transform.SetParent(model.transform, false);
    foreach (var wn in new[] { "WingVfx_Front", "WingVfx_Back", "ChronoTrail" }) { var wt = hero.transform.Find(wn); if (wt) wt.gameObject.SetActive(false); }
    var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>(); sa.Initialize(true);
    var skin = new Spine.Skin("combo");
    foreach (var n in new[] { "default", "clothes/skin_giap", "weapon/cung_no" }) { var sk = sa.Skeleton.Data.FindSkin(n); if (sk != null) skin.AddSkin(sk); }
    sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
    var te = sa.AnimationState.SetAnimation(0, shots[ci].anim, false); te.MixDuration = 0; te.TrackTime = shots[ci].t; te.TimeScale = 0;
    sa.Update(0); sa.LateUpdate();
    foreach (var bf in hero.GetComponentsInChildren<Spine.Unity.BoneFollower>(true)) { bf.Initialize(); bf.LateUpdate(); }

    var anim = hero.GetComponent<HeroTower.Player.PlayerSpineAnimator>();
    var so = new UnityEditor.SerializedObject(anim);
    var idleArrow = (UnityEngine.GameObject)so.FindProperty("idleArrow").objectReferenceValue;
    if (weapon.idleArrowPrefab != null && idleArrow != null)
    {
        var ia = UnityEngine.Object.Instantiate(weapon.idleArrowPrefab, idleArrow.transform);
        ia.transform.localPosition = weapon.idleArrowTransform.localPosition;
        ia.transform.localRotation = UnityEngine.Quaternion.Euler(weapon.idleArrowTransform.localRotation);
        ia.transform.localScale = weapon.idleArrowTransform.localScale;
    }
    UnityEngine.Transform anchor = null; foreach (var tr in hero.GetComponentsInChildren<UnityEngine.Transform>(true)) if (tr.name == "BowVfxAnchor") anchor = tr;
    var flashPrefab = weapon.attackB.steps[0].vfxEvents[0].vfxPrefab;
    if (anchor != null && flashPrefab != null)
    {
        var f = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(flashPrefab, anchor);
        f.transform.localPosition = UnityEngine.Vector3.zero;
        foreach (var ps in f.GetComponentsInChildren<UnityEngine.ParticleSystem>()) ps.Simulate(0.15f, false, true);
    }
    var arrowBone = sa.Skeleton.FindBone("arrow"); var charge = sa.Skeleton.FindBone("charge_point");
    var handSlot = sa.Skeleton.FindSlot("hand_gun_re");
    info.AppendLine(shots[ci].anim + "@" + shots[ci].t + " arrow " + hero.transform.TransformPoint(arrowBone.WorldX, arrowBone.WorldY, 0) + " rot " + arrowBone.WorldRotationX
        + " charge " + hero.transform.TransformPoint(charge.WorldX, charge.WorldY, 0) + " anchorGO " + (anchor ? anchor.position.ToString() : "-") + " idleArrowGO " + (idleArrow ? idleArrow.transform.position + " rot " + idleArrow.transform.eulerAngles : "-")
        + " heroScale " + hero.transform.lossyScale + " handAttach " + (handSlot.Attachment != null ? handSlot.Attachment.Name : "-"));
    cam.transform.position = new UnityEngine.Vector3(-1.5f, 4.5f, -20f);
    cam.Render(); UnityEngine.RenderTexture.active = rt;
    var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
    sheet.SetPixels(ci * W, 0, W, W, tex.GetPixels());
    UnityEngine.Object.DestroyImmediate(model);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "crossbow_align.png", sheet.EncodeToPNG());
System.IO.File.WriteAllText(outDir + "crossbow_align.txt", info.ToString());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
