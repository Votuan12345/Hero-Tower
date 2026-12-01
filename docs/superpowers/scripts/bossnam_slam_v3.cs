// Boss Nấm v3 — dựng lại Boss Jump - Nam (delay 0.3) + Boss Slam - Nam (delay 1.167) theo video demo
// (vfx-briefs/boss_nam_slam/demo_attack_boss.mp4): bụi be, đá nâu, gai + xoáy xanh (flipbook từ demo_sheet_3), đĩa sáng dưới đất, vệt tốc độ lúc rơi.
// Texture: chạy bossnam_v3_textures.py trước. Giữ tên/GUID prefab. KHÔNG chạy lại bossnam_vfx_build.cs. Root Lash / Root Hit không đổi.
// Toạ độ = local SlotVFX của boss (scale 1.3): đất y = 0, boss quay mặt -X. autoStopDelay: Jump 1.5s, Slam 2s → particle phải tắt trước đó.
// Chạy: unity command eval_file <file>. Chạy lại an toàn.
var log = new System.Text.StringBuilder();
var texDir = "Assets/_Game/Texture/VFX/Enemy/Nam/";
var matDir = "Assets/_Game/Materials/Particle/Nam/";
var vfxDir = "Assets/_Game/Prefabs/Particle/Combat/Nam/";
var shader = UnityEngine.Shader.Find("HeroTower/VFX/Particle Blend");
UnityEditor.AssetDatabase.Refresh();

foreach (var n in new[] { "bossnam_spike_flip_4x4", "bossnam_dust_2x2", "bossnam_rockbrown_2x2", "bossnam_beam", "bossnam_grounddisk", "bossnam_groundring" })
{
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texDir + n + ".png");
    bool big = n == "bossnam_spike_flip_4x4";
    imp.textureType = UnityEditor.TextureImporterType.Default;
    imp.alphaIsTransparency = true;
    imp.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    imp.mipmapEnabled = false;
    imp.maxTextureSize = big ? 2048 : 512;
    var android = imp.GetPlatformTextureSettings("Android");
    android.overridden = true; android.maxTextureSize = imp.maxTextureSize;
    android.format = big ? UnityEditor.TextureImporterFormat.ASTC_8x8 : UnityEditor.TextureImporterFormat.ASTC_6x6;
    imp.SetPlatformTextureSettings(android);
    imp.SaveAndReimport();
}
foreach (var old in new[] { "M_bossnam_smoke_2x2", "M_bossnam_rock_2x2", "M_bossnam_burst" })
    if (UnityEditor.AssetDatabase.DeleteAsset(matDir + old + ".mat")) log.AppendLine("deleted " + old);

System.Func<string, UnityEngine.Material> mat = n =>
{
    var path = matDir + "M_" + n + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    m.shader = shader;
    m.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texDir + n + ".png"));
    m.SetFloat("_Emission", 1f);
    m.SetFloat("_Opacity", 1f);
    m.SetFloat("_SrcBlend", 5f);
    m.SetFloat("_DstBlend", 10f);
    m.SetFloat("_SrcBlendAlpha", 1f);
    m.SetFloat("_DstBlendAlpha", 10f);
    m.SetFloat("_ZWrite", 0f);
    m.renderQueue = 3000;
    UnityEditor.EditorUtility.SetDirty(m);
    return m;
};
var mSpike = mat("bossnam_spike_flip_4x4");
var mDust = mat("bossnam_dust_2x2");
var mRock = mat("bossnam_rockbrown_2x2");
var mBeam = mat("bossnam_beam");
var mDisk = mat("bossnam_grounddisk");
var mRing = mat("bossnam_groundring");
var mSparkle = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/_Game/Materials/Particle/Pet/M_Frost_Sparkle.mat");
UnityEditor.AssetDatabase.SaveAssets();

System.Func<float, float, UnityEngine.ParticleSystem.MinMaxCurve> R = (a, b) => new UnityEngine.ParticleSystem.MinMaxCurve(a, b);
System.Func<float, float, UnityEngine.ParticleSystem.MinMaxCurve> ease = (a, b) => new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.EaseInOut(0f, a, 1f, b));
System.Func<float, float, UnityEngine.ParticleSystem.MinMaxCurve> popOut = (a, b) =>
    new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, a, 0f, 6f), new UnityEngine.Keyframe(0.35f, b * 0.95f), new UnityEngine.Keyframe(1f, b)));
System.Func<UnityEngine.Color, UnityEngine.Color, float, float, UnityEngine.ParticleSystem.MinMaxGradient> grad = (c0, c1, fadeIn, holdUntil) =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(c0, 0f), new UnityEngine.GradientColorKey(c1, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(fadeIn > 0f ? 0f : 1f, 0f), new UnityEngine.GradientAlphaKey(1f, UnityEngine.Mathf.Max(fadeIn, 0.01f)), new UnityEngine.GradientAlphaKey(1f, holdUntil), new UnityEngine.GradientAlphaKey(0f, 1f) });
    return new UnityEngine.ParticleSystem.MinMaxGradient(g);
};
var white = UnityEngine.Color.white;
UnityEngine.Color lime = new UnityEngine.Color(0.72f, 0.88f, 0.17f, 1f);
UnityEngine.Color paleLime = new UnityEngine.Color(0.96f, 1f, 0.6f, 1f);
UnityEngine.Color windGrey = new UnityEngine.Color(0.85f, 0.8f, 0.7f, 0.75f);

System.Func<UnityEngine.Transform, string, UnityEngine.Material, int, UnityEngine.ParticleSystem> make = (parent, name, m, sortOrder) =>
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(parent, false);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>();
    var main = ps.main;
    main.loop = false; main.playOnAwake = true; main.duration = 1f;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
    main.startSpeed = 0f; main.gravityModifier = 0f; main.maxParticles = 64;
    main.startRotation = 0f;
    var e = ps.emission; e.enabled = true; e.rateOverTime = 0f;
    var s = ps.shape; s.enabled = false;
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = m; r.renderMode = UnityEngine.ParticleSystemRenderMode.Billboard;
    r.sortingLayerName = "VFX"; r.sortingOrder = sortOrder;
    r.alignment = UnityEngine.ParticleSystemRenderSpace.View;
    r.maxParticleSize = 10f;
    return ps;
};
System.Action<UnityEngine.ParticleSystem, float, int> burstAt = (ps, delay, count) =>
{
    var m = ps.main; m.startDelay = delay;
    var e = ps.emission; e.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)count) });
};
System.Action<UnityEngine.ParticleSystem, float, float, float> streamAt = (ps, delay, duration, rate) =>
{
    var m = ps.main; m.startDelay = delay; m.duration = duration;
    var e = ps.emission; e.rateOverTime = rate;
};
System.Action<UnityEngine.ParticleSystem> sheet = ps =>
{
    var t = ps.textureSheetAnimation; t.enabled = true; t.numTilesX = 2; t.numTilesY = 2;
    t.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
    t.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 4f);
    t.cycleCount = 1;
};
// Flipbook 4×4 (12 khung dùng): chạy khung firstFrame → lastFrame trong suốt đời particle.
System.Action<UnityEngine.ParticleSystem, int, int> flipbook = (ps, firstFrame, lastFrame) =>
{
    var t = ps.textureSheetAnimation; t.enabled = true; t.numTilesX = 4; t.numTilesY = 4;
    t.animation = UnityEngine.ParticleSystemAnimationType.WholeSheet;
    t.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, firstFrame / 16f, 1f, (lastFrame + 0.999f) / 16f));
    t.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
    t.cycleCount = 1;
};
System.Action<UnityEngine.ParticleSystem, float, float> coneUp = (ps, angle, radius) =>
{
    var s = ps.shape; s.enabled = true; s.shapeType = UnityEngine.ParticleSystemShapeType.Cone;
    s.angle = angle; s.radius = radius; s.rotation = new UnityEngine.Vector3(-90f, 0f, 0f);
};
System.Action<UnityEngine.ParticleSystem, UnityEngine.Vector3, UnityEngine.Vector3> box = (ps, center, size) =>
{
    var s = ps.shape; s.enabled = true; s.shapeType = UnityEngine.ParticleSystemShapeType.Box;
    s.position = center; s.scale = size; s.rotation = UnityEngine.Vector3.zero;
};
System.Action<UnityEngine.ParticleSystem, float, float, float, float> life = (ps, l0, l1, s0, s1) =>
{
    var m = ps.main; m.startLifetime = R(l0, l1); m.startSize = R(s0, s1);
};
System.Action<UnityEngine.ParticleSystem, float, float, float, float> size2D = (ps, x0, x1, y0, y1) =>
{
    var m = ps.main; m.startSize3D = true; m.startSizeX = R(x0, x1); m.startSizeY = R(y0, y1); m.startSizeZ = 1f;
};
System.Action<UnityEngine.ParticleSystem, UnityEngine.ParticleSystem.MinMaxGradient> colorOL = (ps, g) =>
{
    var c = ps.colorOverLifetime; c.enabled = true; c.color = g;
};
System.Action<UnityEngine.ParticleSystem, UnityEngine.ParticleSystem.MinMaxCurve> sizeOL = (ps, curve) =>
{
    var s = ps.sizeOverLifetime; s.enabled = true; s.size = curve;
};
System.Action<UnityEngine.ParticleSystem, float, float> spin = (ps, degMin, degMax) =>
{
    var m = ps.main; m.startRotation = R(0f, UnityEngine.Mathf.PI * 2f);
    var r = ps.rotationOverLifetime; r.enabled = true; r.z = R(degMin * UnityEngine.Mathf.Deg2Rad, degMax * UnityEngine.Mathf.Deg2Rad);
};
System.Action<UnityEngine.ParticleSystem, float> tilt = (ps, deg) =>
{
    var m = ps.main; m.startRotation = R(-deg * UnityEngine.Mathf.Deg2Rad, deg * UnityEngine.Mathf.Deg2Rad);
};
System.Action<UnityEngine.ParticleSystem, UnityEngine.ParticleSystem.MinMaxCurve, UnityEngine.ParticleSystem.MinMaxCurve> vel = (ps, x, y) =>
{
    var v = ps.velocityOverLifetime; v.enabled = true; v.space = UnityEngine.ParticleSystemSimulationSpace.Local;
    v.x = x; v.y = y; v.z = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
};
System.Action<UnityEngine.ParticleSystem, float> drag = (ps, d) =>
{
    var l = ps.limitVelocityOverLifetime; l.enabled = true; l.drag = d; l.multiplyDragByParticleSize = false; l.multiplyDragByParticleVelocity = true; l.limit = 100f;
};
// Đá nảy 1 lần trên mặt đất y = 0 (plane = child GroundPlane, pháp tuyến +Y).
System.Action<UnityEngine.ParticleSystem, UnityEngine.Transform> bounce = (ps, plane) =>
{
    var c = ps.collision; c.enabled = true; c.type = UnityEngine.ParticleSystemCollisionType.Planes;
    c.AddPlane(plane); c.bounce = R(0.25f, 0.4f); c.dampen = R(0.35f, 0.5f); c.lifetimeLoss = 0f; c.radiusScale = 0.4f;
};
System.Action<UnityEngine.ParticleSystem> local = ps => { var m = ps.main; m.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local; };
System.Action<string, System.Action<UnityEngine.Transform>> build = (path, fill) =>
{
    var guidBefore = UnityEditor.AssetDatabase.AssetPathToGUID(path);
    var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    var root = new UnityEngine.GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
    fill(root.transform);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    log.AppendLine("built " + path + " guid " + guidBefore + " → " + UnityEditor.AssetDatabase.AssetPathToGUID(path));
};
System.Func<UnityEngine.Transform, UnityEngine.Transform> groundPlane = root =>
{
    var g = new UnityEngine.GameObject("GroundPlane").transform; g.SetParent(root, false); return g;
};

// ================= 1. NHẢY LÊN (attackVFX delay 0.3, autoStop 1.5) =================
// Video: chớp gai xanh dưới chân → cột sáng xanh bắn lên + bụi be hai bên + sỏi; lúc rơi xuống (≈0.95s) có vệt gió quanh boss.
build(vfxDir + "Boss Jump - Nam.prefab", root =>
{
    var plane = groundPlane(root);

    var spike = make(root, "SpikeFlash", mSpike, 3);
    burstAt(spike, 0f, 1); local(spike); flipbook(spike, 0, 3);
    life(spike, 0.3f, 0.3f, 1f, 1f); size2D(spike, 7f, 7f, 3.5f, 3.5f);
    spike.GetComponent<UnityEngine.ParticleSystemRenderer>().pivot = new UnityEngine.Vector3(0f, 0.3f, 0f);
    colorOL(spike, grad(white, white, 0f, 0.6f));

    var beams = make(root, "RisingBeams", mBeam, 2);
    streamAt(beams, 0.02f, 0.3f, 45f); box(beams, new UnityEngine.Vector3(0f, 0.8f, 0f), new UnityEngine.Vector3(5f, 0.6f, 0.1f));
    life(beams, 0.22f, 0.35f, 1f, 1f); size2D(beams, 0.6f, 1.1f, 3f, 5f);
    var bmm = beams.main; bmm.startColor = paleLime;
    vel(beams, R(0f, 0f), R(12f, 20f)); colorOL(beams, grad(paleLime, lime, 0.1f, 0.4f));

    var dust = make(root, "Dust", mDust, 1);
    burstAt(dust, 0f, 8); sheet(dust); box(dust, new UnityEngine.Vector3(0f, 0.5f, 0f), new UnityEngine.Vector3(5f, 0.3f, 0.1f));
    life(dust, 0.6f, 0.9f, 1.8f, 2.8f); tilt(dust, 12f);
    vel(dust, R(-7f, 7f), R(0.2f, 1f)); drag(dust, 0.1f);
    sizeOL(dust, ease(0.6f, 1.25f)); colorOL(dust, grad(white, white, 0.06f, 0.5f));

    var rocks = make(root, "Pebbles", mRock, 4);
    burstAt(rocks, 0f, 6); sheet(rocks); coneUp(rocks, 45f, 1.6f);
    life(rocks, 0.8f, 1.1f, 0.5f, 0.85f); spin(rocks, -360f, 360f);
    var rkm = rocks.main; rkm.startSpeed = R(6f, 10f); rkm.gravityModifier = 2.5f;
    bounce(rocks, plane); colorOL(rocks, grad(white, white, 0f, 0.8f));

    var wind = make(root, "FallSpeedLines", mBeam, 0);
    streamAt(wind, 0.62f, 0.22f, 45f); local(wind); box(wind, new UnityEngine.Vector3(0f, 4.5f, 0f), new UnityEngine.Vector3(11f, 4f, 0.1f));
    life(wind, 0.16f, 0.24f, 1f, 1f); size2D(wind, 0.12f, 0.22f, 2.5f, 4f);
    var wm = wind.main; wm.startColor = windGrey;
    vel(wind, R(0f, 0f), R(-30f, -20f)); colorOL(wind, grad(white, white, 0.2f, 0.5f));
});

// ================= 2. ĐÁP ĐẤT (attackVFX delay 1.167, autoStop 2.0) =================
// Video: gai xanh thấp + đá nâu văng + bụi be tạt ngang → đĩa sáng xanh lan rộng dưới đất → xoáy xanh tan dần.
build(vfxDir + "Boss Slam - Nam.prefab", root =>
{
    var plane = groundPlane(root);

    var disk = make(root, "GroundDisk", mDisk, 1);
    burstAt(disk, 0.06f, 1); local(disk); disk.transform.localPosition = new UnityEngine.Vector3(0f, 0.1f, 0f);
    life(disk, 0.55f, 0.55f, 1f, 1f); size2D(disk, 15f, 15f, 5f, 5f);
    var dm = disk.main; dm.startColor = new UnityEngine.Color(0.8f, 1f, 0.35f, 1f);
    sizeOL(disk, popOut(0.3f, 1.1f)); colorOL(disk, grad(white, white, 0f, 0.45f));

    var ring = make(root, "GroundRing", mRing, 2);
    burstAt(ring, 0.1f, 1); local(ring); ring.transform.localPosition = new UnityEngine.Vector3(0f, 0.1f, 0f);
    life(ring, 0.5f, 0.5f, 1f, 1f); size2D(ring, 17f, 17f, 6.8f, 6.8f);
    var rm = ring.main; rm.startColor = paleLime;
    sizeOL(ring, popOut(0.4f, 1.2f)); colorOL(ring, grad(white, white, 0f, 0.35f));

    var dust = make(root, "Dust", mDust, 3);
    burstAt(dust, 0.02f, 14); sheet(dust); box(dust, new UnityEngine.Vector3(0f, 0.6f, 0f), new UnityEngine.Vector3(6f, 0.4f, 0.1f));
    life(dust, 0.85f, 1.2f, 2.4f, 3.8f); tilt(dust, 12f);
    vel(dust, R(-13f, 13f), R(0.3f, 1.6f)); drag(dust, 0.12f);
    sizeOL(dust, ease(0.55f, 1.35f)); colorOL(dust, grad(white, white, 0.05f, 0.55f));

    var spike = make(root, "SpikeSwirl", mSpike, 4);
    burstAt(spike, 0f, 1); local(spike); flipbook(spike, 2, 11);
    life(spike, 0.75f, 0.75f, 1f, 1f); size2D(spike, 12f, 12f, 6f, 6f);
    spike.GetComponent<UnityEngine.ParticleSystemRenderer>().pivot = new UnityEngine.Vector3(0f, 0.3f, 0f);
    colorOL(spike, grad(white, white, 0f, 0.8f));

    var rocks = make(root, "Rocks", mRock, 5);
    burstAt(rocks, 0f, 12); sheet(rocks); coneUp(rocks, 58f, 2f);
    life(rocks, 1.1f, 1.45f, 0.8f, 1.4f); spin(rocks, -420f, 420f);
    var rkm = rocks.main; rkm.startSpeed = R(9f, 15f); rkm.gravityModifier = 3f;
    bounce(rocks, plane); colorOL(rocks, grad(white, white, 0f, 0.8f));

    var sparkle = make(root, "Sparkles", mSparkle, 6);
    burstAt(sparkle, 0f, 10); sheet(sparkle); coneUp(sparkle, 60f, 1.5f);
    life(sparkle, 0.45f, 0.75f, 0.25f, 0.45f);
    var spm = sparkle.main; spm.startSpeed = R(10f, 17f); spm.gravityModifier = 1.5f; spm.startColor = paleLime;
    drag(sparkle, 0.1f); colorOL(sparkle, grad(white, lime, 0f, 0.6f));
});

UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "bossnam_slam_v3.txt"), log.ToString());
return log.ToString();
