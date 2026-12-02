// Súng Chrono dựng lại theo đúng bên 2D (user chốt 2026-12-02). Idempotent.
// A/B/Trap (ban_sung1/2): nổ nòng = eff_attack1 (bỏ Traveling streak/orb), đạn = Traveling orb + streak, hit = vet_no (không scale theo quái).
// Boss (ban_sung3): eff_tu_luc @0.367 = xoáy quanh hero, eff_vong_bao_ve @0.567 = vòm bao hero; mỗi stard_gun: tia sao nòng + đạn Gun_Bolt
//   (viên cuối to) + chớp sao ở thân boss + nổ mặt đất (flipbook hàng 3 + Gun_Ground_Burst) ở chân boss mỗi viên.
UnityEditor.AssetDatabase.Refresh();
const string Ps = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
const string G = Ps + "Gun/";
var log = new System.Text.StringBuilder();
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
System.Func<string, UnityEngine.Material> Mat = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(Ps + "Materials/" + n + ".mat");

// ---------- Texture + material flipbook hàng 3 ----------
{
    var texPath = Ps + "Textures/Gun_GroundBurst_7f.png";
    var refImp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(Ps + "Textures/Gun_Vortex_7f.png");
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texPath);
    var ts = new UnityEditor.TextureImporterSettings(); refImp.ReadTextureSettings(ts); imp.SetTextureSettings(ts);
    imp.textureCompression = refImp.textureCompression; imp.maxTextureSize = refImp.maxTextureSize;
    imp.SaveAndReimport();
    var matPath = Ps + "Materials/Gun_GroundBurst_7f_Add.mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath);
    if (m == null) { m = new UnityEngine.Material(Mat("Gun_Vortex_7f_Add")); UnityEditor.AssetDatabase.CreateAsset(m, matPath); }
    else m.CopyPropertiesFromMaterial(Mat("Gun_Vortex_7f_Add"));
    m.mainTexture = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texPath);
    UnityEditor.EditorUtility.SetDirty(m);
    log.Append("tex+mat; ");
}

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
    { var c = root.transform.GetChild(i); if (!keep.Contains(c.name)) UnityEngine.Object.DestroyImmediate(c.gameObject); }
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
        var r = ps.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.maxParticleSize = 5f;
        if (local && ps.gameObject != root) r.alignment = UnityEngine.ParticleSystemRenderSpace.Local;
    }
}
UnityEngine.GameObject Save(UnityEngine.GameObject go, string name)
{
    go.name = name; go.SetActive(true);
    var p = UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, G + name + ".prefab");
    UnityEngine.Object.DestroyImmediate(go); log.Append(name + " "); return p;
}
UnityEngine.GameObject Empty(string name, float duration)
{
    var go = new UnityEngine.GameObject(name); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>(); ps.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var m = ps.main; m.loop = false; m.duration = duration; var em = ps.emission; em.enabled = false;
    go.GetComponent<UnityEngine.ParticleSystemRenderer>().enabled = false;
    return go;
}
UnityEngine.Transform CopyChild(UnityEngine.GameObject root, string srcPrefab, string child, string newName)
{
    var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(srcPrefab).transform.Find(child);
    var c = UnityEngine.Object.Instantiate(src.gameObject, root.transform, false); c.name = newName;
    var ps = c.GetComponent<UnityEngine.ParticleSystem>(); var m = ps.main; m.startDelay = 0f; m.loop = false; m.playOnAwake = true;
    return c.transform;
}

// ---------- A/B/Trap ----------
// Nổ nòng: eff_attack1 bỏ đạn; gốc nòng = (0, 1.05) của eff, lùi delay 0.033 để sóng ra đúng lúc nhả đạn.
var shot = Inst(Ps + "eff_attack1.prefab");
Keep(shot, "Shockwave 01", "Shockwave 02", "Cyan halo", "Stretched halo");
Shift(shot, new UnityEngine.Vector3(0f, -1.05f, 0f), -0.033f);
Finish(shot, true, 0.45f);
var muzzleShotPf = Save(shot, "Gun_MuzzleShot_Chrono");

// Hit: vet_no, tâm nổ về gốc.
var vet = Inst(Ps + "vet_no.prefab");
Shift(vet, new UnityEngine.Vector3(-0.05f, -0.53f, 0f), -0.0667f);
vet.transform.localScale = UnityEngine.Vector3.one * 0.6f;
Finish(vet, false, 0.35f);
var hitPf = Save(vet, "Gun_Hit_Chrono");

// Đạn: Traveling orb (flipbook 7 khung, lặp) + Traveling streak làm đuôi.
{
    var path = Ps + "Chrono_Bullet.prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    foreach (var n in new[] { "Core", "Glow", "Trail", "Orb", "Streak" }) { var t = root.transform.Find(n); if (t) UnityEngine.Object.DestroyImmediate(t.gameObject); }
    var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Ps + "eff_attack1.prefab");
    foreach (var (child, name, x, sx, sy) in new[] { ("Traveling streak", "Streak", -1.0f, 2.93f, 0.93f), ("Traveling orb", "Orb", 0f, 1.92f, 1.2f) })
    {
        var c = UnityEngine.Object.Instantiate(src.transform.Find(child).gameObject, root.transform, false); c.name = name;
        c.transform.localPosition = new UnityEngine.Vector3(x, 0f, 0f); c.transform.localRotation = UnityEngine.Quaternion.identity; c.transform.localScale = UnityEngine.Vector3.one;
        var ps = c.GetComponent<UnityEngine.ParticleSystem>();
        var m = ps.main; m.loop = true; m.playOnAwake = true; m.startDelay = 0f; m.duration = 0.233f; m.startLifetime = 0.233f; m.startSpeed = 0f;
        m.startSize3D = true; m.startSizeX = sx * 1.25f; m.startSizeY = sy * 1.25f; m.startSizeZ = 1f;
        m.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local;
        var em = ps.emission; em.enabled = true; em.rateOverTime = 0f; em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, 1) });
        var r = c.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.alignment = UnityEngine.ParticleSystemRenderSpace.Local; r.maxParticleSize = 5f;
        if (name == "Orb") r.sortingOrder += 1;
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.Append("Chrono_Bullet(orb) ");
}

// ---------- Boss ----------
// Đạn Boss thường = Gun_Bolt cỡ thường (copy Chrono_Bullet_Final rồi thu nhỏ).
{
    var boltPath = Ps + "Chrono_Bullet_Bolt.prefab";
    if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(boltPath) == null)
        UnityEditor.AssetDatabase.CopyAsset(Ps + "Chrono_Bullet_Final.prefab", boltPath);
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(boltPath);
    var m = root.transform.Find("Core").GetComponent<UnityEngine.ParticleSystem>().main; m.startSize3D = true; m.startSizeX = 2.4f; m.startSizeY = 0.96f;
    root.name = "Chrono_Bullet_Bolt";
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, boltPath); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.Append("Chrono_Bullet_Bolt ");
}
var boltPf = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Player.ArrowProjectile>(Ps + "Chrono_Bullet_Bolt.prefab");
var finalPf = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Player.ArrowProjectile>(Ps + "Chrono_Bullet_Final.prefab");

// Chớp sao ở thân boss.
var hb = Inst(Ps + "eff_ban_sung3.prefab");
Keep(hb, "Impact flash", "Impact sparks");
Shift(hb, new UnityEngine.Vector3(-4.2f, -0.02f, 0f), -0.2f);
hb.transform.localScale = UnityEngine.Vector3.one * 2.4f;
Finish(hb, false, 0.4f);
var hitBossPf = Save(hb, "Gun_HitBoss_Chrono");

// Nổ mặt đất ở chân boss: flipbook hàng 3 (vòng sáng nằm ở y=0) + nổ hắt Gun_Ground_Burst ở đỉnh.
var gb = Empty("Gun_GroundBurst_Chrono", 0.6f);
{
    var c = CopyChild(gb, Ps + "eff_ban_sung3.prefab", "Electric vortex", "Ground burst");
    var ps = c.GetComponent<UnityEngine.ParticleSystem>(); var m = ps.main; m.startLifetime = 0.35f;
    m.startSize3D = true; m.startSizeX = 2.12f; m.startSizeY = 1.53f;
    c.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = Mat("Gun_GroundBurst_7f_Add");
    c.localPosition = new UnityEngine.Vector3(0f, 0.22f * 1.53f, 0f);
    var f = CopyChild(gb, Ps + "eff_ban_sung3.prefab", "Ground fissure", "Ground spikes");
    var fm = f.GetComponent<UnityEngine.ParticleSystem>().main; fm.startDelay = 0.08f;
    f.localPosition = new UnityEngine.Vector3(0f, 0.43f * fm.startSizeY.constant, 0f);
}
gb.transform.localScale = UnityEngine.Vector3.one * 2.4f;
Finish(gb, false, 0.6f);
var groundPf = Save(gb, "Gun_GroundBurst_Chrono");

// Tụ lực (eff_tu_luc): xoáy quanh thân hero.
var ch = Empty("Gun_Charge_Chrono", 0.5f);
CopyChild(ch, Ps + "eff_ban_sung3.prefab", "Electric vortex", "Charge vortex").localPosition = UnityEngine.Vector3.zero;
ch.transform.localScale = UnityEngine.Vector3.one * 2.5f;
Finish(ch, false, 0.5f);
var chargePf = Save(ch, "Gun_Charge_Chrono");

// Vòm bảo vệ (eff_vong_bao_ve): đáy vòm nằm ở chân hero (y=0).
var sh = Empty("Gun_Shield_Chrono", 0.6f);
{
    var c = CopyChild(sh, Ps + "eff_ban_sung3.prefab", "Crackling dome", "Shield dome");
    var m = c.GetComponent<UnityEngine.ParticleSystem>().main;
    c.localPosition = new UnityEngine.Vector3(0f, 0.35f * m.startSizeY.constant, 0f);
}
sh.transform.localScale = UnityEngine.Vector3.one * 3.2f;
Finish(sh, false, 0.6f);
var shieldPf = Save(sh, "Gun_Shield_Chrono");
UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);

// ---------- Data ----------
var starPf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(G + "Gun_Muzzle_Chrono.prefab");
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Gun_Chrono.asset");
HeroTower.Entities.WeaponAttackVFXEvent Ev(UnityEngine.GameObject pf, float delay, UnityEngine.Vector3 off, float scale, bool anchor) => new HeroTower.Entities.WeaponAttackVFXEvent
{ vfxPrefab = pf, offset = off, delay = delay, localRotation = UnityEngine.Vector3.zero, localScale = UnityEngine.Vector3.one * scale, attachToBowAnchor = anchor };
void NormalHit(HeroTower.Entities.AttackHitEvent h)
{
    h.shotMode = HeroTower.Entities.BowShotMode.Single; h.hitVfxPrefab = hitPf; h.scaleHitVfxByTargetHeight = false;
    h.groundHitVfxPrefab = null;
}
void BossHit(HeroTower.Entities.AttackHitEvent h)
{
    h.shotMode = HeroTower.Entities.BowShotMode.Single; h.hitVfxPrefab = hitBossPf;
    h.scaleHitVfxByTargetHeight = true; h.hitVfxReferenceHeight = 6f; h.hitVfxScaleRange = new UnityEngine.Vector2(0.8f, 2.5f);
    h.groundHitVfxPrefab = groundPf; h.groundHitVfxKillOnly = false; h.groundHitVfxDelay = 0.05f; h.groundHitVfxLifetime = 1.0f;
}
foreach (var seq in new[] { w.attackA, w.attackB, w.attackTrap })
{
    if (seq == null || seq.steps.Count == 0) continue;
    var s = seq.steps[0];
    foreach (var h in s.hitEvents) NormalHit(h);
    s.releaseVfxEvents = new System.Collections.Generic.List<HeroTower.Entities.WeaponAttackVFXEvent> { Ev(muzzleShotPf, 0f, UnityEngine.Vector3.zero, 0.7f, true) };
    s.hasFinalShot = false; s.finalReleaseVfxEvents = new System.Collections.Generic.List<HeroTower.Entities.WeaponAttackVFXEvent>();
    s.flyArrowPrefabOverride = null;
    log.Append("| " + s.animationName + " ");
}
{
    var s = w.attackC.steps[0];
    foreach (var h in s.hitEvents) BossHit(h);
    s.hasFinalShot = true; BossHit(s.finalShotHit);
    s.flyArrowPrefabOverride = boltPf; s.finalShotArrowPrefab = finalPf;
    s.releaseVfxEvents = new System.Collections.Generic.List<HeroTower.Entities.WeaponAttackVFXEvent> { Ev(starPf, 0f, UnityEngine.Vector3.zero, 2.2f, true) };
    s.finalReleaseVfxEvents = new System.Collections.Generic.List<HeroTower.Entities.WeaponAttackVFXEvent> { Ev(starPf, 0f, UnityEngine.Vector3.zero, 2.9f, true) };
    s.vfxEvents = new System.Collections.Generic.List<HeroTower.Entities.WeaponAttackVFXEvent>
    {
        Ev(chargePf, 0.367f, new UnityEngine.Vector3(0f, 2.8f, 0f), 1f, false),
        Ev(shieldPf, 0.567f, UnityEngine.Vector3.zero, 1f, false),
    };
    log.Append("| " + s.animationName + " boss");
}
UnityEditor.EditorUtility.SetDirty(w);
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
