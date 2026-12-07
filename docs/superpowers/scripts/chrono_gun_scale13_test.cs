// Ảnh test VFX súng Chrono, dựng giống runtime: VFX event có localScale = event.localScale (ghi đè scale gốc prefab), cha = SlotVFX / GunMuzzle(Tip);
// đạn = con của điểm phóng (Tip) với localScale = flyArrowTransform; hit = scale gốc prefab. TAG đổi tên file (before/after).
// Hàng: 1 ban_sung1 nổ nòng+đạn | 2 hit thường + đạn Orb/Bolt/Final | 3 ban_sung3 tụ lực+khiên+nổ nòng boss | 4 khiên khi lật | 5 trúng boss + nổ đất.
const string TAG = "after";
var outDir = @"C:/Users/VoTuan/AppData/Local/Temp/claude/s/466524974103/scratchpad/";
const string Ps = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
System.Func<string, GameObject> L = p => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(p);
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Gun_Chrono.asset");
var heroPf = L("Assets/_Game/Prefabs/Character/Heroes/ChronoKnight/Hero_ChronoKnight.prefab");
var playerPf = L("Assets/_Game/Prefabs/Character/Player.prefab");
var pModel = playerPf.transform.Find("Model");
var pSlot = pModel != null ? pModel.Find("SlotVFX") : null;
var log = new System.Text.StringBuilder();
log.AppendLine("Player Model scale=" + (pModel ? pModel.localScale.ToString() : "?") + " SlotVFX lpos=" + (pSlot ? pSlot.localPosition.ToString() : "?") + " lscale=" + (pSlot ? pSlot.localScale.ToString() : "?"));
var modelAbs = pModel ? new Vector3(Mathf.Abs(pModel.localScale.x), pModel.localScale.y, pModel.localScale.z) : new Vector3(0.7f, 0.7f, 1f);
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new GameObject("cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<Camera>(); cam.scene = scene; cam.orthographic = true;
cam.clearFlags = CameraClearFlags.SolidColor;
const int W = 220, Cols = 6, Rows = 5; var rt = new RenderTexture(W, W, 24); cam.targetTexture = rt;
var bgs = new[] { new Color(0.80f, 0.74f, 0.62f, 1f), new Color(0.14f, 0.16f, 0.20f, 1f) };
var sheets = new[] { new Texture2D(W * Cols, W * Rows, TextureFormat.RGBA32, false), new Texture2D(W * Cols, W * Rows, TextureFormat.RGBA32, false) };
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
GameObject Play(GameObject pf, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale, float t)
{
    var go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(pf, parent);
    if (parent == null) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
    UnityEditor.PrefabUtility.UnpackPrefabInstance(go, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
    foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(mb);
    go.transform.localPosition = localPos; go.transform.localRotation = localRot; go.transform.localScale = localScale;
    var root = go.GetComponent<ParticleSystem>();
    if (root) root.Simulate(t, true, true); else foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true)) if (ps.transform.parent == go.transform) ps.Simulate(t, true, true);
    return go;
}
(GameObject model, Transform slot, Transform tip, Renderer heroR) Hero(string anim, float t, bool flip)
{
    var model = new GameObject("Model"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(model, scene);
    model.transform.localScale = new Vector3((flip ? 1f : -1f) * modelAbs.x, modelAbs.y, modelAbs.z);
    var slot = new GameObject("SlotVFX").transform; slot.SetParent(model.transform, false);
    if (pSlot) { slot.localPosition = pSlot.localPosition; slot.localRotation = pSlot.localRotation; slot.localScale = pSlot.localScale; }
    var hero = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(heroPf, scene); hero.transform.SetParent(model.transform, false);
    foreach (var tr in hero.GetComponentsInChildren<Transform>(true)) if (tr.name.StartsWith("WingVfx") || tr.name == "ChronoTrail") tr.gameObject.SetActive(false);
    var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>(); sa.Initialize(true);
    var skin = new Spine.Skin("c"); foreach (var n in new[] { "default", "clothes/skin_giap", "weapon/gun" }) { var sk = sa.Skeleton.Data.FindSkin(n); if (sk != null) skin.AddSkin(sk); }
    sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
    var te = sa.AnimationState.SetAnimation(0, anim, false); te.MixDuration = 0f; te.TrackTime = t; te.TimeScale = 0f; sa.Update(0f); sa.LateUpdate();
    foreach (var bf in hero.GetComponentsInChildren<Spine.Unity.BoneFollower>(true)) { bf.Initialize(); bf.LateUpdate(); }
    var view = hero.GetComponentInChildren<HeroTower.Hero.HeroModelView>(true);
    return (model, slot, view.BowVfxAnchor, hero.GetComponent<MeshRenderer>());
}
Bounds PsBounds(GameObject go) { var has = false; var b = new Bounds(); foreach (var r in go.GetComponentsInChildren<ParticleSystemRenderer>(true)) { if (!r.enabled || r.GetComponent<ParticleSystem>().particleCount == 0) continue; if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds); } return b; }
var ws = w.flyArrowTransform.localScale;
// Hàng 1: nổ nòng thường + đạn.
var rel = w.attackA.steps[0].releaseVfxEvents[0];
var dts = new[] { 0f, 0.03f, 0.07f, 0.12f, 0.2f, 0.3f };
for (int i = 0; i < dts.Length; i++)
{
    var (model, slot, tip, _) = Hero("anim_vk_moi/ban_sung1", 0.6f + dts[i], false);
    Play(rel.vfxPrefab, rel.attachToBowAnchor ? tip : slot, rel.offset, Quaternion.Euler(rel.localRotation), rel.localScale, dts[i]);
    var b = Play(L(Ps + "Chrono_Bullet.prefab"), tip, Vector3.zero, Quaternion.identity, ws, 0.1f);
    b.transform.position = tip.position + tip.right * (Mathf.Sign(tip.lossyScale.x) * dts[i] * 20f);
    Shot(0, i, new Vector3(1.5f, 3.5f, -20f), 5.5f);
    UnityEngine.Object.DestroyImmediate(model);
}
// Hàng 2: hit thường (scale gốc prefab) + 3 loại đạn ở cỡ runtime.
var hitPf = w.attackA.steps[0].hitEvents[0].hitVfxPrefab;
var ht = new[] { 0.03f, 0.08f, 0.16f };
for (int i = 0; i < 3; i++) { var go = Play(hitPf, null, new Vector3(100f, 3f, 0f), Quaternion.identity, hitPf.transform.localScale, ht[i]); Shot(1, i, new Vector3(100f, 3f, -20f), 3f); UnityEngine.Object.DestroyImmediate(go); }
var bullets = new[] { "Chrono_Bullet", "Chrono_Bullet_Bolt", "Chrono_Bullet_Final" };
for (int i = 0; i < 3; i++) { var go = Play(L(Ps + bullets[i] + ".prefab"), null, new Vector3(100f, 3f, 0f), Quaternion.identity, Vector3.Scale(ws, modelAbs), 0.1f); log.AppendLine(bullets[i] + " bounds=" + PsBounds(go).size); Shot(1, 3 + i, new Vector3(100f, 3f, -20f), 3f); UnityEngine.Object.DestroyImmediate(go); }
// Hàng 3/4: ban_sung3 tụ lực + khiên + nổ nòng boss (hàng 4 = lật).
var cs = w.attackC.steps[0];
var tt = new[] { 0.45f, 0.6f, 0.75f, 0.9f, 1.05f, 1.2f };
for (int f = 0; f < 2; f++)
for (int i = 0; i < tt.Length; i++)
{
    var (model, slot, tip, heroR) = Hero("anim_vk_moi/ban_sung3", tt[i], f == 1);
    GameObject shield = null;
    foreach (var e in cs.vfxEvents) if (tt[i] >= e.delay) { var g = Play(e.vfxPrefab, e.attachToBowAnchor ? tip : slot, e.offset, Quaternion.Euler(e.localRotation), e.localScale, tt[i] - e.delay); if (e.vfxPrefab.name.Contains("Shield")) shield = g; }
    foreach (var e in cs.releaseVfxEvents) if (tt[i] >= 1.1667f) Play(e.vfxPrefab, e.attachToBowAnchor ? tip : slot, e.offset, Quaternion.Euler(e.localRotation), e.localScale, tt[i] - 1.1667f);
    if (f == 0 && i == 2) { log.AppendLine("hero bounds center=" + heroR.bounds.center + " size=" + heroR.bounds.size); if (shield) log.AppendLine("shield bounds center=" + PsBounds(shield).center + " size=" + PsBounds(shield).size); }
    Shot(2 + f, i, new Vector3(0f, 3.2f, -20f), 5.5f);
    UnityEngine.Object.DestroyImmediate(model);
}
// Hàng 5: trúng boss (quái chuẩn cao 6, scale 1) + nổ đất ở chân.
var bh = cs.hitEvents[0];
var ground = GameObject.CreatePrimitive(PrimitiveType.Quad); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(ground, scene);
ground.transform.position = new Vector3(200f, -0.03f, 2f); ground.transform.localScale = new Vector3(14f, 0.06f, 1f);
var gm = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color")); gm.color = new Color(0.9f, 0.3f, 0.3f); ground.GetComponent<Renderer>().sharedMaterial = gm;
var bt = new[] { 0.03f, 0.1f, 0.18f, 0.26f, 0.35f, 0.5f };
for (int i = 0; i < bt.Length; i++)
{
    var a = Play(bh.hitVfxPrefab, null, new Vector3(200f, 2.75f, 0f), Quaternion.identity, bh.hitVfxPrefab.transform.localScale, bt[i]);
    GameObject g = null;
    if (bt[i] >= bh.groundHitVfxDelay) g = Play(bh.groundHitVfxPrefab, null, new Vector3(200f, 0f, 0f), Quaternion.identity, bh.groundHitVfxPrefab.transform.localScale, bt[i] - bh.groundHitVfxDelay);
    Shot(4, i, new Vector3(200f, 3f, -20f), 5f);
    UnityEngine.Object.DestroyImmediate(a); if (g) UnityEngine.Object.DestroyImmediate(g);
}
RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "gun_" + TAG + "_light.png", sheets[0].EncodeToPNG());
System.IO.File.WriteAllBytes(outDir + "gun_" + TAG + "_dark.png", sheets[1].EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return log.ToString();
