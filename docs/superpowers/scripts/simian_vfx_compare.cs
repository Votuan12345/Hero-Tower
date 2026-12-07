// Ảnh so VFX gậy Divine Simian: hàng chẵn = game (hero prefab + particle Codex theo event của Weapon_Staff_Simian, cha SlotVFX),
// hàng lẻ ngay dưới = demo 2D (hero_co_VFX dựng nguyên bản) cùng anim/thời điểm. Hàng cuối = lật hướng.
var outDir = @"C:/Users/VoTuan/AppData/Local/Temp/claude/s/276879827534/scratchpad/";
const string Root = "Assets/_Game/Model_Spine/Character/Divine Simian/";
System.Func<string, GameObject> L = p => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(p);
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/DivineSimian/Weapon_Staff_Simian.asset");
var heroPf = L("Assets/_Game/Prefabs/Character/Heroes/DivineSimian/Hero_DivineSimian.prefab");
var demoData = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>(Root + "hero_co_VFX_SkeletonData.asset");
var playerPf = L("Assets/_Game/Prefabs/Character/Player.prefab");
var pModel = playerPf.transform.Find("Model");
var pSlot = pModel.Find("SlotVFX");
var modelAbs = new Vector3(Mathf.Abs(pModel.localScale.x), pModel.localScale.y, pModel.localScale.z);
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new GameObject("cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<Camera>(); cam.scene = scene; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor;
const int W = 240, Cols = 6, Rows = 8; var rt = new RenderTexture(W, W, 24); cam.targetTexture = rt;
var bgs = new[] { new Color(0.80f, 0.74f, 0.62f, 1f), new Color(0.14f, 0.16f, 0.20f, 1f) };
var sheets = new[] { new Texture2D(W * Cols, W * Rows, TextureFormat.RGBA32, false), new Texture2D(W * Cols, W * Rows, TextureFormat.RGBA32, false) };
var log = new System.Text.StringBuilder();
void Shot(int row, int col, Vector3 camPos, float ortho)
{
    cam.orthographicSize = ortho; cam.transform.position = camPos;
    for (int b = 0; b < 2; b++)
    {
        cam.backgroundColor = bgs[b]; cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(W, W, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, W, W), 0, 0); tex.Apply();
        sheets[b].SetPixels(col * W, (Rows - 1 - row) * W, W, W, tex.GetPixels());
    }
}
void PlayVfx(GameObject pf, Transform parent, Vector3 lp, Vector3 ls, float t)
{
    var go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(pf, parent);
    UnityEditor.PrefabUtility.UnpackPrefabInstance(go, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
    go.transform.localPosition = lp; go.transform.localRotation = Quaternion.identity; go.transform.localScale = ls;
    go.GetComponent<ParticleSystem>().Simulate(t, true, true);
}
Transform MakeModel(bool flip)
{
    var model = new GameObject("Model"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(model, scene);
    model.transform.localScale = new Vector3((flip ? 1f : -1f) * modelAbs.x, modelAbs.y, modelAbs.z);
    return model.transform;
}
void Pose(Spine.Unity.SkeletonAnimation sa, string[] skins, string anim, float t)
{
    var skin = new Spine.Skin("c"); foreach (var n in skins) { var sk = sa.Skeleton.Data.FindSkin(n); if (sk != null) skin.AddSkin(sk); }
    sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
    var te = sa.AnimationState.SetAnimation(0, anim, false); te.MixDuration = 0f; te.TrackTime = t; te.TimeScale = 0f; sa.Update(0f); sa.LateUpdate();
}
Vector3 CamFor(Transform model) { var p = model.TransformPoint(new Vector3(-3.5f, 5f, 0f)); return new Vector3(p.x, p.y, -30f); }
const float Ortho = 9f;
void Game(int row, int col, HeroTower.Entities.WeaponAttackStep step, float t, bool flip)
{
    var model = MakeModel(flip);
    var slot = new GameObject("SlotVFX").transform; slot.SetParent(model, false);
    slot.localPosition = pSlot.localPosition; slot.localRotation = pSlot.localRotation; slot.localScale = pSlot.localScale;
    var hero = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(heroPf, scene); hero.transform.SetParent(model, false);
    foreach (var tr in hero.GetComponentsInChildren<Transform>(true)) if (tr.name == "SmokeVFx") tr.gameObject.SetActive(false);
    var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>(); sa.Initialize(true);
    Pose(sa, new[] { "clothes/co_giap", "weapon/gay_nhu_y" }, step.animationName, t);
    foreach (var e in step.vfxEvents)
    {
        var life = e.vfxPrefab.GetComponent<ParticleSystem>().main.startLifetime.constant;
        if (t >= e.delay && t <= e.delay + life) PlayVfx(e.vfxPrefab, slot, e.offset, e.localScale, t - e.delay);
    }
    Shot(row, col, CamFor(model), Ortho);
    UnityEngine.Object.DestroyImmediate(model.gameObject);
}
void Demo(int row, int col, string anim, float t, bool flip)
{
    var model = MakeModel(flip);
    var sa = Spine.Unity.SkeletonAnimation.NewSkeletonAnimationGameObject(demoData);
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(sa.gameObject, scene);
    sa.transform.SetParent(model, false);
    Pose(sa, new[] { "default", "clothes/co_giap", "weapon/gay_nhu_y" }, anim, t);
    Shot(row, col, CamFor(model), Ortho);
    UnityEngine.Object.DestroyImmediate(model.gameObject);
}
var slam = w.attackA.steps[0];
var combo = w.attackChest.steps[0];
var r1 = new[] { 0.8334f, 0.8667f, 0.9f, 0.9667f, 1.0667f, 1.1667f };
var r2 = new[] { 0.4667f, 0.5334f, 0.6f, 0.6667f, 1.1667f, 1.2334f };
var r3 = new[] { 1.3f, 1.4f, 1.5f, 1.9f, 2.0f, 2.1f };
for (int i = 0; i < 6; i++) { Game(0, i, slam, r1[i], false); Demo(1, i, slam.animationName, r1[i], false); }
for (int i = 0; i < 6; i++) { Game(2, i, combo, r2[i], false); Demo(3, i, combo.animationName, r2[i], false); }
for (int i = 0; i < 6; i++) { Game(4, i, combo, r3[i], false); Demo(5, i, combo.animationName, r3[i], false); }
var rf = new[] { 0.9f, 1.0667f, 0.5334f, 1.2334f, 1.9f, 2.0f };
for (int i = 0; i < 6; i++) { var s = i < 2 ? slam : combo; Game(6, i, s, rf[i], true); Demo(7, i, s.animationName, rf[i], true); }
RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "simian_vfx_light.png", sheets[0].EncodeToPNG());
System.IO.File.WriteAllBytes(outDir + "simian_vfx_dark.png", sheets[1].EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok " + log;
