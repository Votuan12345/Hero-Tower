// Dựng VFX Knight Slime: Prefabs/Pet/Vfx/Slime_{Ripple,Trail,Orb,Suck,Gulp} + gán vào Pet_KnightSlime.asset.
// Chạy: unity command eval_file <file>. CHÚ Ý: ghi đè 5 prefab Slime_* (không đụng prefab FrostFox).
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
var mRing = mat("M_Pet_RingThin", "ring", true);
var mBubble = mat("M_Pet_Bubble", "bubble_round2", false);
var mDrop = mat("M_Pet_Drop", "drop_trsp", false);
var mGlow = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + "M_Frost_Glow.mat");
var mSparkle = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + "M_Frost_Sparkle.mat");
var mStreak = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + "M_Frost_Streak.mat");
var mShock = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + "M_Frost_Ring.mat");

var aqua = new UnityEngine.Color(0.45f, 0.85f, 1f, 1f);
var gold = new UnityEngine.Color(1f, 0.82f, 0.35f, 1f);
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

// Tạo 1 particle system con. order: lệch so với renderer tham chiếu (âm = sau).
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
System.Func<UnityEngine.GameObject, UnityEngine.GameObject> save = go =>
{
    var prefab = UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, vfxDir + go.name + ".prefab");
    UnityEngine.Object.DestroyImmediate(go);
    return prefab;
};
var V2 = (System.Func<float, float, UnityEngine.Vector2>)((a, b) => new UnityEngine.Vector2(a, b));
var zero = V2(0f, 0f);

// ---- Ripple: gợn nước dưới đất mỗi lần chạm đất (ellipse dẹt), sau lưng slime.
var ripple = new UnityEngine.GameObject("Slime_Ripple");
var ground = new UnityEngine.GameObject("Ground");
ground.transform.SetParent(ripple.transform, false);
ground.transform.localScale = new UnityEngine.Vector3(1f, 0.3f, 1f);
var r1 = ps("RingOuter", ground.transform, mRing, false, false, V2(0.55f, 0.55f), zero, V2(3f, 3f), 0f, 1, aqua, -1); grow(r1, 0.2f, 1f);
var r2 = ps("RingInner", ground.transform, mRing, false, false, V2(0.5f, 0.5f), zero, V2(2f, 2f), 0f, 0, white, -1); grow(r2, 0.15f, 1f);
{ var em = r2.emission; em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0.08f, (short)1) }); }
var r3 = ps("Glow", ground.transform, mGlow, false, false, V2(0.3f, 0.3f), zero, V2(2.2f, 2.2f), 0f, 1, new UnityEngine.Color(0.4f, 0.8f, 1f, 0.5f), -1); grow(r3, 0.5f, 1f);
var r4 = ps("Droplets", ripple.transform, mDrop, false, false, V2(0.35f, 0.5f), V2(2.5f, 4f), V2(0.12f, 0.22f), 0f, 6, aqua, 1);
{ var sh = r4.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.4f; sh.rotation = new UnityEngine.Vector3(-90f, 0f, 0f); var m = r4.main; m.gravityModifier = 1.2f; }
var ripplePrefab = save(ripple);

// ---- Trail: vài bong bóng nhỏ trôi lên phía sau.
var trail = new UnityEngine.GameObject("Slime_Trail");
var t1 = ps("Bubbles", trail.transform, mBubble, true, true, V2(0.6f, 0.9f), V2(0.2f, 0.5f), V2(0.15f, 0.3f), 6f, 0, new UnityEngine.Color(0.7f, 0.92f, 1f, 0.8f), -1);
circle(t1, 0.3f); { var m = t1.main; m.gravityModifier = -0.05f; }
var trailPrefab = save(trail);

// ---- Orb: viên sáng vàng + vệt lấp lánh.
var orb = new UnityEngine.GameObject("Slime_Orb");
var o1 = ps("Core", orb.transform, mGlow, false, true, V2(1f, 1f), zero, V2(0.7f, 0.7f), 0f, 1, gold, 2);
{ var c = o1.colorOverLifetime; c.enabled = false; }
var o2 = ps("CoreSpark", orb.transform, mSparkle, false, true, V2(1f, 1f), zero, V2(0.5f, 0.5f), 0f, 1, white, 3);
{ var c = o2.colorOverLifetime; c.enabled = false; var rot = o2.rotationOverLifetime; rot.enabled = true; rot.z = 8f; }
var o3 = ps("TrailSparkles", orb.transform, mSparkle, true, true, V2(0.25f, 0.4f), V2(0f, 0.3f), V2(0.12f, 0.22f), 50f, 0, gold, 2);
circle(o3, 0.1f); grow(o3, 1f, 0f);
var orbPrefab = save(orb);

// ---- Suck: gió hút vào miệng (vệt chạy ngược vào tâm) + hạt lấp lánh bị hút.
var suck = new UnityEngine.GameObject("Slime_Suck");
var s1 = ps("WindIn", suck.transform, mStreak, false, true, V2(0.35f, 0.35f), V2(-6.5f, -6.5f), V2(0.2f, 0.28f), 45f, 0, new UnityEngine.Color(0.8f, 0.97f, 1f, 1f), 2);
circle(s1, 2.3f); { var v = s1.velocityOverLifetime; v.enabled = true; v.orbitalZ = new UnityEngine.ParticleSystem.MinMaxCurve(3f); } { var sh = s1.shape; sh.radiusThickness = 0f; var r = s1.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.renderMode = UnityEngine.ParticleSystemRenderMode.Stretch; r.velocityScale = 0.12f; r.lengthScale = 1f; }
var s2 = ps("Motes", suck.transform, mSparkle, false, true, V2(0.45f, 0.45f), V2(-5f, -5f), V2(0.15f, 0.25f), 30f, 0, aqua, 2);
circle(s2, 2.3f); { var v = s2.velocityOverLifetime; v.enabled = true; v.orbitalZ = new UnityEngine.ParticleSystem.MinMaxCurve(3f); } { var sh = s2.shape; sh.radiusThickness = 0f; }
var s3 = ps("MouthGlow", suck.transform, mGlow, false, true, V2(0.5f, 0.5f), zero, V2(1f, 1.2f), 6f, 0, new UnityEngine.Color(0.5f, 0.85f, 1f, 0.5f), 1);
var suckPrefab = save(suck);

// ---- Gulp: nuốt xong — chớp sáng, vòng pop, giọt bắn, lấp lánh vàng.
var gulp = new UnityEngine.GameObject("Slime_Gulp");
var g1 = ps("Flash", gulp.transform, mGlow, false, false, V2(0.25f, 0.25f), zero, V2(2f, 2f), 0f, 1, new UnityEngine.Color(0.6f, 0.9f, 1f, 0.8f), 2); grow(g1, 0.4f, 1.2f);
var g2 = ps("Pop", gulp.transform, mShock, false, false, V2(0.3f, 0.3f), zero, V2(2.6f, 2.6f), 0f, 1, aqua, 2); grow(g2, 0.2f, 1f);
var g3 = ps("Droplets", gulp.transform, mDrop, false, false, V2(0.4f, 0.55f), V2(3f, 5f), V2(0.12f, 0.2f), 0f, 8, aqua, 2);
circle(g3, 0.2f); { var m = g3.main; m.gravityModifier = 1.2f; }
var g4 = ps("Sparkles", gulp.transform, mSparkle, false, false, V2(0.35f, 0.5f), V2(2f, 3.5f), V2(0.12f, 0.2f), 0f, 12, gold, 3);
circle(g4, 0.2f); grow(g4, 1f, 0f);
var gulpPrefab = save(gulp);

var so = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/_Game/Data/Configs/Pet/Pet_KnightSlime.asset");
var s = new UnityEditor.SerializedObject(so);
s.FindProperty("stepVfx").objectReferenceValue = ripplePrefab;
s.FindProperty("stepOffset").vector2Value = UnityEngine.Vector2.zero;
var times = s.FindProperty("moveStepTimes"); times.arraySize = 1; times.GetArrayElementAtIndex(0).floatValue = 0.8f;
s.FindProperty("moveTrailVfx").objectReferenceValue = trailPrefab;
s.FindProperty("trailOffset").vector2Value = new UnityEngine.Vector2(0f, 0.5f);
s.FindProperty("swallowOrbVfx").objectReferenceValue = orbPrefab;
s.FindProperty("suckVfx").objectReferenceValue = suckPrefab;
s.FindProperty("gulpVfx").objectReferenceValue = gulpPrefab;
s.FindProperty("orbArcHeight").floatValue = 4f;
s.FindProperty("skillFeedback.hitEvent").stringValue = "hit";
s.FindProperty("skillFeedback.fallbackHitDelay").floatValue = 1.1f;
s.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.EditorUtility.SetDirty(so);
UnityEditor.AssetDatabase.SaveAssets();
return "ok";
