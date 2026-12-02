// VFX súng Chrono (user chốt 2026-12-02). Tách từ VFX 2D eff_ban_sung3 / eff_attack1 + texture Gun_*. Idempotent.
//  Đạn: Chrono_Bullet (giữ GUID) lõi Gun_Bolt + glow + đuôi; Chrono_Bullet_Final to hơn (viên cuối Boss).
//  Nổ nòng: Gun/Gun_Muzzle_Chrono (tia sao) cho mọi viên thường; Gun/Gun_MuzzleBoss_Chrono (vòng sóng eff_attack1) cho viên cuối Boss.
//  Hit: Gun/Gun_Hit_Chrono (chớp + tia + xoáy điện); Gun/Gun_HitBoss_Chrono (+ vòm điện). Hit scale theo chiều cao quái (data).
//  Data: A/B/Trap = 1 viên/lần nhả (Single); Boss ban_sung3 = 2 viên thường + viên cuối (hasFinalShot).
var log = new System.Text.StringBuilder();
const string Ps = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
const string Out = Ps + "Gun/";
if (!UnityEditor.AssetDatabase.IsValidFolder(Ps + "Gun")) UnityEditor.AssetDatabase.CreateFolder(Ps.TrimEnd('/'), "Gun");
System.Func<string, UnityEngine.Material> Mat = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(Ps + "Materials/" + n + ".mat");
System.Func<string, UnityEngine.Color> hex = h => { UnityEngine.ColorUtility.TryParseHtmlString(h, out var c); return c; };
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();

UnityEngine.GameObject Inst(string path)
{
    var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(src, scene);
    UnityEditor.PrefabUtility.UnpackPrefabInstance(go, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
    return go;
}
void Keep(UnityEngine.GameObject root, params string[] names)
{
    var keep = new System.Collections.Generic.HashSet<string>(names);
    for (int i = root.transform.childCount - 1; i >= 0; i--)
    {
        var c = root.transform.GetChild(i);
        if (!keep.Contains(c.name)) UnityEngine.Object.DestroyImmediate(c.gameObject);
    }
}
void Shift(UnityEngine.GameObject root, UnityEngine.Vector3 dPos, float dDelay)
{
    foreach (UnityEngine.Transform c in root.transform)
    {
        c.localPosition += dPos;
        var ps = c.GetComponent<UnityEngine.ParticleSystem>(); if (!ps) continue;
        var m = ps.main; m.startDelay = UnityEngine.Mathf.Max(0f, m.startDelay.constant + dDelay);
    }
}
void Finish(UnityEngine.GameObject root, bool local, float duration)
{
    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var m = ps.main; m.loop = false; m.playOnAwake = true;
        if (ps.gameObject == root) { m.duration = duration; var em = ps.emission; em.enabled = false; }
        var r = ps.GetComponent<UnityEngine.ParticleSystemRenderer>();
        r.maxParticleSize = 5f;
        if (local && ps.gameObject != root) r.alignment = UnityEngine.ParticleSystemRenderSpace.Local;
    }
}
UnityEngine.GameObject Save(UnityEngine.GameObject go, string name)
{
    go.name = name;
    var p = UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, Out + name + ".prefab");
    UnityEngine.Object.DestroyImmediate(go);
    log.Append(name + " ");
    return p;
}

// ---------- Nổ nòng ----------
var muzzle = Inst(Ps + "eff_ban_sung3.prefab");
Keep(muzzle, "Muzzle flash");
Finish(muzzle, true, 0.3f);
var muzzlePf = Save(muzzle, "Gun_Muzzle_Chrono");

var muzzleBoss = Inst(Ps + "eff_attack1.prefab");
Shift(muzzleBoss, new UnityEngine.Vector3(-0.2f, -1.0f, 0f), 0f);
Finish(muzzleBoss, true, 0.45f);
var muzzleBossPf = Save(muzzleBoss, "Gun_MuzzleBoss_Chrono");

// ---------- Hit ----------
var hit = Inst(Ps + "eff_ban_sung3.prefab");
Keep(hit, "Impact flash", "Impact sparks", "Electric vortex");
Shift(hit, new UnityEngine.Vector3(-4.2f, -0.02f, 0f), -0.2f);
hit.transform.localScale = UnityEngine.Vector3.one * 1.8f;
Finish(hit, false, 0.45f);
var hitPf = Save(hit, "Gun_Hit_Chrono");

var hitBoss = Inst(Ps + "eff_ban_sung3.prefab");
Keep(hitBoss, "Impact flash", "Impact sparks", "Electric vortex", "Crackling dome");
Shift(hitBoss, new UnityEngine.Vector3(-4.2f, -0.02f, 0f), -0.2f);
{ var d = hitBoss.transform.Find("Crackling dome").GetComponent<UnityEngine.ParticleSystem>().main; d.startDelay = 0.12f; }
hitBoss.transform.localScale = UnityEngine.Vector3.one * 2.4f;
Finish(hitBoss, false, 0.7f);
var hitBossPf = Save(hitBoss, "Gun_HitBoss_Chrono");

// ---------- Đạn (sửa tại chỗ, giữ GUID) ----------
void Bullet(string path, float coreX, float coreY, float glow, float trailSize)
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    var core = root.transform.Find("Core").GetComponent<UnityEngine.ParticleSystem>();
    { var m = core.main; m.loop = true; m.duration = 0.5f; m.startLifetime = 0.5f; m.startSize3D = true; m.startSizeX = coreX; m.startSizeY = coreY; m.startSizeZ = 1f; m.startColor = UnityEngine.Color.white;
      var r = core.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.sharedMaterial = Mat("Gun_Bolt_Add"); r.alignment = UnityEngine.ParticleSystemRenderSpace.Local; r.maxParticleSize = 5f; }
    var gl = root.transform.Find("Glow").GetComponent<UnityEngine.ParticleSystem>();
    { var m = gl.main; m.loop = true; m.duration = 0.5f; m.startLifetime = 0.5f; m.startSize3D = false; m.startSize = glow; m.startColor = hex("#4FD8FF");
      gl.GetComponent<UnityEngine.ParticleSystemRenderer>().maxParticleSize = 5f; }
    var tt = root.transform.Find("Trail");
    if (!tt) { tt = new UnityEngine.GameObject("Trail").transform; tt.SetParent(root.transform, false); tt.gameObject.AddComponent<UnityEngine.ParticleSystem>(); }
    tt.SetSiblingIndex(0);
    var tr = tt.GetComponent<UnityEngine.ParticleSystem>();
    tr.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    { var m = tr.main; m.loop = true; m.playOnAwake = true; m.duration = 0.5f; m.startLifetime = 0.14f; m.startSpeed = 0f; m.startSize = trailSize; m.startColor = hex("#7FE8FF");
      m.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World; m.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
      var em = tr.emission; em.enabled = true; em.rateOverTime = 0f; em.rateOverDistance = 22f; em.SetBursts(new UnityEngine.ParticleSystem.Burst[0]);
      var sh = tr.shape; sh.enabled = false;
      var sol = tr.sizeOverLifetime; sol.enabled = true; sol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
      var col = tr.colorOverLifetime; col.enabled = true; var g = new UnityEngine.Gradient();
      g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(hex("#2F6BFF"), 1f) }, new[] { new UnityEngine.GradientAlphaKey(0.8f, 0f), new UnityEngine.GradientAlphaKey(0f, 1f) });
      col.color = g;
      var r = tt.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.sharedMaterial = Mat("Soft_Glow_Add"); r.maxParticleSize = 5f;
      var cr = core.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.sortingLayerID = cr.sortingLayerID; r.sortingOrder = cr.sortingOrder - 1; }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.Append(System.IO.Path.GetFileNameWithoutExtension(path) + " ");
}
Bullet(Ps + "Chrono_Bullet.prefab", 1.6f, 0.63f, 0.9f, 0.45f);
Bullet(Ps + "Chrono_Bullet_Final.prefab", 2.8f, 1.1f, 1.7f, 0.8f);
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);

// ---------- Data ----------
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Gun_Chrono.asset");
var finalBullet = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Player.ArrowProjectile>(Ps + "Chrono_Bullet_Final.prefab");
HeroTower.Entities.WeaponAttackVFXEvent Release(UnityEngine.GameObject pf) => new HeroTower.Entities.WeaponAttackVFXEvent
{ vfxPrefab = pf, offset = UnityEngine.Vector3.zero, delay = 0f, localRotation = UnityEngine.Vector3.zero, localScale = UnityEngine.Vector3.one, attachToBowAnchor = true };
void SetHit(HeroTower.Entities.AttackHitEvent h, UnityEngine.GameObject vfx)
{
    h.shotMode = HeroTower.Entities.BowShotMode.Single; h.hitVfxPrefab = vfx;
    h.scaleHitVfxByTargetHeight = true; h.hitVfxReferenceHeight = 6f; h.hitVfxScaleRange = new UnityEngine.Vector2(0.8f, 2.5f);
}
foreach (var seq in new[] { w.attackA, w.attackB, w.attackTrap, w.attackC })
{
    if (seq == null || seq.steps.Count == 0) continue;
    var s = seq.steps[0];
    SetHit(s.hitEvents[0], hitPf);
    s.releaseVfxEvents = new System.Collections.Generic.List<HeroTower.Entities.WeaponAttackVFXEvent> { Release(muzzlePf) };
    if (seq == w.attackC)
    {
        s.hasFinalShot = true;
        var f = UnityEngine.JsonUtility.FromJson<HeroTower.Entities.AttackHitEvent>(UnityEngine.JsonUtility.ToJson(s.hitEvents[0]));
        SetHit(f, hitBossPf);
        s.finalShotHit = f;
        s.finalShotArrowPrefab = finalBullet;
        s.finalReleaseVfxEvents = new System.Collections.Generic.List<HeroTower.Entities.WeaponAttackVFXEvent> { Release(muzzleBossPf) };
    }
    log.Append("| " + s.animationName + " ");
}
UnityEditor.EditorUtility.SetDirty(w);
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
