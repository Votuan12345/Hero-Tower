var texDir = "Assets/Epic Toon FX/Textures/";
var matDir = "Assets/_Game/Materials/Particle/Pet";
var vfxDir = "Assets/_Game/Prefabs/Pet/Vfx";
if (!UnityEditor.AssetDatabase.IsValidFolder(matDir))
    UnityEditor.AssetDatabase.CreateFolder("Assets/_Game/Materials/Particle", "Pet");
var shader = UnityEngine.Shader.Find("HeroTower/VFX/Particle Blend");
if (shader == null) return "no shader";

System.Func<string, string, bool, UnityEngine.Material> mat = (name, tex, additive) =>
{
    var path = matDir + "/" + name + ".mat";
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
var mSnow = mat("M_Frost_Snowflake", "snowflake", true);
var mSparkle = mat("M_Frost_Sparkle", "sparkle", true);
var mGlow = mat("M_Frost_Glow", "circle_soft", true);
var mMist = mat("M_Frost_Mist", "circle_soft", true);
var mRing = mat("M_Frost_Ring", "ring_shockwave", true);
var mStreak = mat("M_Frost_Streak", "glow1", true);

const float K = 3.5f;
var ice = new UnityEngine.Color(0.6f, 0.9f, 1f, 1f);
var white = UnityEngine.Color.white;

System.Func<UnityEngine.Color, float, UnityEngine.ParticleSystem.MinMaxGradient> fade = (c, peak) =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(white, 0f), new UnityEngine.GradientColorKey(c, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(peak, 0.15f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    return new UnityEngine.ParticleSystem.MinMaxGradient(g);
};
System.Func<float, float, UnityEngine.ParticleSystem.MinMaxCurve> grow = (a, b) =>
    new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, a, 1f, b));

// name, parent, material, world, loop, duration, lifetime(min,max), speed(min,max), size(min,max), rate, burst, color, peakAlpha
System.Func<string, UnityEngine.Transform, UnityEngine.Material, bool, bool, float, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Vector2, float, int, UnityEngine.Color, UnityEngine.ParticleSystem> ps =
    (name, parent, m, world, loop, duration, life, speed, size, rate, burst, color) =>
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(parent, false);
    var p = go.AddComponent<UnityEngine.ParticleSystem>();
    p.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var main = p.main;
    main.duration = duration;
    main.loop = loop;
    main.playOnAwake = true;
    main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(life.x, life.y);
    main.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(speed.x * K, speed.y * K);
    main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(size.x * K, size.y * K);
    main.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.283f);
    main.startColor = color;
    main.simulationSpace = world ? UnityEngine.ParticleSystemSimulationSpace.World : UnityEngine.ParticleSystemSimulationSpace.Local;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    main.maxParticles = 200;
    var em = p.emission;
    em.rateOverTime = rate;
    if (burst > 0) em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)burst) });
    var col = p.colorOverLifetime;
    col.enabled = true;
    col.color = fade(color, 1f);
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = m;
    r.sortingLayerName = "Entity";
    r.sortingOrder = name == "Snowflakes" || name == "Sparkles" && parent.name == "FrostFox_Trail" || name == "Mist" ? -1 : 2;
    return p;
};
System.Action<UnityEngine.ParticleSystem, float> shapeCircle = (p, radius) =>
{
    var sh = p.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = radius * K;
};
System.Action<UnityEngine.ParticleSystem, float> spin = (p, deg) =>
{
    var rot = p.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-deg * 0.0174533f, deg * 0.0174533f);
};
System.Action<UnityEngine.ParticleSystem, float, float> sizeLife = (p, a, b) =>
{
    var s = p.sizeOverLifetime; s.enabled = true; s.size = grow(a, b);
};
System.Action<UnityEngine.ParticleSystem, float, float> cone = (p, angle, radius) =>
{
    var sh = p.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = angle; sh.radius = radius * K;
    sh.rotation = new UnityEngine.Vector3(0f, 90f, 0f);
};
System.Func<string, UnityEngine.GameObject> root = n => new UnityEngine.GameObject(n);
System.Func<UnityEngine.GameObject, UnityEngine.GameObject> save = go =>
{
    var prefab = UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, vfxDir + "/" + go.name + ".prefab");
    UnityEngine.Object.DestroyImmediate(go);
    return prefab;
};
var V2 = (System.Func<float, float, UnityEngine.Vector2>)((a, b) => new UnityEngine.Vector2(a, b));
var noSpeed = V2(0f, 0f);

// ---- Trail
var trail = root("FrostFox_Trail");
var t1 = ps("Snowflakes", trail.transform, mSnow, true, true, 1f, V2(0.5f, 0.8f), V2(0.1f, 0.4f), V2(0.1f, 0.2f), 30f, 0, ice);
shapeCircle(t1, 0.15f); spin(t1, 180f); sizeLife(t1, 1f, 0.3f);
{ var m = t1.main; m.gravityModifier = 0.05f; }
var t2 = ps("Sparkles", trail.transform, mSparkle, true, true, 1f, V2(0.3f, 0.5f), V2(0.05f, 0.2f), V2(0.07f, 0.14f), 22f, 0, white);
shapeCircle(t2, 0.2f); sizeLife(t2, 1f, 0f);
var t3 = ps("Mist", trail.transform, mMist, true, true, 1f, V2(0.5f, 0.7f), V2(0f, 0.1f), V2(0.2f, 0.3f), 10f, 0, new UnityEngine.Color(0.4f, 0.75f, 1f, 0.25f));
shapeCircle(t3, 0.1f); sizeLife(t3, 0.6f, 1.3f);
var trailPrefab = save(trail);

// ---- Breath (1 tiếng gầm dài ~0.8s), trục +X là hướng phun
var breath = root("FrostFox_Breath");
var b1 = ps("SnowStream", breath.transform, mSnow, true, false, 0.8f, V2(0.3f, 0.36f), V2(2.2f, 2.8f), V2(0.1f, 0.2f), 40f, 0, ice);
cone(b1, 14f, 0.05f); spin(b1, 360f); sizeLife(b1, 0.6f, 1.2f);
var b2 = ps("WindStreaks", breath.transform, mStreak, true, false, 0.8f, V2(0.2f, 0.25f), V2(3f, 3.4f), V2(0.05f, 0.08f), 20f, 0, white);
cone(b2, 10f, 0.08f);
{ var r = b2.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.renderMode = UnityEngine.ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1f; var m = b2.main; m.startRotation = 0f; }
var b3 = ps("MistPuff", breath.transform, mMist, true, false, 0.8f, V2(0.35f, 0.45f), V2(1.5f, 2f), V2(0.12f, 0.18f), 18f, 0, new UnityEngine.Color(0.45f, 0.8f, 1f, 0.3f));
cone(b3, 18f, 0.05f); sizeLife(b3, 0.7f, 1.6f);
var b4 = ps("MouthGlow", breath.transform, mGlow, false, false, 0.8f, V2(0.8f, 0.8f), noSpeed, V2(0.15f, 0.15f), 0f, 1, ice);
var breathPrefab = save(breath);

// ---- SnowFly: quả cầu băng bay vào hero
var fly = root("FrostFox_SnowFly");
var f1 = ps("Core", fly.transform, mGlow, false, true, 1f, V2(1f, 1f), noSpeed, V2(0.2f, 0.2f), 0f, 1, new UnityEngine.Color(0.5f, 0.85f, 1f, 0.7f));
{ var c = f1.colorOverLifetime; c.enabled = false; }
var f2 = ps("CoreFlake", fly.transform, mSnow, false, true, 1f, V2(1f, 1f), noSpeed, V2(0.22f, 0.22f), 0f, 1, white);
{ var c = f2.colorOverLifetime; c.enabled = false; } spin(f2, 540f);
var f3 = ps("TrailSparkles", fly.transform, mSparkle, true, true, 1f, V2(0.2f, 0.35f), V2(0f, 0.3f), V2(0.05f, 0.1f), 70f, 0, ice);
shapeCircle(f3, 0.08f); sizeLife(f3, 1f, 0f);
var flyPrefab = save(fly);

// ---- ShieldForm: bông tuyết lớn quanh hero (code scale 0.3→1 rồi co về 0)
var shield = root("FrostFox_ShieldForm");
var s1 = ps("Glow", shield.transform, mGlow, false, false, 5f, V2(5f, 5f), noSpeed, V2(1.5f, 1.5f), 0f, 1, new UnityEngine.Color(0.3f, 0.65f, 1f, 0.4f));
{ var c = s1.colorOverLifetime; c.enabled = false; s1.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = -1; }
var s2 = ps("Snowflake", shield.transform, mSnow, false, false, 5f, V2(5f, 5f), noSpeed, V2(1.6f, 1.6f), 0f, 1, new UnityEngine.Color(0.45f, 0.85f, 1f, 0.85f));
{ s2.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = -1; var c = s2.colorOverLifetime; c.enabled = false; var m = s2.main; m.startRotation = 0f; var rot = s2.rotationOverLifetime; rot.enabled = true; rot.z = 0.9f; }
var s3 = ps("SwirlIn", shield.transform, mSparkle, false, true, 1f, V2(0.4f, 0.5f), noSpeed, V2(0.07f, 0.13f), 25f, 0, ice);
shapeCircle(s3, 0.9f);
{ var sh = s3.shape; sh.radiusThickness = 0f; var v = s3.velocityOverLifetime; v.enabled = true; v.orbitalZ = 3f; v.radial = -0.6f * K; }
var shieldPrefab = save(shield);

// ---- ShieldComplete: vỡ ở tâm
var done = root("FrostFox_ShieldComplete");
var d1 = ps("Flash", done.transform, mGlow, false, false, 0.5f, V2(0.25f, 0.25f), noSpeed, V2(0.7f, 0.7f), 0f, 1, new UnityEngine.Color(0.6f, 0.9f, 1f, 0.7f));
sizeLife(d1, 0.3f, 1.2f);
var d2 = ps("Ring", done.transform, mRing, false, false, 0.5f, V2(0.35f, 0.35f), noSpeed, V2(2.6f, 2.6f), 0f, 1, ice);
sizeLife(d2, 0.15f, 1f);
var d3 = ps("Shards", done.transform, mSnow, false, false, 0.5f, V2(0.35f, 0.55f), V2(2f, 4f), V2(0.1f, 0.2f), 0f, 14, ice);
shapeCircle(d3, 0.1f); spin(d3, 540f); sizeLife(d3, 1f, 0.2f);
var d4 = ps("Sparkles", done.transform, mSparkle, false, false, 0.5f, V2(0.3f, 0.5f), V2(1.5f, 3.5f), V2(0.06f, 0.12f), 0f, 24, white);
shapeCircle(d4, 0.1f); sizeLife(d4, 1f, 0f);
var donePrefab = save(done);

var so = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/_Game/Data/Configs/Pet/Pet_FrostFox.asset");
var s = new UnityEditor.SerializedObject(so);
s.FindProperty("moveTrailVfx").objectReferenceValue = trailPrefab;
s.FindProperty("trailOffset").vector2Value = new UnityEngine.Vector2(0f, 0.3f);
s.FindProperty("mouthBone").stringValue = "fox_head_4";
s.FindProperty("mouthOffset").vector2Value = new UnityEngine.Vector2(0.08f, 0.02f);
s.FindProperty("breathVfx").objectReferenceValue = breathPrefab;
s.FindProperty("snowFlyVfx").objectReferenceValue = flyPrefab;
s.FindProperty("shieldFormVfx").objectReferenceValue = shieldPrefab;
s.FindProperty("shieldCompleteVfx").objectReferenceValue = donePrefab;
s.FindProperty("skillFeedback.vibrate").boolValue = false;
s.FindProperty("skillFeedback.cameraShake").enumValueIndex = 0;
s.FindProperty("burstFeedback.hitEvent").stringValue = "";
s.FindProperty("burstFeedback.vibrate").boolValue = true;
s.FindProperty("burstFeedback.cameraShake").enumValueIndex = 1;
s.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.EditorUtility.SetDirty(so);
UnityEditor.AssetDatabase.SaveAssets();
return "ok";
