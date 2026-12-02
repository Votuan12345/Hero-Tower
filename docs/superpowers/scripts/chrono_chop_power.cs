// Tăng lực đòn chém bổ Chrono (user duyệt 2026-12-02). Idempotent.
// 1) Khớp nhịp: kiếm cắm đất ≈0.83s → hit + Ground 0.84, Slash 0.8.
// 2) Feel HeavySlam trong CombatFeel_Player: rung Skill (0.22s), hit-stop 0.1s, đẩy lùi mạnh.
// 3) Khung va chạm trong Chop4_Ground: tia tỏa tròn 0.09s, chớp 2 khung to hơn, bụi lăn nhanh/rộng hơn.
// 4) SFX tạm: Explosive Arrow (nổ ở 0.6s trong file) → phát ở 0.24 để tiếng nổ trùng 0.84.
var log = new System.Text.StringBuilder();
const string PsDir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
const float Impact = 0.84f;

// ---- 2) Feel preset ----
var db = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Core.CombatFeelPresetDatabaseSO>("Assets/_Game/Data/Configs/Combat/CombatFeel_Player.asset");
var entry = db.specialPresets.Find(e => e.type == HeroTower.Core.CombatFeelSequenceType.HeavySlam);
if (entry == null) { entry = new HeroTower.Core.CombatFeelSpecialEntry { type = HeroTower.Core.CombatFeelSequenceType.HeavySlam }; db.specialPresets.Add(entry); }
entry.preset.shakeType = HeroTower.Shared.CameraShakeType.Skill; // BossSmash 0.5s quá nặng cho đòn A lặp lại
entry.preset.hitStopDuration = 0.1f;
entry.preset.knockbackDistance = 0.4f;
entry.preset.knockbackDuration = 0.1f;
entry.preset.deathLaunch.mode = HeroTower.Core.DeathLaunchMode.Crush;
UnityEditor.EditorUtility.SetDirty(db);

// ---- 1) + 4) Data ----
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset");
var step = w.attackA.steps.Find(s => s.animationName == "sword_attacks_1");
foreach (var h in step.hitEvents) { h.delay = Impact; h.feelType = HeroTower.Core.CombatFeelSequenceType.HeavySlam; }
foreach (var e in step.vfxEvents)
{
    if (e.vfxPrefab == null) continue;
    if (e.vfxPrefab.name.StartsWith("Chop3_Slash")) e.delay = 0.8f;
    else if (e.vfxPrefab.name.StartsWith("Chop4_Ground")) e.delay = Impact;
}
var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>("Assets/_Game/AudioClip/Explosive Arrow.ogg");
step.audioEvents.Clear();
step.audioEvents.Add(new HeroTower.Entities.WeaponAttackAudioEvent { clip = clip, delay = Impact - 0.6f });
UnityEditor.EditorUtility.SetDirty(w);

// ---- 3) Khung va chạm ----
const string groundPath = PsDir + "Sword/Chop4_Ground_Chrono.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(groundPath);
var rayMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(PsDir + "Materials/Shot_Ray_Add.mat");
var old = root.transform.Find("Impact rays"); if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
{
    var go = new UnityEngine.GameObject("Impact rays"); go.transform.SetParent(root.transform, false);
    go.transform.localPosition = new UnityEngine.Vector3(0f, 0.35f, 0f);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>();
    ps.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var m = ps.main; m.loop = false; m.duration = 0.3f; m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.07f, 0.11f);
    m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(26f, 36f); m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.28f, 0.42f);
    m.startColor = new UnityEngine.Color(0.85f, 1f, 1f, 1f); m.maxParticles = 20;
    m.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local; m.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, 16) });
    var sh = ps.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = 0.35f; sh.radiusThickness = 0f; sh.arc = 180f; sh.scale = new UnityEngine.Vector3(1f, 0.8f, 1f);
    var col = ps.colorOverLifetime; col.enabled = true;
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0), new UnityEngine.GradientColorKey(new UnityEngine.Color(0.37f, 0.91f, 1f), 1) },
              new[] { new UnityEngine.GradientAlphaKey(1, 0), new UnityEngine.GradientAlphaKey(1, 0.4f), new UnityEngine.GradientAlphaKey(0, 1) });
    col.color = g;
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = rayMat; r.renderMode = UnityEngine.ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 2.5f;
    r.sortingLayerName = "VFX"; r.sortingOrder = 10; r.maxParticleSize = 5f;
}
var flash = root.transform.Find("Contact flash").GetComponent<UnityEngine.ParticleSystem>();
{ var m = flash.main; m.startLifetime = 0.07f; m.startSizeX = 4.4f; m.startSizeY = 2.0f;
  var col = flash.colorOverLifetime; var g = new UnityEngine.Gradient();
  g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1) },
            new[] { new UnityEngine.GradientAlphaKey(1, 0), new UnityEngine.GradientAlphaKey(1, 0.5f), new UnityEngine.GradientAlphaKey(0, 1) });
  col.color = g; }
var dust = root.transform.Find("Floor dust").GetComponent<UnityEngine.ParticleSystem>();
{ var m = dust.main; m.startDelay = 0f; m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(3.6f, 5.4f); m.maxParticles = 16;
  dust.emission.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, 12) }); }
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, groundPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);

UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("hit=" + step.hitEvents[0].delay + " feel=" + step.hitEvents[0].feelType + " audio=" + (clip ? clip.name : "null") + "@" + step.audioEvents[0].delay);
foreach (var e in step.vfxEvents) log.AppendLine(e.vfxPrefab.name + " d=" + e.delay);
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\chop_power.txt", log.ToString());
return "ok";
