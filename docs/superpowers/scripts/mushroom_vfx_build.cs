// Dựng VFX Mushroom Buddy: Prefabs/Pet/Vfx/Mushroom_{Trail,Step,WinLand,GuardLand,GuardAura,GuardImpact} + gán Pet_MushroomBuddy.asset.
// Chạy: unity command eval_file <file>. CHÚ Ý: chỉ ghi đè prefab Mushroom_* và material M_Mushroom_*.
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
var mLeaf = mat("M_Mushroom_Leaf", "leaf_3x3", false);
var mDust = mat("M_Mushroom_Dust", "cloud_2x2_soft", false);
var mSpore = mat("M_Mushroom_Spore", "circle_soft", true);
var mRing = load("M_Pet_RingThin");
var mStar = load("M_Pet_Star");
var mGlow = load("M_Frost_Glow");
var mSparkle = load("M_Frost_Sparkle");
var mStreak = load("M_Frost_Streak");
var mShock = load("M_Frost_Ring");

var green = new UnityEngine.Color(0.6f, 1f, 0.45f, 1f);
var cream = new UnityEngine.Color(1f, 0.95f, 0.7f, 1f);
var gold = new UnityEngine.Color(1f, 0.82f, 0.35f, 1f);
var dust = new UnityEngine.Color(0.85f, 0.8f, 0.65f, 0.6f);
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

// ---- Trail: bào tử vàng nhạt trôi lên phía sau.
var trail = new UnityEngine.GameObject("Mushroom_Trail");
var t1 = ps("Spores", trail.transform, mSpore, true, true, V2(0.7f, 1.1f), V2(0.2f, 0.5f), V2(0.1f, 0.2f), 7f, 0, cream, -1);
circle(t1, 0.35f); grow(t1, 1f, 0.3f); { var m = t1.main; m.gravityModifier = -0.08f; }
var trailPrefab = save(trail);

// ---- Step: bụi nhỏ dưới chân + bào tử bật lên.
var step = new UnityEngine.GameObject("Mushroom_Step");
var st1 = ps("Dust", step.transform, mDust, false, false, V2(0.35f, 0.5f), V2(0.6f, 1.2f), V2(0.5f, 0.8f), 0f, 3, dust, -1);
sheet(st1, 2, 2); grow(st1, 0.6f, 1.2f);
{ var sh = st1.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 80f; sh.radius = 0.1f; sh.rotation = new UnityEngine.Vector3(-90f, 0f, 0f); }
var st2 = ps("Spores", step.transform, mSpore, false, false, V2(0.4f, 0.6f), V2(1f, 2f), V2(0.08f, 0.15f), 0f, 4, green, 1);
upCone(st2, 30f, 0.2f); { var m = st2.main; m.gravityModifier = 0.4f; }
var stepPrefab = save(step);

// ---- GuardLand: vòng bụi ellipse dưới chân + bào tử bung + lá.
var land = new UnityEngine.GameObject("Mushroom_GuardLand");
var landGround = new UnityEngine.GameObject("Ground");
landGround.transform.SetParent(land.transform, false);
landGround.transform.localScale = new UnityEngine.Vector3(1f, 0.3f, 1f);
var l1 = ps("Ring", landGround.transform, mRing, false, false, V2(0.4f, 0.4f), zero, V2(3f, 3f), 0f, 1, green, -1); grow(l1, 0.2f, 1f);
var l2 = ps("Dust", land.transform, mDust, false, false, V2(0.45f, 0.6f), V2(1.5f, 2.5f), V2(0.7f, 1f), 0f, 6, dust, -1);
sheet(l2, 2, 2); grow(l2, 0.6f, 1.3f);
{ var sh = l2.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 85f; sh.radius = 0.2f; sh.rotation = new UnityEngine.Vector3(-90f, 0f, 0f); }
var l3 = ps("Spores", land.transform, mSpore, false, false, V2(0.5f, 0.8f), V2(2f, 3.5f), V2(0.1f, 0.2f), 0f, 10, cream, 1);
upCone(l3, 40f, 0.3f); { var m = l3.main; m.gravityModifier = 0.5f; }
var l4 = ps("Leaves", land.transform, mLeaf, false, false, V2(0.6f, 0.9f), V2(2f, 3f), V2(0.25f, 0.4f), 0f, 3, white, 1);
upCone(l4, 45f, 0.2f); sheet(l4, 3, 3); spin(l4, 6f); { var m = l4.main; m.gravityModifier = 0.6f; }
var landPrefab = save(land);

// ---- GuardAura: quầng xanh-vàng sau mũ + lấp lánh quanh vành, loop.
var aura = new UnityEngine.GameObject("Mushroom_GuardAura");
var a1 = ps("Glow", aura.transform, mGlow, false, true, V2(0.6f, 0.6f), zero, V2(2.6f, 2.9f), 5f, 1, new UnityEngine.Color(0.65f, 1f, 0.5f, 0.55f), -1);
{ var m = a1.main; m.maxParticles = 4; }
var a2 = ps("RimSparkles", aura.transform, mSparkle, false, true, V2(0.4f, 0.6f), V2(0f, 0.3f), V2(0.15f, 0.28f), 14f, 0, gold, 1);
circle(a2, 1.1f); { var sh = a2.shape; sh.radiusThickness = 0f; } grow(a2, 1f, 0f);
var a3 = ps("Spores", aura.transform, mSpore, true, true, V2(0.8f, 1.2f), V2(0.2f, 0.6f), V2(0.08f, 0.16f), 8f, 0, cream, 1);
circle(a3, 0.9f); { var m = a3.main; m.gravityModifier = -0.1f; }
var auraPrefab = save(aura);

// ---- GuardImpact: chớp trắng + tia lửa văng theo +X (ngược hướng đạn) + vòng sóng.
var impact = new UnityEngine.GameObject("Mushroom_GuardImpact");
var i1 = ps("Flash", impact.transform, mGlow, false, false, V2(0.15f, 0.15f), zero, V2(2f, 2f), 0f, 1, new UnityEngine.Color(1f, 1f, 0.85f, 0.9f), 2); grow(i1, 0.5f, 1.2f);
var i2 = ps("Ring", impact.transform, mShock, false, false, V2(0.25f, 0.25f), zero, V2(1.8f, 1.8f), 0f, 1, gold, 2); grow(i2, 0.2f, 1f);
var i3 = ps("Sparks", impact.transform, mStreak, false, false, V2(0.2f, 0.32f), V2(7f, 11f), V2(0.12f, 0.2f), 0f, 10, gold, 3);
{ var sh = i3.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 55f; sh.radius = 0.05f; sh.rotation = new UnityEngine.Vector3(0f, 90f, 0f);
  var r = i3.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.renderMode = UnityEngine.ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1f;
  var m = i3.main; m.gravityModifier = 0.8f; }
var i4 = ps("Stars", impact.transform, mStar, false, false, V2(0.35f, 0.5f), V2(2f, 4f), V2(0.18f, 0.3f), 0f, 4, cream, 3);
{ var sh = i4.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = 60f; sh.radius = 0.05f; sh.rotation = new UnityEngine.Vector3(0f, 90f, 0f); }
spin(i4, 5f); grow(i4, 1f, 0f);
var impactPrefab = save(impact);

// ---- WinLand: vòng bào tử + lá + sao vàng mỗi lần đáp.
var win = new UnityEngine.GameObject("Mushroom_WinLand");
var winGround = new UnityEngine.GameObject("Ground");
winGround.transform.SetParent(win.transform, false);
winGround.transform.localScale = new UnityEngine.Vector3(1f, 0.3f, 1f);
var w1 = ps("Ring", winGround.transform, mRing, false, false, V2(0.45f, 0.45f), zero, V2(2.6f, 2.6f), 0f, 1, green, -1); grow(w1, 0.2f, 1f);
var w2 = ps("Spores", win.transform, mSpore, false, false, V2(0.5f, 0.8f), V2(2f, 3f), V2(0.1f, 0.18f), 0f, 8, cream, 1);
upCone(w2, 35f, 0.3f); { var m = w2.main; m.gravityModifier = 0.5f; }
var w3 = ps("Leaves", win.transform, mLeaf, false, false, V2(0.6f, 0.9f), V2(2f, 3f), V2(0.22f, 0.35f), 0f, 2, white, 1);
upCone(w3, 40f, 0.2f); sheet(w3, 3, 3); spin(w3, 6f); { var m = w3.main; m.gravityModifier = 0.6f; }
var w4 = ps("Stars", win.transform, mStar, false, false, V2(0.5f, 0.7f), V2(3f, 4.5f), V2(0.18f, 0.28f), 0f, 3, gold, 2);
upCone(w4, 25f, 0.2f); spin(w4, 4f); { var m = w4.main; m.gravityModifier = 0.7f; }
var winPrefab = save(win);

var so = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/_Game/Data/Configs/Pet/Pet_MushroomBuddy.asset");
var s = new UnityEditor.SerializedObject(so);
s.FindProperty("anims.idle").stringValue = "idle";
s.FindProperty("followOffset").vector2Value = new UnityEngine.Vector2(-2.6f, 0f);
s.FindProperty("moveTrailVfx").objectReferenceValue = trailPrefab;
s.FindProperty("trailOffset").vector2Value = new UnityEngine.Vector2(0f, 0.6f);
s.FindProperty("stepVfx").objectReferenceValue = stepPrefab;
s.FindProperty("stepOffset").vector2Value = UnityEngine.Vector2.zero;
var times = s.FindProperty("moveStepTimes"); times.arraySize = 2;
times.GetArrayElementAtIndex(0).floatValue = 0.333f; times.GetArrayElementAtIndex(1).floatValue = 0.667f;
s.FindProperty("winStepVfx").objectReferenceValue = winPrefab;
var winTimes = s.FindProperty("winStepTimes"); winTimes.arraySize = 2;
winTimes.GetArrayElementAtIndex(0).floatValue = 0.2f; winTimes.GetArrayElementAtIndex(1).floatValue = 0.6f;
s.FindProperty("landVfx").objectReferenceValue = landPrefab;
s.FindProperty("guardAuraVfx").objectReferenceValue = auraPrefab;
s.FindProperty("impactVfx").objectReferenceValue = impactPrefab;
s.FindProperty("protectFeedback.hitEvent").stringValue = "";
s.FindProperty("protectFeedback.vibrate").boolValue = true;
s.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.EditorUtility.SetDirty(so);
UnityEditor.AssetDatabase.SaveAssets();
return "ok";
