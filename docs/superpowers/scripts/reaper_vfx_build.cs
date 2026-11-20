// Dựng VFX Mini Reaper: Prefabs/Pet/Vfx/Reaper_{Trail,Aura,Summon,Vanish,Beam,Hit,Soul,Transfer} + gán Pet_MiniReaper.asset.
// Chạy: unity command eval_file <file> --detach. CHÚ Ý: chỉ ghi đè prefab Reaper_* và material M_Reaper_*.
// Texture vẽ riêng (Texture/VFX/Pet/Reaper) gắn bằng reaper_vfx_textures.cs — nếu chạy lại script này thì phải chạy tiếp script đó.
// Prefab Reaper_Aura/Hit/Soul đã được user chỉnh tay sau script này (vd. Soul bỏ DarkGlow) → không chạy lại nếu không cần.
var texDir = "Assets/Epic Toon FX/Textures/";
var matDir = "Assets/_Game/Materials/Particle/Pet/";
var vfxDir = "Assets/_Game/Prefabs/Pet/Vfx/";
var shader = UnityEngine.Shader.Find("HeroTower/VFX/Particle Blend");

System.Func<string, string, bool, UnityEngine.Material> mat = (name, tex, additive) =>
{
    var path = matDir + name + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    m.shader = shader;
    m.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texDir + tex + ".png"));
    m.SetFloat("_Emission", additive ? 1.2f : 1f);
    m.SetFloat("_Opacity", 1f);
    m.SetFloat("_SrcBlend", 5f);
    m.SetFloat("_DstBlend", additive ? 1f : 10f);
    m.SetFloat("_SrcBlendAlpha", 1f);
    m.SetFloat("_DstBlendAlpha", additive ? 1f : 10f);
    m.SetFloat("_ZWrite", 0f);
    m.renderQueue = 3000;
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
};
System.Func<string, UnityEngine.Material> load = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + n + ".mat");
var mSmoke = mat("M_Reaper_Smoke", "cloud_2x2_soft", false);
var mSpirit = mat("M_Reaper_Spirit", "evil_spirit", true);
var mRune = mat("M_Reaper_Rune", "magic_runecircle", true);
var mLine = mat("M_Reaper_Line", "magic_line", true);
var mSpiritBlend = mat("M_Reaper_SpiritBlend", "evil_spirit", false);
var mGlowDark = mat("M_Reaper_GlowDark", "glow3", false);
var mRing = load("M_Pet_RingThin");
var mGlow = load("M_Frost_Glow");
var mSparkle = load("M_Frost_Sparkle");
var mStreak = load("M_Frost_Streak");
var mShock = load("M_Frost_Ring");

var violet = new UnityEngine.Color(0.62f, 0.3f, 1f, 1f);
var pink = new UnityEngine.Color(0.95f, 0.5f, 1f, 1f);
var smoke = new UnityEngine.Color(0.35f, 0.15f, 0.55f, 0.75f);
var deep = new UnityEngine.Color(0.5f, 0.18f, 0.9f, 0.9f);
var white = UnityEngine.Color.white;

System.Func<UnityEngine.Color, UnityEngine.ParticleSystem.MinMaxGradient> fade = c =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(white, 0f), new UnityEngine.GradientColorKey(c, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(1f, 0.1f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    return new UnityEngine.ParticleSystem.MinMaxGradient(g);
};
System.Func<float, float, UnityEngine.ParticleSystem.MinMaxCurve> curve = (a, b) =>
    new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.EaseInOut(0f, a, 1f, b));

// order: lệch so với renderer tham chiếu (âm = sau).
System.Func<string, UnityEngine.Transform, UnityEngine.Material, bool, bool, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Vector2, float, int, UnityEngine.Color, int, UnityEngine.ParticleSystem> ps =
    (name, parent, m, world, loop, life, speed, size, rate, burst, color, order) =>
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(parent, false);
    var p = go.AddComponent<UnityEngine.ParticleSystem>();
    p.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var main = p.main;
    main.duration = loop ? 1f : 0.8f;
    main.loop = loop;
    main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(life.x, life.y);
    main.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(speed.x, speed.y);
    main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(size.x, size.y);
    main.startColor = color;
    main.simulationSpace = world ? UnityEngine.ParticleSystemSimulationSpace.World : UnityEngine.ParticleSystemSimulationSpace.Local;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    main.maxParticles = 100;
    var em = p.emission;
    em.rateOverTime = rate;
    if (burst > 0) em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)burst) });
    var col = p.colorOverLifetime; col.enabled = true; col.color = fade(color);
    var shape = p.shape; shape.enabled = false;
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = m;
    r.sortingLayerName = "Entity";
    r.sortingOrder = order;
    r.maxParticleSize = 5f;
    return p;
};
System.Action<UnityEngine.ParticleSystem, float, float> grow = (p, a, b) => { var s = p.sizeOverLifetime; s.enabled = true; s.size = curve(a, b); };
System.Action<UnityEngine.ParticleSystem, float> circle = (p, radius) => { var sh = p.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = radius; };
System.Action<UnityEngine.ParticleSystem, int, int> sheet = (p, x, y) =>
{
    var t = p.textureSheetAnimation; t.enabled = true; t.numTilesX = x; t.numTilesY = y;
    t.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
    t.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f, x * y);
    t.cycleCount = 1;
};
System.Action<UnityEngine.ParticleSystem, float> spin = (p, z) => { var rot = p.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-z, z); var m = p.main; m.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.28f); };
System.Action<UnityEngine.ParticleSystem, float, float> upCone = (p, angle, radius) =>
{
    var sh = p.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = angle; sh.radius = radius;
    sh.rotation = new UnityEngine.Vector3(-90f, 0f, 0f);
};
System.Func<UnityEngine.GameObject, UnityEngine.GameObject> save = go =>
{
    var prefab = UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, vfxDir + go.name + ".prefab");
    UnityEngine.Object.DestroyImmediate(go);
    return prefab;
};
var V2 = (System.Func<float, float, UnityEngine.Vector2>)((a, b) => new UnityEngine.Vector2(a, b));
var zero = V2(0f, 0f);

// Dải hồn (Trails module, renderMode None): hạt vô hình kéo vệt ribbon, noise cho uốn lượn kiểu linh hồn.
System.Action<UnityEngine.ParticleSystem, UnityEngine.Material, float, UnityEngine.Color, UnityEngine.Color> ribbon = (p, trailMat, life, head, tail) =>
{
    var tr = p.trails; tr.enabled = true;
    tr.mode = UnityEngine.ParticleSystemTrailMode.PerParticle;
    tr.lifetime = new UnityEngine.ParticleSystem.MinMaxCurve(life);
    tr.minVertexDistance = 0.05f;
    tr.textureMode = UnityEngine.ParticleSystemTrailTextureMode.Stretch;
    tr.dieWithParticles = false;
    tr.inheritParticleColor = false;
    tr.widthOverTrail = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, 1f, 1f, 0f));
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(head, 0f), new UnityEngine.GradientColorKey(tail, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(head.a, 0f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    tr.colorOverTrail = new UnityEngine.ParticleSystem.MinMaxGradient(g);
    var r = p.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.renderMode = UnityEngine.ParticleSystemRenderMode.None;
    r.trailMaterial = trailMat;
};
System.Action<UnityEngine.ParticleSystem, float, float> wobble = (p, strength, freq) =>
{
    var n = p.noise; n.enabled = true; n.strength = new UnityEngine.ParticleSystem.MinMaxCurve(strength); n.frequency = freq; n.scrollSpeed = 0.6f; n.damping = true;
};
var mLineBlend = mat("M_Reaper_LineBlend", "magic_line", false);

var mGhostFire = mat("M_Reaper_GhostFire", "candle_soft", false);
var ghost = new UnityEngine.Color(0.62f, 0.22f, 1f, 1f);
var ghostLight = new UnityEngine.Color(0.85f, 0.55f, 1f, 1f);

// ---- Trail: dải hồn tím đậm to (blend thường) + ngọn lửa ma trơi bốc lên + lấp lánh, sau lưng.
var trail = new UnityEngine.GameObject("Reaper_Trail");
var t1 = ps("SoulRibbonDark", trail.transform, mSparkle, true, true, V2(0.9f, 1.2f), V2(0.2f, 0.5f), V2(0.7f, 0.9f), 8f, 0, white, -2);
circle(t1, 0.4f); wobble(t1, 0.9f, 1f); ribbon(t1, mLineBlend, 0.7f, new UnityEngine.Color(0.5f, 0.15f, 0.95f, 1f), new UnityEngine.Color(0.35f, 0.1f, 0.7f, 0f));
var t2 = ps("SoulRibbonLight", trail.transform, mSparkle, true, true, V2(0.9f, 1.2f), V2(0.2f, 0.5f), V2(0.25f, 0.32f), 8f, 0, white, -1);
circle(t2, 0.4f); wobble(t2, 0.9f, 1f); ribbon(t2, mStreak, 0.6f, new UnityEngine.Color(1f, 0.8f, 1f, 1f), new UnityEngine.Color(0.8f, 0.45f, 1f, 0f));
var t3 = ps("GhostFire", trail.transform, mGhostFire, true, true, V2(0.5f, 0.8f), V2(0.6f, 1.2f), V2(0.45f, 0.7f), 16f, 0, ghost, 0);
circle(t3, 0.45f); sheet(t3, 3, 3); grow(t3, 1f, 0.2f); { var m = t3.main; m.gravityModifier = -0.15f; }
var t4 = ps("Sparkles", trail.transform, mSparkle, true, true, V2(0.5f, 0.8f), V2(0.1f, 0.4f), V2(0.18f, 0.3f), 18f, 0, ghostLight, 1);
circle(t4, 0.45f); grow(t4, 1f, 0f);
var trailPrefab = save(trail);

// ---- Aura: 3 ngọn ma trơi tím (lửa giọt nước, blend thường) bay quanh pet, kéo đuôi tím đậm.
var aura = new UnityEngine.GameObject("Reaper_Aura");
var a1 = ps("WillOWisps", aura.transform, mGhostFire, false, true, V2(3f, 3f), zero, V2(0.75f, 0.9f), 1f, 3, ghost, 1);
circle(a1, 1.2f); sheet(a1, 3, 3);
{ var sh = a1.shape; sh.radiusThickness = 0f; var m = a1.main; m.maxParticles = 3;
  var c = a1.colorOverLifetime; var g = new UnityEngine.Gradient();
  g.SetKeys(new[] { new UnityEngine.GradientColorKey(ghost, 0f), new UnityEngine.GradientColorKey(ghost, 1f) },
      new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(1f, 0.12f), new UnityEngine.GradientAlphaKey(1f, 0.85f), new UnityEngine.GradientAlphaKey(0f, 1f) });
  c.color = new UnityEngine.ParticleSystem.MinMaxGradient(g);
  var v = a1.velocityOverLifetime; v.enabled = true; v.space = UnityEngine.ParticleSystemSimulationSpace.Local; v.orbitalZ = new UnityEngine.ParticleSystem.MinMaxCurve(1.3f);
  var sz = a1.sizeOverLifetime; sz.enabled = true; sz.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0.85f), new UnityEngine.Keyframe(0.5f, 1.1f), new UnityEngine.Keyframe(1f, 0.85f))); }
wobble(a1, 0.3f, 0.8f);
{ var tr = a1.trails; tr.enabled = true; tr.mode = UnityEngine.ParticleSystemTrailMode.PerParticle; tr.lifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.45f);
  tr.minVertexDistance = 0.04f; tr.dieWithParticles = true; tr.inheritParticleColor = false; tr.widthOverTrail = new UnityEngine.ParticleSystem.MinMaxCurve(0.5f, UnityEngine.AnimationCurve.Linear(0f, 1f, 1f, 0f));
  var tg = new UnityEngine.Gradient(); tg.SetKeys(new[] { new UnityEngine.GradientColorKey(ghost, 0f), new UnityEngine.GradientColorKey(new UnityEngine.Color(0.35f, 0.1f, 0.7f, 1f), 1f) },
      new[] { new UnityEngine.GradientAlphaKey(0.9f, 0f), new UnityEngine.GradientAlphaKey(0f, 1f) });
  tr.colorOverTrail = new UnityEngine.ParticleSystem.MinMaxGradient(tg);
  a1.GetComponent<UnityEngine.ParticleSystemRenderer>().trailMaterial = mLineBlend; }
var a2 = ps("WispSparks", aura.transform, mSparkle, true, true, V2(0.5f, 0.8f), V2(0.1f, 0.4f), V2(0.14f, 0.24f), 10f, 0, ghostLight, 2);
circle(a2, 1.2f); { var sh = a2.shape; sh.radiusThickness = 0f; } grow(a2, 1f, 0f);
var auraPrefab = save(aura);

// ---- Summon: vòng rune + loé tím + tia toả + khói cuộn lên.
var summon = new UnityEngine.GameObject("Reaper_Summon");
var s1 = ps("Rune", summon.transform, mRune, false, false, V2(0.6f, 0.6f), zero, V2(3.2f, 3.2f), 0f, 1, violet, -1);
grow(s1, 0.3f, 1f); { var rot = s1.rotationOverLifetime; rot.enabled = true; rot.z = 3f; }
var s2 = ps("Flash", summon.transform, mGlow, false, false, V2(0.35f, 0.35f), zero, V2(3f, 3f), 0f, 1, new UnityEngine.Color(0.7f, 0.4f, 1f, 0.8f), -1); grow(s2, 0.4f, 1.2f);
var s3 = ps("Rays", summon.transform, mStreak, false, false, V2(0.3f, 0.45f), V2(6f, 9f), V2(0.15f, 0.25f), 0f, 14, pink, 1);
circle(s3, 0.2f); { var r = s3.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.renderMode = UnityEngine.ParticleSystemRenderMode.Stretch; r.velocityScale = 0.08f; r.lengthScale = 1f; }
var s4 = ps("Smoke", summon.transform, mSmoke, false, false, V2(0.6f, 0.9f), V2(0.5f, 1.5f), V2(0.8f, 1.3f), 0f, 8, smoke, 1);
upCone(s4, 50f, 0.4f); sheet(s4, 2, 2); grow(s4, 0.6f, 1.4f);
var summonPrefab = save(summon);

// ---- Vanish: chớp tím ngắn + vòng sáng + ít khói (không che Reaper).
var vanish = new UnityEngine.GameObject("Reaper_Vanish");
var v1 = ps("Flash", vanish.transform, mGlow, false, false, V2(0.18f, 0.18f), zero, V2(2.6f, 2.6f), 0f, 1, new UnityEngine.Color(0.8f, 0.5f, 1f, 0.9f), 2); grow(v1, 0.4f, 1.2f);
var v2 = ps("Ring", vanish.transform, mShock, false, false, V2(0.25f, 0.25f), zero, V2(2.6f, 2.6f), 0f, 1, violet, 2); grow(v2, 0.2f, 1f);
var v3 = ps("Smoke", vanish.transform, mSmoke, false, false, V2(0.3f, 0.4f), V2(1.5f, 2.5f), V2(0.5f, 0.8f), 0f, 6, smoke, -1);
circle(v3, 0.4f); sheet(v3, 2, 2); grow(v3, 0.6f, 1f);
var v4 = ps("Motes", vanish.transform, mSparkle, false, false, V2(0.35f, 0.55f), V2(2f, 3.5f), V2(0.15f, 0.25f), 0f, 12, pink, 3);
circle(v4, 0.3f); grow(v4, 1f, 0f);
var vanishPrefab = save(vanish);

// ---- Beam: dài 1 đơn vị theo +X; 'Core' được code kéo dài; 'Motes' (Box) theo chiều dài.
var beam = new UnityEngine.GameObject("Reaper_Beam");
var b1 = ps("Core", beam.transform, mLine, false, false, V2(0.4f, 0.4f), zero, V2(1f, 1f), 0f, 1, violet, 2);
{ var m = b1.main; m.startSize3D = true; m.startSizeX = 1f; m.startSizeY = 1.4f; m.startSizeZ = 1f; }
var b0 = ps("Dark", b1.transform, mLine, false, false, V2(0.4f, 0.4f), zero, V2(1f, 1f), 0f, 1, new UnityEngine.Color(0.35f, 0.08f, 0.6f, 0.85f), 1);
{ var m = b0.main; m.startSize3D = true; m.startSizeX = 1f; m.startSizeY = 1.9f; m.startSizeZ = 1f; var r = b0.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.sharedMaterial = mat("M_Reaper_LineBlend", "magic_line", false); }
var b2 = ps("Glow", b1.transform, mLine, false, false, V2(0.4f, 0.4f), zero, V2(1f, 1f), 0f, 1, white, 3);
{ var m = b2.main; m.startSize3D = true; m.startSizeX = 1f; m.startSizeY = 0.45f; m.startSizeZ = 1f; }
foreach (var core in new[] { b1, b0, b2 }) core.GetComponent<UnityEngine.ParticleSystemRenderer>().alignment = UnityEngine.ParticleSystemRenderSpace.Local;
var b3 = ps("Motes", beam.transform, mSparkle, true, false, V2(0.4f, 0.6f), V2(0.3f, 1f), V2(0.18f, 0.3f), 0f, 20, pink, 3);
{ var sh = b3.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Box; sh.scale = new UnityEngine.Vector3(1f, 0.3f, 0f); sh.position = new UnityEngine.Vector3(0.5f, 0f, 0f); }
grow(b3, 1f, 0f);
var beamPrefab = save(beam);

// ---- Hit: cột sáng tím trùm quái + chớp lớn + vòng sóng + mảnh sáng.
var hit = new UnityEngine.GameObject("Reaper_Hit");
var h0 = ps("Pillar", hit.transform, mLine, false, false, V2(0.5f, 0.5f), zero, V2(1f, 1f), 0f, 1, violet, 2);
{ var m = h0.main; m.startSize3D = true; m.startSizeX = 4.5f; m.startSizeY = 1.6f; m.startSizeZ = 1f; m.startRotation = 1.5708f; var r = h0.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.alignment = UnityEngine.ParticleSystemRenderSpace.Local; }
h0.transform.localPosition = new UnityEngine.Vector3(0f, 0.8f, 0f);
var h1 = ps("Flash", hit.transform, mGlow, false, false, V2(0.25f, 0.25f), zero, V2(3.2f, 3.2f), 0f, 1, new UnityEngine.Color(0.85f, 0.55f, 1f, 0.95f), 2); grow(h1, 0.5f, 1.2f);
var h1b = ps("DarkFlash", hit.transform, mGlowDark, false, false, V2(0.35f, 0.35f), zero, V2(3.4f, 3.4f), 0f, 1, new UnityEngine.Color(0.4f, 0.1f, 0.75f, 0.7f), 1); grow(h1b, 0.6f, 1.1f);
var h2 = ps("Ring", hit.transform, mShock, false, false, V2(0.35f, 0.35f), zero, V2(3.2f, 3.2f), 0f, 1, violet, 2); grow(h2, 0.2f, 1f);
var h3 = ps("Shards", hit.transform, mStreak, false, false, V2(0.25f, 0.4f), V2(7f, 11f), V2(0.18f, 0.28f), 0f, 16, pink, 3);
circle(h3, 0.1f); { var r = h3.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.renderMode = UnityEngine.ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1f; }
var hitPrefab = save(hit);

// ---- Soul: mặt quỷ blend thường (thấy rõ trên map sáng) + quầng tím đậm + viền sáng nhỏ + đuôi.
var soul = new UnityEngine.GameObject("Reaper_Soul");
var o2 = ps("DarkGlow", soul.transform, mGlowDark, false, true, V2(1f, 1f), zero, V2(1.6f, 1.6f), 0f, 1, new UnityEngine.Color(0.4f, 0.1f, 0.75f, 0.75f), 1);
{ var c = o2.colorOverLifetime; c.enabled = false; }
var o5 = ps("Rim", soul.transform, mGlow, false, true, V2(1f, 1f), zero, V2(1.1f, 1.1f), 0f, 1, new UnityEngine.Color(0.85f, 0.6f, 1f, 0.5f), 2);
{ var c = o5.colorOverLifetime; c.enabled = false; }
var o1 = ps("Spirit", soul.transform, mSpiritBlend, false, true, V2(1f, 1f), zero, V2(1f, 1f), 0f, 1, new UnityEngine.Color(0.85f, 0.7f, 1f, 1f), 3);
{ var c = o1.colorOverLifetime; c.enabled = false; }
var o3 = ps("Tail", soul.transform, mSparkle, true, true, V2(0.35f, 0.55f), V2(0f, 0.3f), V2(0.15f, 0.28f), 45f, 0, pink, 2);
circle(o3, 0.15f); grow(o3, 1f, 0f);
var o4 = ps("Wisp", soul.transform, mSmoke, true, true, V2(0.35f, 0.5f), V2(0f, 0.2f), V2(0.45f, 0.65f), 22f, 0, deep, 0);
grow(o4, 1f, 0.2f);
var soulPrefab = save(soul);

// ---- Transfer: chớp tím trên hero + vòng thu vào + lấp lánh.
var transfer = new UnityEngine.GameObject("Reaper_Transfer");
var x1 = ps("Flash", transfer.transform, mGlow, false, false, V2(0.3f, 0.3f), zero, V2(3f, 3f), 0f, 1, new UnityEngine.Color(0.75f, 0.45f, 1f, 0.8f), 1); grow(x1, 0.6f, 1.1f);
var x2 = ps("RingIn", transfer.transform, mRing, false, false, V2(0.35f, 0.35f), zero, V2(3.2f, 3.2f), 0f, 1, violet, 1); grow(x2, 1f, 0.1f);
var x3 = ps("Sparkles", transfer.transform, mSparkle, false, false, V2(0.4f, 0.6f), V2(1.5f, 3f), V2(0.12f, 0.22f), 0f, 12, pink, 2);
circle(x3, 0.4f); grow(x3, 1f, 0f);
var transferPrefab = save(transfer);

var so = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/_Game/Data/Configs/Pet/Pet_MiniReaper.asset");
var s = new UnityEditor.SerializedObject(so);
s.FindProperty("followOffset").vector2Value = new UnityEngine.Vector2(-2.4f, 0.6f);
s.FindProperty("moveTrailVfx").objectReferenceValue = trailPrefab;
s.FindProperty("auraVfx").objectReferenceValue = auraPrefab;
s.FindProperty("auraOffset").vector2Value = new UnityEngine.Vector2(0f, 1.2f);
s.FindProperty("standDistance").floatValue = 2.5f;
s.FindProperty("standHeight").floatValue = 1.2f;
s.FindProperty("trailOffset").vector2Value = new UnityEngine.Vector2(0f, 0.9f);
s.FindProperty("summonVfx").objectReferenceValue = summonPrefab;
s.FindProperty("vanishVfx").objectReferenceValue = vanishPrefab;
s.FindProperty("beamVfx").objectReferenceValue = beamPrefab;
s.FindProperty("hitVfx").objectReferenceValue = hitPrefab;
s.FindProperty("soulVfx").objectReferenceValue = soulPrefab;
s.FindProperty("transferVfx").objectReferenceValue = transferPrefab;
s.FindProperty("skillFeedback.fallbackHitDelay").floatValue = 0.3f;
s.FindProperty("skillFeedback.vibrate").boolValue = true;
s.FindProperty("skillFeedback.cameraShake").enumValueIndex = 1;
s.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.EditorUtility.SetDirty(so);
UnityEditor.AssetDatabase.SaveAssets();
return "ok";
