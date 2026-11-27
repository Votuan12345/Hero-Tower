// Dựng VFX Red Phoenix: Prefabs/Pet/Vfx/Phoenix_* + gán Pet_RedPhoenix.asset.
// Chạy: unity command eval_file <file> --detach. CHÚ Ý: ghi đè prefab Phoenix_* và material M_Phoenix_*.
// Texture: Texture/VFX/Pet/Phoenix/<tên> nếu đã có, chưa có thì dùng texture tạm → có texture thì chạy lại
// (nếu user đã chỉnh tay prefab Phoenix_* thì chỉ đổi material, đừng chạy lại cả script).
var phoenixTex = "Assets/_Game/Texture/VFX/Pet/Phoenix/";
var etf = "Assets/Epic Toon FX/Textures/";
var matDir = "Assets/_Game/Materials/Particle/Pet/";
var vfxDir = "Assets/_Game/Prefabs/Pet/Vfx/";
var shader = UnityEngine.Shader.Find("HeroTower/VFX/Particle Blend");
var log = new System.Text.StringBuilder();

// (đường dẫn texture, có sheet 2x2 không)
System.Func<string, string, bool, System.Tuple<string, bool>> pick = (texName, fallback, fallbackSheet) =>
{
    var real = phoenixTex + texName + ".png";
    if (System.IO.File.Exists(real))
    {
        var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(real);
        imp.alphaIsTransparency = true; imp.wrapMode = UnityEngine.TextureWrapMode.Clamp; imp.mipmapEnabled = false; imp.maxTextureSize = 512;
        imp.SaveAndReimport();
        return System.Tuple.Create(real, texName.EndsWith("_2x2"));
    }
    log.AppendLine("placeholder for " + texName + " -> " + fallback);
    return System.Tuple.Create(fallback, fallbackSheet);
};

System.Func<string, string, bool, UnityEngine.Material> mat = (name, texPath, additive) =>
{
    var path = matDir + name + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    m.shader = shader;
    m.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texPath));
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

var tFeather = pick("phoenix_feather_2x2", etf + "feather_outlined.png", false);
var tWings = pick("phoenix_wings", etf + "lightray3.png", false);
var tPillar = pick("phoenix_pillar", etf + "lightray1.png", false);
var tSun = pick("phoenix_sunburst", etf + "lightray2.png", false);
var tCrest = pick("phoenix_crest", etf + "heart_outlined.png", false);

var mFeather = mat("M_Phoenix_Feather", tFeather.Item1, false);
var mWings = mat("M_Phoenix_Wings", tWings.Item1, false);
var mPillar = mat("M_Phoenix_Pillar", tPillar.Item1, false);
var mSun = mat("M_Phoenix_Sunburst", tSun.Item1, false);
var mCrest = mat("M_Phoenix_Crest", tCrest.Item1, false);
var mFlame = load("M_Dragon_Flame");
var mEmber = load("M_Dragon_Ember");
var mSmoke = load("M_Dragon_Smoke");
var mGlow = load("M_Frost_Glow");
var mRing = load("M_Frost_Ring");
var mSparkle = load("M_Frost_Sparkle");
var flameSheet = System.IO.File.Exists("Assets/_Game/Texture/VFX/Pet/Dragon/dragon_flame_2x2.png");
UnityEditor.AssetDatabase.SaveAssets();

var fire = new UnityEngine.Color(1f, 0.55f, 0.15f, 1f);
var gold = new UnityEngine.Color(1f, 0.82f, 0.3f, 1f);
var red = new UnityEngine.Color(0.95f, 0.22f, 0.12f, 1f);
var deep = new UnityEngine.Color(0.6f, 0.1f, 0.05f, 1f);
// Khói sáng ấm (user: khói đen xì không đẹp).
var smokeCol = new UnityEngine.Color(1f, 0.86f, 0.68f, 0.45f);
var white = UnityEngine.Color.white;

System.Func<UnityEngine.Color, UnityEngine.Color, UnityEngine.ParticleSystem.MinMaxGradient> fade2 = (a, b) =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(a, 0f), new UnityEngine.GradientColorKey(b, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(1f, 0.1f), new UnityEngine.GradientAlphaKey(1f, 0.6f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    return new UnityEngine.ParticleSystem.MinMaxGradient(g);
};
System.Func<float, float, UnityEngine.ParticleSystem.MinMaxCurve> curve = (a, b) =>
    new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.EaseInOut(0f, a, 1f, b));
var V2 = (System.Func<float, float, UnityEngine.Vector2>)((a, b) => new UnityEngine.Vector2(a, b));
var zero = V2(0f, 0f);

System.Func<string, UnityEngine.Transform, UnityEngine.Material, bool, bool, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Vector2, float, int, UnityEngine.Color, UnityEngine.Color, int, UnityEngine.ParticleSystem> ps =
    (name, parent, m, world, loop, life, speed, size, rate, burst, color, endColor, order) =>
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
    main.startColor = white;
    main.simulationSpace = world ? UnityEngine.ParticleSystemSimulationSpace.World : UnityEngine.ParticleSystemSimulationSpace.Local;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    main.maxParticles = 100;
    var em = p.emission;
    em.rateOverTime = rate;
    if (burst > 0) em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)burst) });
    var col = p.colorOverLifetime; col.enabled = true; col.color = fade2(color, endColor);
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
System.Action<UnityEngine.ParticleSystem, bool> sheet = (p, on) =>
{
    if (!on) return;
    var t = p.textureSheetAnimation; t.enabled = true; t.numTilesX = 2; t.numTilesY = 2;
    t.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
    t.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 4f);
    t.cycleCount = 1;
};
System.Action<UnityEngine.ParticleSystem, float> spin = (p, z) => { var rot = p.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-z, z); var m = p.main; m.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(-0.4f, 0.4f); };
System.Action<UnityEngine.ParticleSystem, float, float, UnityEngine.Vector3> cone = (p, angle, radius, rot) =>
{
    var sh = p.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone; sh.angle = angle; sh.radius = radius; sh.rotation = rot;
};
var up = new UnityEngine.Vector3(-90f, 0f, 0f);
var forwardX = new UnityEngine.Vector3(0f, 90f, 0f);
System.Func<UnityEngine.GameObject, UnityEngine.GameObject> save = go =>
{
    var prefab = UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, vfxDir + go.name + ".prefab");
    UnityEngine.Object.DestroyImmediate(go);
    return prefab;
};

var sun = new UnityEngine.Color(1f, 0.9f, 0.45f, 1f);
var orange = new UnityEngine.Color(1f, 0.48f, 0.1f, 1f);
var crimson = new UnityEngine.Color(0.91f, 0.21f, 0.11f, 1f);
System.Action<UnityEngine.ParticleSystem, float> velY = (p, y) => { var v = p.velocityOverLifetime; v.enabled = true; v.space = UnityEngine.ParticleSystemSimulationSpace.Local; v.x = 0f; v.y = y; v.z = 0f; };
System.Func<float, float, float, float, UnityEngine.ParticleSystem.MinMaxCurve> pop = (a, peak, peakT, end) =>
    new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, a), new UnityEngine.Keyframe(peakT, peak), new UnityEngine.Keyframe(peakT * 1.8f, 1f), new UnityEngine.Keyframe(1f, end)));

// ---- Aura: lông lửa lơ lửng + đốm sáng vàng quanh thân.
var aura = new UnityEngine.GameObject("Phoenix_Aura");
var a1 = ps("Feathers", aura.transform, mFeather, true, true, V2(1.4f, 1.8f), V2(0.15f, 0.35f), V2(0.24f, 0.34f), 2.5f, 0, sun, orange, 1);
circle(a1, 0.8f); sheet(a1, tFeather.Item2); spin(a1, 1.2f); { var m = a1.main; m.gravityModifier = -0.03f; }
var a2 = ps("Glints", aura.transform, mSparkle, true, true, V2(0.5f, 0.8f), V2(0.1f, 0.3f), V2(0.14f, 0.24f), 6f, 0, sun, orange, 2);
circle(a2, 0.9f); sheet(a2, true); grow(a2, 1f, 0f);
var auraPrefab = save(aura);

// ---- Trail: lửa vàng nhỏ + lông lửa rơi + tàn lửa (sáng, không khói).
var trail = new UnityEngine.GameObject("Phoenix_Trail");
var t1 = ps("Flames", trail.transform, mFlame, true, true, V2(0.4f, 0.6f), V2(0.4f, 0.9f), V2(0.35f, 0.55f), 12f, 0, sun, orange, -1);
circle(t1, 0.35f); sheet(t1, flameSheet); grow(t1, 1f, 0.25f); { var m = t1.main; m.gravityModifier = -0.15f; }
var t2 = ps("Feathers", trail.transform, mFeather, true, true, V2(0.8f, 1.1f), V2(0.2f, 0.5f), V2(0.24f, 0.36f), 5f, 0, sun, orange, 0);
circle(t2, 0.4f); sheet(t2, tFeather.Item2); spin(t2, 2f); { var m = t2.main; m.gravityModifier = 0.12f; }
var t3 = ps("Embers", trail.transform, mEmber, true, true, V2(0.5f, 0.8f), V2(0.3f, 0.8f), V2(0.12f, 0.22f), 16f, 0, sun, orange, 1);
circle(t3, 0.45f); sheet(t3, true); grow(t3, 1f, 0f);
var trailPrefab = save(trail);

// ---- Gather: quầng vàng phình + đốm sáng hút vào phượng hoàng.
var gather = new UnityEngine.GameObject("Phoenix_Gather");
var g1 = ps("Glow", gather.transform, mGlow, false, false, V2(0.6f, 0.6f), zero, V2(2.2f, 2.2f), 0f, 1, sun, orange, -1); grow(g1, 0.3f, 1.2f);
var g2 = ps("SuckIn", gather.transform, mSparkle, false, false, V2(0.35f, 0.4f), V2(-4f, -3f), V2(0.16f, 0.26f), 0f, 16, sun, orange, 2);
circle(g2, 1.4f); sheet(g2, true); { var sh = g2.shape; sh.radiusThickness = 0f; }
var gatherPrefab = save(gather);

// ---- FeatherRain (tâm hero): lông lửa rơi lả tả từ trên xuống + đốm sáng.
var rain = new UnityEngine.GameObject("Phoenix_FeatherRain");
var f1 = ps("Feathers", rain.transform, mFeather, true, false, V2(1f, 1.3f), V2(0f, 0.2f), V2(0.32f, 0.48f), 20f, 0, sun, orange, 2);
{ var m = f1.main; m.duration = 0.9f; m.gravityModifier = 0.22f;
  var sh = f1.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Box; sh.scale = new UnityEngine.Vector3(2.6f, 0.2f, 0f); }
f1.transform.localPosition = new UnityEngine.Vector3(0f, 2.4f, 0f); sheet(f1, tFeather.Item2); spin(f1, 2.5f);
var f2 = ps("Glints", rain.transform, mSparkle, true, false, V2(0.6f, 0.9f), V2(0f, 0.3f), V2(0.14f, 0.24f), 18f, 0, sun, orange, 3);
{ var m = f2.main; m.duration = 0.9f; m.gravityModifier = 0.1f;
  var sh = f2.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Box; sh.scale = new UnityEngine.Vector3(2.4f, 1.6f, 0f); }
f2.transform.localPosition = new UnityEngine.Vector3(0f, 1.4f, 0f); sheet(f2, true); grow(f2, 1f, 0f);
var rainPrefab = save(rain);

// ---- Rebirth (chân hero): cột sáng + hào quang xoay + đôi cánh lửa sau lưng + lửa bốc quanh chân.
var rebirth = new UnityEngine.GameObject("Phoenix_Rebirth");
var r1 = ps("Pillar", rebirth.transform, mPillar, false, false, V2(1.5f, 1.5f), zero, V2(1f, 1f), 0f, 1, sun, orange, -2);
{ var m = r1.main; m.startSize3D = true; m.startSizeX = 1.7f; m.startSizeY = 6f; m.startSizeZ = 1f; }
r1.transform.localPosition = new UnityEngine.Vector3(0f, 3f, 0f);
var r2 = ps("Sunburst", rebirth.transform, mSun, false, false, V2(1.5f, 1.5f), zero, V2(4.2f, 4.2f), 0f, 1, sun, orange, -3);
{ var rot = r2.rotationOverLifetime; rot.enabled = true; rot.z = 0.8f; }
grow(r2, 0.4f, 1.1f); r2.transform.localPosition = new UnityEngine.Vector3(0f, 2.4f, 0f);
var r3 = ps("Wings", rebirth.transform, mWings, false, false, V2(1.5f, 1.5f), zero, V2(1f, 1f), 0f, 1, new UnityEngine.Color(1f, 0.7f, 0.25f, 0.9f), orange, -1);
{ var m = r3.main; m.startSize3D = true; m.startSizeX = 6.4f; m.startSizeY = 3.2f; m.startSizeZ = 1f;
  var s = r3.sizeOverLifetime; s.enabled = true; s.size = pop(0.3f, 1.08f, 0.3f, 1f); }
r3.transform.localPosition = new UnityEngine.Vector3(0f, 2.6f, 0f);
var r4 = ps("Flames", rebirth.transform, mFlame, false, false, V2(0.5f, 0.8f), zero, V2(0.4f, 0.6f), 0f, 14, sun, crimson, 1);
circle(r4, 0.9f); sheet(r4, flameSheet); grow(r4, 0.6f, 1f); velY(r4, 1.6f); { var sh = r4.shape; sh.radiusThickness = 0f; }
var rebirthPrefab = save(rebirth);

// ---- Revived (tâm hero, = reviveVfx): vòng sóng + chớp + huy hiệu + đốm sáng + lông toả.
var revived = new UnityEngine.GameObject("Phoenix_Revived");
var v1 = ps("Ring", revived.transform, mRing, false, false, V2(0.45f, 0.45f), zero, V2(3.6f, 3.6f), 0f, 1, sun, orange, 1); grow(v1, 0.2f, 1f);
var v2 = ps("Flash", revived.transform, mGlow, false, false, V2(0.3f, 0.3f), zero, V2(3.2f, 3.2f), 0f, 1, sun, orange, 2); grow(v2, 0.5f, 1.2f);
var v3 = ps("Crest", revived.transform, mCrest, false, false, V2(1.2f, 1.2f), zero, V2(1f, 1f), 0f, 1, white, white, 4);
{ var s = v3.sizeOverLifetime; s.enabled = true; s.size = pop(0.2f, 1.25f, 0.18f, 1f); } velY(v3, 0.45f);
v3.transform.localPosition = new UnityEngine.Vector3(0f, 1.9f, 0f);
var v4 = ps("Glints", revived.transform, mSparkle, false, false, V2(0.5f, 0.8f), V2(2f, 4f), V2(0.18f, 0.3f), 0f, 18, sun, orange, 3);
circle(v4, 0.3f); sheet(v4, true); grow(v4, 1f, 0f);
var v5 = ps("Feathers", revived.transform, mFeather, false, false, V2(0.8f, 1.1f), V2(2f, 3.5f), V2(0.3f, 0.42f), 0f, 8, sun, orange, 2);
circle(v5, 0.3f); sheet(v5, tFeather.Item2); spin(v5, 3f); { var m = v5.main; m.gravityModifier = 0.3f; }
var revivedPrefab = save(revived);

// ---- Land (chân hero): bụi kem toả ngang + vòng nhỏ + đốm sáng.
var land = new UnityEngine.GameObject("Phoenix_Land");
var l1 = ps("Dust", land.transform, mSmoke, false, false, V2(0.4f, 0.6f), V2(1.2f, 2f), V2(0.5f, 0.8f), 0f, 6, smokeCol, smokeCol, -1);
cone(l1, 80f, 0.2f, up); sheet(l1, true); grow(l1, 0.6f, 1.3f); { var m = l1.main; m.gravityModifier = 0.4f; }
var l2 = ps("Ring", land.transform, mRing, false, false, V2(0.35f, 0.35f), zero, V2(2.2f, 2.2f), 0f, 1, sun, orange, -1); grow(l2, 0.2f, 1f);
var l3 = ps("Glints", land.transform, mSparkle, false, false, V2(0.4f, 0.6f), V2(1f, 2f), V2(0.14f, 0.22f), 0f, 10, sun, orange, 2);
cone(l3, 50f, 0.3f, up); sheet(l3, true); grow(l3, 1f, 0f);
var landPrefab = save(land);

// ---- Gán asset.
var so = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/_Game/Data/Configs/Pet/Pet_RedPhoenix.asset");
var sobj = new UnityEditor.SerializedObject(so);
sobj.FindProperty("auraVfx").objectReferenceValue = auraPrefab;
sobj.FindProperty("auraOffset").vector2Value = new UnityEngine.Vector2(0f, 1f);
sobj.FindProperty("moveTrailVfx").objectReferenceValue = trailPrefab;
sobj.FindProperty("trailOffset").vector2Value = new UnityEngine.Vector2(0f, 0.8f);
sobj.FindProperty("gatherVfx").objectReferenceValue = gatherPrefab;
sobj.FindProperty("featherRainVfx").objectReferenceValue = rainPrefab;
sobj.FindProperty("rebirthVfx").objectReferenceValue = rebirthPrefab;
sobj.FindProperty("reviveVfx").objectReferenceValue = revivedPrefab;
sobj.FindProperty("landVfx").objectReferenceValue = landPrefab;
sobj.FindProperty("reviveFeedback.fallbackHitDelay").floatValue = 0.5f;
sobj.FindProperty("reviveFeedback.vibrate").boolValue = true;
sobj.FindProperty("reviveFeedback.vibration").enumValueIndex = 1;
sobj.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.EditorUtility.SetDirty(so);
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
