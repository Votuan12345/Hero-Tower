// Ảnh test súng Chrono sau khi dựng lại (nhìn phải như game, nền tối):
// hàng 1 ban_sung1: nổ nòng eff_attack1 + đạn orb ở đầu nòng; hàng 2: hit vet_no + đạn orb / bolt / bolt cuối;
// hàng 3 ban_sung3: tụ lực (0.367) + vòm (0.567) trên hero; hàng 4: trúng boss = chớp sao ở thân + nổ mặt đất ở chân (vạch vàng = mặt đất).
var outDir = @"C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/e8fab47f-f88f-4932-98a7-1b2aa0544695/scratchpad/";
const string Ps = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
System.Func<string, UnityEngine.GameObject> L = p => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Gun_Chrono.asset");
var heroPf = L("Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab");
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var camGo = new UnityEngine.GameObject("cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, scene);
var cam = camGo.AddComponent<UnityEngine.Camera>(); cam.scene = scene; cam.orthographic = true; cam.orthographicSize = 5.5f;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.16f, 0.18f, 0.22f, 1f);
const int W = 240, Cols = 6, Rows = 4; var rt = new UnityEngine.RenderTexture(W, W, 24); cam.targetTexture = rt;
var sheet = new UnityEngine.Texture2D(W * Cols, W * Rows, UnityEngine.TextureFormat.RGBA32, false);
void Shot(int row, int col, UnityEngine.Vector3 camPos, float ortho)
{
    cam.orthographicSize = ortho; cam.transform.position = camPos; cam.Render();
    UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(W, W, UnityEngine.TextureFormat.RGBA32, false);
    tex.ReadPixels(new UnityEngine.Rect(0, 0, W, W), 0, 0); tex.Apply();
    sheet.SetPixels(col * W, (Rows - 1 - row) * W, W, W, tex.GetPixels());
}
UnityEngine.GameObject Play(UnityEngine.GameObject pf, UnityEngine.Transform parent, UnityEngine.Vector3 localPos, UnityEngine.Vector3 scale, float t)
{
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(pf, parent);
    if (parent == null) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
    UnityEditor.PrefabUtility.UnpackPrefabInstance(go, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
    foreach (var mb in go.GetComponents<UnityEngine.MonoBehaviour>()) UnityEngine.Object.DestroyImmediate(mb);
    go.transform.localPosition = localPos; go.transform.localRotation = UnityEngine.Quaternion.identity;
    go.transform.localScale = UnityEngine.Vector3.Scale(pf.transform.localScale, scale);
    foreach (var ps in go.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
        if (ps.transform.parent == null || ps.transform.parent.GetComponentInParent<UnityEngine.ParticleSystem>() == null || ps.gameObject == go) { ps.Simulate(t, true, true); }
    return go;
}
(UnityEngine.GameObject model, UnityEngine.Transform anchor) Hero(string anim, float t)
{
    var model = new UnityEngine.GameObject("Model"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(model, scene);
    model.transform.localScale = new UnityEngine.Vector3(-1f, 1f, 1f);
    var hero = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(heroPf, scene); hero.transform.SetParent(model.transform, false);
    foreach (var wn in new[] { "WingVfx_Front", "WingVfx_Back" }) { var wt = hero.transform.Find(wn); if (wt) wt.gameObject.SetActive(false); }
    var sa = hero.GetComponent<Spine.Unity.SkeletonAnimation>(); sa.Initialize(true);
    var skin = new Spine.Skin("c"); foreach (var n in new[] { "default", "clothes/skin_giap", "weapon/gun" }) { var sk = sa.Skeleton.Data.FindSkin(n); if (sk != null) skin.AddSkin(sk); }
    sa.Skeleton.SetSkin(skin); sa.Skeleton.SetSlotsToSetupPose();
    var te = sa.AnimationState.SetAnimation(0, anim, false); te.MixDuration = 0f; te.TrackTime = t; te.TimeScale = 0f; sa.Update(0f); sa.LateUpdate();
    foreach (var bf in hero.GetComponentsInChildren<Spine.Unity.BoneFollower>(true)) { bf.Initialize(); bf.LateUpdate(); }
    var view = hero.GetComponentInChildren<HeroTower.Hero.HeroModelView>(true);
    return (model, view.BowVfxAnchor);
}
// Hàng 1: nổ nòng thường + đạn orb.
var rel = w.attackA.steps[0].releaseVfxEvents[0];
var dts = new[] { 0f, 0.03f, 0.07f, 0.12f, 0.2f, 0.3f };
for (int i = 0; i < dts.Length; i++)
{
    var (model, anchor) = Hero("anim_vk_moi/ban_sung1", 0.6f + dts[i]);
    Play(rel.vfxPrefab, anchor, rel.offset, rel.localScale, dts[i]);
    var b = Play(L(Ps + "Chrono_Bullet.prefab"), anchor, new UnityEngine.Vector3(1.2f + dts[i] * 18f, 0f, 0f), UnityEngine.Vector3.one, 0.1f);
    Shot(0, i, new UnityEngine.Vector3(4f, 4.5f, -20f), 5.5f);
    UnityEngine.Object.DestroyImmediate(model);
}
// Hàng 2: hit vet_no 4 khung + đạn orb, bolt.
var hitPf = w.attackA.steps[0].hitEvents[0].hitVfxPrefab;
var ht = new[] { 0.02f, 0.06f, 0.12f, 0.2f };
for (int i = 0; i < 4; i++) { var go = Play(hitPf, null, new UnityEngine.Vector3(100f, 3f, 0f), UnityEngine.Vector3.one, ht[i]); Shot(1, i, new UnityEngine.Vector3(100f, 3f, -20f), 4f); UnityEngine.Object.DestroyImmediate(go); }
{ var go = Play(L(Ps + "Chrono_Bullet.prefab"), null, new UnityEngine.Vector3(100f, 3f, 0f), UnityEngine.Vector3.one, 0.1f); Shot(1, 4, new UnityEngine.Vector3(100f, 3f, -20f), 2.5f); UnityEngine.Object.DestroyImmediate(go); }
{ var go = Play(L(Ps + "Chrono_Bullet_Bolt.prefab"), null, new UnityEngine.Vector3(100f, 3f, 0f), UnityEngine.Vector3.one, 0.1f); Shot(1, 5, new UnityEngine.Vector3(100f, 3f, -20f), 2.5f); UnityEngine.Object.DestroyImmediate(go); }
// Hàng 3: tụ lực + vòm trên hero (ban_sung3).
var cs = w.attackC.steps[0];
var tt = new[] { 0.4f, 0.5f, 0.6f, 0.72f, 0.85f, 1.0f };
for (int i = 0; i < tt.Length; i++)
{
    var (model, anchor) = Hero("anim_vk_moi/ban_sung3", tt[i]);
    foreach (var e in cs.vfxEvents) if (tt[i] >= e.delay) Play(e.vfxPrefab, model.transform, e.offset, e.localScale, tt[i] - e.delay);
    Shot(2, i, new UnityEngine.Vector3(0f, 4f, -20f), 6.5f);
    UnityEngine.Object.DestroyImmediate(model);
}
// Hàng 4: trúng boss (quái chuẩn cao 6, scale 1).
var bh = cs.hitEvents[0];
var ground = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Quad); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(ground, scene);
ground.transform.position = new UnityEngine.Vector3(200f, -0.03f, 2f); ground.transform.localScale = new UnityEngine.Vector3(14f, 0.06f, 1f);
var gm = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Unlit") ?? UnityEngine.Shader.Find("Unlit/Color")); gm.color = new UnityEngine.Color(0.9f, 0.75f, 0.3f); ground.GetComponent<UnityEngine.Renderer>().sharedMaterial = gm;
var bt = new[] { 0.03f, 0.1f, 0.18f, 0.26f, 0.35f, 0.5f };
for (int i = 0; i < bt.Length; i++)
{
    var a = Play(bh.hitVfxPrefab, null, new UnityEngine.Vector3(200f, 2.75f, 0f), UnityEngine.Vector3.one, bt[i]);
    UnityEngine.GameObject g = null;
    if (bt[i] >= bh.groundHitVfxDelay) g = Play(bh.groundHitVfxPrefab, null, new UnityEngine.Vector3(200f, 0f, 0f), UnityEngine.Vector3.one, bt[i] - bh.groundHitVfxDelay);
    Shot(3, i, new UnityEngine.Vector3(200f, 3f, -20f), 5f);
    UnityEngine.Object.DestroyImmediate(a); if (g) UnityEngine.Object.DestroyImmediate(g);
}
UnityEngine.RenderTexture.active = null;
System.IO.File.WriteAllBytes(outDir + "gun_rebuild.png", sheet.EncodeToPNG());
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
return "ok";
