// Dựng VFX Dominance Dragon: Prefabs/Pet/Vfx/Dragon_* + prefab win (skeleton dragon_win) + gán Pet_DominanceDragon.asset.
// Chạy: unity command eval_file <file> --detach. CHÚ Ý: ghi đè prefab Dragon_* và material M_Dragon_*.
// Texture: dùng Texture/VFX/Pet/Dragon/<tên> nếu đã có, chưa có thì dùng texture tạm → có texture thì chạy lại
// (nếu user đã chỉnh tay prefab Dragon_* thì chỉ đổi material, đừng chạy lại cả script).
var dragonTex = "Assets/_Game/Texture/VFX/Pet/Dragon/";
var etf = "Assets/Epic Toon FX/Textures/";
var matDir = "Assets/_Game/Materials/Particle/Pet/";
var vfxDir = "Assets/_Game/Prefabs/Pet/Vfx/";
var shader = UnityEngine.Shader.Find("HeroTower/VFX/Particle Blend");
var log = new System.Text.StringBuilder();

// (đường dẫn texture, có sheet 2x2 không)
System.Func<string, string, bool, System.Tuple<string, bool>> pick = (dragonName, fallback, fallbackSheet) =>
{
    var real = dragonTex + dragonName + ".png";
    if (System.IO.File.Exists(real))
    {
        var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(real);
        imp.alphaIsTransparency = true; imp.wrapMode = UnityEngine.TextureWrapMode.Clamp; imp.mipmapEnabled = false; imp.maxTextureSize = 512;
        imp.SaveAndReimport();
        return System.Tuple.Create(real, dragonName.EndsWith("_2x2"));
    }
    log.AppendLine("placeholder for " + dragonName + " -> " + fallback);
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

var tFlame = pick("dragon_flame_2x2", etf + "fire_soft_spiky.png", false);
var tWave = pick("dragon_roarwave", etf + "wave_soft.png", false);
var tEmber = pick("dragon_ember_2x2", "Assets/_Game/Texture/VFX/Pet/Common/pet_sparkle_2x2.png", true);
var tArrow = pick("dragon_debuff_arrow", "Assets/_Game/Texture/VFX/Pet/Common/pet_star.png", false);
var tEmblem = pick("dragon_buff_emblem", "Assets/_Game/Texture/VFX/Pet/Common/pet_star.png", false);
var tRock = pick("dragon_rock_2x2", etf + "notes.png", false);

var mFlame = mat("M_Dragon_Flame", tFlame.Item1, false);
var mWave = mat("M_Dragon_RoarWave", tWave.Item1, false);
var mEmber = mat("M_Dragon_Ember", tEmber.Item1, false);
var mArrow = mat("M_Dragon_Debuff", tArrow.Item1, false);
var mEmblem = mat("M_Dragon_Emblem", tEmblem.Item1, false);
var mRock = mat("M_Dragon_Rock", tRock.Item1, false);
var mSmoke = mat("M_Dragon_Smoke", "Assets/_Game/Texture/VFX/Pet/Reaper/reaper_smokepuff_2x2.png", false);
var mGlow = load("M_Frost_Glow");
var mRing = load("M_Frost_Ring");
var mStreak = load("M_Frost_Streak");
var mSparkle = load("M_Frost_Sparkle");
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

// ---- Aura: tàn lửa bốc lên + vài ngọn lửa nhỏ lập loè quanh thân.
var aura = new UnityEngine.GameObject("Dragon_Aura");
var a1 = ps("Embers", aura.transform, mEmber, true, true, V2(0.8f, 1.2f), V2(0.3f, 0.7f), V2(0.12f, 0.22f), 9f, 0, gold, red, 1);
circle(a1, 0.9f); sheet(a1, tEmber.Item2); grow(a1, 1f, 0.3f); { var m = a1.main; m.gravityModifier = -0.12f; }
var a2 = ps("Flames", aura.transform, mFlame, false, true, V2(0.45f, 0.65f), V2(0.2f, 0.4f), V2(0.3f, 0.45f), 4f, 0, fire, red, -1);
circle(a2, 0.6f); sheet(a2, tFlame.Item2); grow(a2, 0.6f, 1f);
var auraPrefab = save(aura);

// ---- Trail: lửa + tàn lửa + khói sau lưng.
var trail = new UnityEngine.GameObject("Dragon_Trail");
// Trail: lửa vàng-cam rõ + tàn lửa + lấp lánh, không khói (user: v1 tối, v2 yếu quá).
var t1 = ps("Flames", trail.transform, mFlame, true, true, V2(0.45f, 0.65f), V2(0.5f, 1f), V2(0.42f, 0.62f), 16f, 0, gold, fire, -1);
circle(t1, 0.4f); sheet(t1, tFlame.Item2); grow(t1, 1f, 0.25f); { var m = t1.main; m.gravityModifier = -0.2f; }
var t2 = ps("Embers", trail.transform, mEmber, true, true, V2(0.6f, 0.9f), V2(0.4f, 1f), V2(0.14f, 0.24f), 20f, 0, gold, fire, 0);
circle(t2, 0.5f); sheet(t2, tEmber.Item2); grow(t2, 1f, 0f);
var t3 = ps("Sparkles", trail.transform, mSparkle, true, true, V2(0.4f, 0.6f), V2(0.1f, 0.4f), V2(0.18f, 0.3f), 14f, 0, new UnityEngine.Color(1f, 0.95f, 0.7f, 1f), gold, 1);
circle(t3, 0.4f); sheet(t3, true); grow(t3, 1f, 0f);
var trailPrefab = save(trail);

// ---- Charge: tàn lửa bị hút vào miệng + quầng nóng.
var charge = new UnityEngine.GameObject("Dragon_Charge");
var c1 = ps("SuckIn", charge.transform, mEmber, false, false, V2(0.28f, 0.32f), V2(-4.5f, -3.5f), V2(0.12f, 0.22f), 0f, 16, gold, fire, 2);
circle(c1, 1.3f); sheet(c1, tEmber.Item2); { var sh = c1.shape; sh.radiusThickness = 0f; }
var c2 = ps("Heat", charge.transform, mGlow, false, false, V2(0.35f, 0.35f), zero, V2(1.3f, 1.3f), 0f, 1, fire, red, 1); grow(c2, 0.3f, 1.1f);
var chargePrefab = save(charge);

// ---- RoarBurst (+X = hướng rống): lửa phụt, khói, vòng sóng, chớp, tia.
var burst = new UnityEngine.GameObject("Dragon_RoarBurst");
var b1 = ps("FlameJet", burst.transform, mFlame, false, false, V2(0.25f, 0.4f), V2(5f, 8f), V2(0.5f, 0.85f), 0f, 14, gold, red, 2);
cone(b1, 18f, 0.1f, forwardX); sheet(b1, tFlame.Item2); grow(b1, 0.8f, 1.6f); spin(b1, 2f);
var b2 = ps("Smoke", burst.transform, mSmoke, false, false, V2(0.5f, 0.7f), V2(1.5f, 3f), V2(0.7f, 1.1f), 0f, 7, smokeCol, smokeCol, -1);
cone(b2, 35f, 0.2f, forwardX); sheet(b2, true); grow(b2, 0.6f, 1.4f);
var b3 = ps("Ring", burst.transform, mRing, false, false, V2(0.35f, 0.35f), zero, V2(2.6f, 2.6f), 0f, 1, gold, fire, 1); grow(b3, 0.2f, 1f);
var b4 = ps("Flash", burst.transform, mGlow, false, false, V2(0.22f, 0.22f), zero, V2(2.4f, 2.4f), 0f, 1, gold, fire, 2); grow(b4, 0.5f, 1.2f);
var b5 = ps("Sparks", burst.transform, mStreak, false, false, V2(0.2f, 0.35f), V2(8f, 12f), V2(0.15f, 0.25f), 0f, 12, gold, fire, 3);
cone(b5, 30f, 0.1f, forwardX); { var r = b5.GetComponent<UnityEngine.ParticleSystemRenderer>(); r.renderMode = UnityEngine.ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1f; }
var burstPrefab = save(burst);

// ---- RoarWave: 1 vòng cung theo +X (code cho bay + phình), kéo tàn lửa.
var wave = new UnityEngine.GameObject("Dragon_RoarWave");
var w1 = ps("Wave", wave.transform, mWave, false, false, V2(1.3f, 1.3f), zero, V2(1f, 1f), 0f, 1, gold, fire, 2);
{ var m = w1.main; m.startSize3D = true; m.startSizeX = 2.4f; m.startSizeY = 1.2f; m.startSizeZ = 1f; m.duration = 1.4f;
  w1.GetComponent<UnityEngine.ParticleSystemRenderer>().alignment = UnityEngine.ParticleSystemRenderSpace.Local; }
var w2 = ps("Embers", wave.transform, mEmber, true, true, V2(0.3f, 0.5f), V2(0f, 0.4f), V2(0.1f, 0.18f), 30f, 0, gold, red, 1);
{ var sh = w2.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Box; sh.scale = new UnityEngine.Vector3(0.2f, 1f, 0f); }
sheet(w2, tEmber.Item2); grow(w2, 1f, 0f);
var wavePrefab = save(wave);

// ---- WaveRing: vòng lan tròn, code scale = khoảng cách xa nhất (size 2 = đường kính 2 đơn vị ở scale 1).
var ringGo = new UnityEngine.GameObject("Dragon_WaveRing");
var r1 = ps("Ring", ringGo.transform, mRing, false, false, V2(1.1f, 1.1f), zero, V2(2f, 2f), 0f, 1, fire, red, -1);
grow(r1, 0.05f, 1f);
var ringPrefab = save(ringGo);

// ---- Debuff: 2 mũi tên đỏ chúi xuống trên đầu quái + tàn lửa rơi.
var debuff = new UnityEngine.GameObject("Dragon_Debuff");
var d1 = ps("Arrow", debuff.transform, mArrow, false, false, V2(0.9f, 0.9f), zero, V2(0.7f, 0.7f), 0f, 1, red, deep, 3);
{ var v = d1.velocityOverLifetime; v.enabled = true; v.space = UnityEngine.ParticleSystemSimulationSpace.Local; v.x = 0f; v.y = -0.7f; v.z = 0f;
  var s = d1.sizeOverLifetime; s.enabled = true; s.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0.3f), new UnityEngine.Keyframe(0.15f, 1.15f), new UnityEngine.Keyframe(0.3f, 1f), new UnityEngine.Keyframe(1f, 0.9f))); }
var d2 = ps("Arrow2", debuff.transform, mArrow, false, false, V2(0.75f, 0.75f), zero, V2(0.45f, 0.45f), 0f, 0, red, deep, 3);
{ var em = d2.emission; em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0.15f, (short)1) });
  var v = d2.velocityOverLifetime; v.enabled = true; v.space = UnityEngine.ParticleSystemSimulationSpace.Local; v.x = 0f; v.y = -0.9f; v.z = 0f; }
d2.transform.localPosition = new UnityEngine.Vector3(0f, -0.45f, 0f);
var d3 = ps("Embers", debuff.transform, mEmber, false, false, V2(0.4f, 0.6f), V2(0.5f, 1.5f), V2(0.1f, 0.18f), 0f, 8, fire, deep, 2);
circle(d3, 0.3f); sheet(d3, tEmber.Item2); { var m = d3.main; m.gravityModifier = 0.5f; }
var debuffPrefab = save(debuff);

// ---- PlayerBuff: huy hiệu rồng loé trên đầu hero + vòng lửa + tàn lửa bốc lên + chớp.
var buff = new UnityEngine.GameObject("Dragon_PlayerBuff");
var p1 = ps("Emblem", buff.transform, mEmblem, false, false, V2(1.1f, 1.1f), zero, V2(1.1f, 1.1f), 0f, 1, white, white, 4);
{ var s = p1.sizeOverLifetime; s.enabled = true; s.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0.2f), new UnityEngine.Keyframe(0.2f, 1.2f), new UnityEngine.Keyframe(0.35f, 1f), new UnityEngine.Keyframe(1f, 1f)));
  var v = p1.velocityOverLifetime; v.enabled = true; v.space = UnityEngine.ParticleSystemSimulationSpace.Local; v.x = 0f; v.y = 0.4f; v.z = 0f; }
p1.transform.localPosition = new UnityEngine.Vector3(0f, 1.8f, 0f);
var p2 = ps("FlameRing", buff.transform, mFlame, false, false, V2(0.5f, 0.7f), zero, V2(0.35f, 0.55f), 0f, 14, fire, red, 2);
circle(p2, 1.1f); sheet(p2, tFlame.Item2); grow(p2, 0.5f, 1f); { var sh = p2.shape; sh.radiusThickness = 0f;
  var v = p2.velocityOverLifetime; v.enabled = true; v.space = UnityEngine.ParticleSystemSimulationSpace.Local; v.x = 0f; v.y = 1.2f; v.z = 0f; }
p2.transform.localPosition = new UnityEngine.Vector3(0f, -1.6f, 0f);
var p3 = ps("Embers", buff.transform, mEmber, false, false, V2(0.6f, 0.9f), V2(1f, 2.5f), V2(0.12f, 0.22f), 0f, 18, gold, red, 3);
cone(p3, 25f, 0.8f, up); sheet(p3, tEmber.Item2); grow(p3, 1f, 0.2f);
p3.transform.localPosition = new UnityEngine.Vector3(0f, -1.6f, 0f);
var p4 = ps("Flash", buff.transform, mGlow, false, false, V2(0.3f, 0.3f), zero, V2(3f, 3f), 0f, 1, gold, fire, 1); grow(p4, 0.5f, 1.2f);
var buffPrefab = save(buff);

// ---- WinRock: nốt nhạc / tia sét / sao bắn ra từ guitar, lặp (con của visual win).
var rock = new UnityEngine.GameObject("Dragon_WinRock");
var k1 = ps("Notes", rock.transform, mRock, true, true, V2(1f, 1.4f), V2(1.2f, 2f), V2(0.35f, 0.5f), 3f, 0, gold, fire, 2);
cone(k1, 35f, 0.2f, up); sheet(k1, tRock.Item2); spin(k1, 1.5f); grow(k1, 0.6f, 1f);
{ var m = k1.main; m.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(gold, fire); }
var k2 = ps("Sparkles", rock.transform, mSparkle, true, true, V2(0.4f, 0.6f), V2(0.5f, 1.2f), V2(0.15f, 0.25f), 5f, 0, gold, fire, 3);
cone(k2, 45f, 0.3f, up); sheet(k2, true); grow(k2, 1f, 0f);
var rockPrefab = save(rock);

// ---- Prefab win: copy visual chính, đổi SkeletonData sang dragon_win.
var mainVisual = "Assets/_Game/Prefabs/Pet/Pet_DominanceDragon.prefab";
var winVisual = "Assets/_Game/Prefabs/Pet/Pet_DominanceDragon_Win.prefab";
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(winVisual) == null)
    UnityEditor.AssetDatabase.CopyAsset(mainVisual, winVisual);
var winRoot = UnityEditor.PrefabUtility.LoadPrefabContents(winVisual);
winRoot.name = "Pet_DominanceDragon_Win";
var winSkel = winRoot.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(true);
winSkel.skeletonDataAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>("Assets/_Game/Model_Spine/Pet/dragon_win_SkeletonData.asset");
winSkel.AnimationName = "animation";
winSkel.loop = true;
winSkel.Initialize(true);
UnityEditor.PrefabUtility.SaveAsPrefabAsset(winRoot, winVisual);
UnityEditor.PrefabUtility.UnloadPrefabContents(winRoot);
var winPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(winVisual);

// ---- Miệng: đo khung đầu 'dragon_head_roar' giữa lúc rống, đổi sang toạ độ bone.
var mainData = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>("Assets/_Game/Model_Spine/Pet/dragon_1_SkeletonData.asset");
var skeleton = new Spine.Skeleton(mainData.GetSkeletonData(true));
var anim = skeleton.Data.FindAnimation("roar");
skeleton.SetToSetupPose();
anim.Apply(skeleton, 0f, 0.5f, false, null, 1f, Spine.MixBlend.Setup, Spine.MixDirection.In);
skeleton.UpdateWorldTransform(Spine.Skeleton.Physics.None);
var slot = skeleton.FindSlot("dragon_head_roar");
var region = (slot != null ? skeleton.GetAttachment(slot.Data.Index, "dragon_head_roar") : null) as Spine.VertexAttachment;
var mouthOffset = UnityEngine.Vector2.zero;
var headBone = skeleton.FindBone("dragon_head_idle");
if (region != null && headBone != null)
{
    var verts = new float[region.WorldVerticesLength];
    region.ComputeWorldVertices(slot, 0, region.WorldVerticesLength, verts, 0, 2);
    float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
    for (int i = 0; i < verts.Length; i += 2)
    {
        minX = UnityEngine.Mathf.Min(minX, verts[i]); maxX = UnityEngine.Mathf.Max(maxX, verts[i]);
        minY = UnityEngine.Mathf.Min(minY, verts[i + 1]); maxY = UnityEngine.Mathf.Max(maxY, verts[i + 1]);
    }
    float mx = minX + (maxX - minX) * 0.45f, my = minY + (maxY - minY) * 0.28f;
    headBone.WorldToLocal(mx, my, out float lx, out float ly);
    mouthOffset = new UnityEngine.Vector2(lx, ly);
    log.AppendLine(string.Format("head box x[{0:F2},{1:F2}] y[{2:F2},{3:F2}] mouthLocal=({4:F2},{5:F2})", minX, maxX, minY, maxY, lx, ly));
}
else log.AppendLine("mouth: không tìm thấy slot/region dragon_head_roar");

// ---- Gán asset.
var so = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/_Game/Data/Configs/Pet/Pet_DominanceDragon.asset");
var sobj = new UnityEditor.SerializedObject(so);
sobj.FindProperty("moveTrailVfx").objectReferenceValue = trailPrefab;
sobj.FindProperty("trailOffset").vector2Value = new UnityEngine.Vector2(0f, 1f);
sobj.FindProperty("auraVfx").objectReferenceValue = auraPrefab;
sobj.FindProperty("auraOffset").vector2Value = new UnityEngine.Vector2(0f, 1.2f);
sobj.FindProperty("playerBuffVfx").objectReferenceValue = buffPrefab;
sobj.FindProperty("chargeVfx").objectReferenceValue = chargePrefab;
sobj.FindProperty("roarBurstVfx").objectReferenceValue = burstPrefab;
sobj.FindProperty("roarWaveVfx").objectReferenceValue = wavePrefab;
sobj.FindProperty("waveRingVfx").objectReferenceValue = ringPrefab;
sobj.FindProperty("debuffVfx").objectReferenceValue = debuffPrefab;
sobj.FindProperty("mouthBone").stringValue = "dragon_head_idle";
sobj.FindProperty("mouthOffset").vector2Value = mouthOffset;
sobj.FindProperty("winVisualPrefab").objectReferenceValue = winPrefab;
sobj.FindProperty("winVfx").objectReferenceValue = rockPrefab;
sobj.FindProperty("winVfxOffset").vector2Value = new UnityEngine.Vector2(0.3f, 1.2f);
sobj.FindProperty("anims.win").stringValue = "animation";
sobj.FindProperty("cameraReturnDuration").floatValue = 1.3f;
sobj.FindProperty("skillFeedback.fallbackHitDelay").floatValue = 0.33f;
sobj.FindProperty("skillFeedback.vibrate").boolValue = true;
sobj.FindProperty("skillFeedback.vibration").enumValueIndex = 2;
sobj.FindProperty("skillFeedback.cameraShake").enumValueIndex = 3;
sobj.FindProperty("skillFeedback.sfx").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>("Assets/_Game/AudioClip/sfx_Male_Boss_Roar.ogg");
sobj.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.EditorUtility.SetDirty(so);
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
