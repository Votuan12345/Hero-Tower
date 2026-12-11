// Shadow Prince — hiệu ứng bí ngô NỔ (thay eff_vet_no). Texture Codex trong Texture/VFX/Hero/ShadowPrince/ (BRIEF_pumpkin_burst.md).
// Gốc prefab = chân quái (anchor của Shadow_PumpkinDrop), đất y = 0. Vị trí/kích thước lấy theo bounds thật của bí ngô Spine lúc nằm đất.
// Lớp: lửa phụt (flipbook 4×4) + chớp lõi, mảnh vỏ (mắt / miệng / cuống + mảnh vụn, nảy đất), hạt + ruột, vòng sóng đất, vết cháy, khói tím, tia lửa.
// SAU KHI chạy script này phải chạy tiếp shadow_pumpkin_smoke_restore.cs (khói v2, thay lớp Smoke texture cũ).
// Chạy lại an toàn: dựng lại prefab Shadow_PumpkinBurst (giữ GUID) + gán vào Shadow_PumpkinDrop (explosionPrefab, explosionLifetime).
var log = new System.Text.StringBuilder();
var texDir = "Assets/_Game/Texture/VFX/Hero/ShadowPrince/";
var matDir = "Assets/_Game/Materials/Particle/ShadowPrince/";
var vfxDir = "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/";
var dropPath = vfxDir + "Shadow_PumpkinDrop.prefab";
var burstPath = vfxDir + "Shadow_PumpkinBurst.prefab";
var shader = UnityEngine.Shader.Find("HeroTower/VFX/Particle Blend");
UnityEditor.AssetDatabase.Refresh();
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/_Game/Materials/Particle/ShadowPrince"))
    UnityEditor.AssetDatabase.CreateFolder("Assets/_Game/Materials/Particle", "ShadowPrince");

var texNames = new[] { "pumpkin_burst_fire_4x4", "pumpkin_shards_4x2", "pumpkin_seeds_pulp_2x2", "pumpkin_smoke_2x2", "pumpkin_ground_ring", "pumpkin_scorch" };
foreach (var n in texNames)
{
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texDir + n + ".png");
    bool big = n == "pumpkin_burst_fire_4x4" || n == "pumpkin_shards_4x2";
    imp.textureType = UnityEditor.TextureImporterType.Default;
    imp.alphaIsTransparency = true;
    imp.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    imp.mipmapEnabled = false;
    imp.maxTextureSize = big ? 1024 : 512;
    var android = imp.GetPlatformTextureSettings("Android");
    android.overridden = true; android.maxTextureSize = imp.maxTextureSize;
    android.format = big ? UnityEditor.TextureImporterFormat.ASTC_6x6 : UnityEditor.TextureImporterFormat.ASTC_6x6;
    imp.SetPlatformTextureSettings(android);
    var ios = imp.GetPlatformTextureSettings("iPhone");
    ios.overridden = true; ios.maxTextureSize = imp.maxTextureSize; ios.format = UnityEditor.TextureImporterFormat.ASTC_6x6;
    imp.SetPlatformTextureSettings(ios);
    imp.SaveAndReimport();
}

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
var mFire = mat("pumpkin_burst_fire_4x4");
var mShard = mat("pumpkin_shards_4x2");
var mSeed = mat("pumpkin_seeds_pulp_2x2");
var mSmoke = mat("pumpkin_smoke_2x2");
var mRing = mat("pumpkin_ground_ring");
var mScorch = mat("pumpkin_scorch");
var mSparkle = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Assets/_Game/Materials/Particle/Pet/M_Frost_Sparkle.mat");
UnityEditor.AssetDatabase.SaveAssets();

// ---- Đo bí ngô nằm đất (local của Shadow_PumpkinDrop) ----
float cy, pw, ph, pBottom;
{
    var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    var drop = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dropPath), scene);
    var sa = drop.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(true);
    sa.Initialize(true);
    sa.transform.localPosition = UnityEngine.Vector3.zero;
    var te = sa.AnimationState.SetAnimation(0, "idle_bingo", true); te.TimeScale = 0f;
    sa.Update(0f); sa.LateUpdate();
    // Chỉ đo attachment bí ngô (mesh Spine còn chứa các slot ẩn alpha 0 nên bounds renderer bị phình).
    var slot = sa.Skeleton.FindSlot("snake_head");
    float[] verts;
    if (slot.Attachment is Spine.RegionAttachment ra) { verts = new float[8]; ra.ComputeWorldVertices(slot, verts, 0); }
    else { var va = (Spine.VertexAttachment)slot.Attachment; verts = new float[va.WorldVerticesLength]; va.ComputeWorldVertices(slot, 0, va.WorldVerticesLength, verts, 0, 2); }
    var b = new UnityEngine.Bounds(sa.transform.TransformPoint(verts[0], verts[1], 0f), UnityEngine.Vector3.zero);
    for (int i = 2; i < verts.Length; i += 2) b.Encapsulate(sa.transform.TransformPoint(verts[i], verts[i + 1], 0f));
    cy = b.center.y; pw = b.size.x; ph = b.size.y; pBottom = b.min.y;
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
}
var cx = 0f;
log.AppendLine($"pumpkin bounds: centerY {cy:0.00} size {pw:0.00}x{ph:0.00} bottom {pBottom:0.00}");
var P = pw / 6f; // hệ số kích thước: các số dưới thiết kế cho bí ngô rộng 6 đơn vị
var SP = 1f; // hệ số tốc độ văng (tách khỏi P: nhân theo P thì mảnh bay vọt khỏi màn hình)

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
UnityEngine.Color gold = new UnityEngine.Color(1f, 0.78f, 0.3f, 1f);
UnityEngine.Color violet = new UnityEngine.Color(0.75f, 0.35f, 1f, 1f);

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
    main.stopAction = UnityEngine.ParticleSystemStopAction.None;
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
// Sheet cố định: mỗi particle lấy 1 ô ngẫu nhiên trong [first, last].
System.Action<UnityEngine.ParticleSystem, int, int, int, int> tiles = (ps, nx, ny, first, last) =>
{
    var t = ps.textureSheetAnimation; t.enabled = true; t.numTilesX = nx; t.numTilesY = ny;
    t.animation = UnityEngine.ParticleSystemAnimationType.WholeSheet;
    t.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
    t.startFrame = first == last ? new UnityEngine.ParticleSystem.MinMaxCurve(first) : new UnityEngine.ParticleSystem.MinMaxCurve(first, last + 0.999f);
    t.cycleCount = 1;
};
System.Action<UnityEngine.ParticleSystem, int, int, UnityEngine.AnimationCurve> flipbook = (ps, first, last, timing) =>
{
    var t = ps.textureSheetAnimation; t.enabled = true; t.numTilesX = 4; t.numTilesY = 4;
    t.animation = UnityEngine.ParticleSystemAnimationType.WholeSheet;
    var k = timing ?? UnityEngine.AnimationCurve.Linear(0f, 0f, 1f, 1f);
    var keys = k.keys;
    for (int i = 0; i < keys.Length; i++) keys[i].value = (first + keys[i].value * (last + 0.999f - first)) / 16f;
    t.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(keys));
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
System.Action<UnityEngine.ParticleSystem, UnityEngine.ParticleSystem.MinMaxGradient> colorOL = (ps, g) => { var c = ps.colorOverLifetime; c.enabled = true; c.color = g; };
System.Action<UnityEngine.ParticleSystem, UnityEngine.ParticleSystem.MinMaxCurve> sizeOL = (ps, curve) => { var s = ps.sizeOverLifetime; s.enabled = true; s.size = curve; };
System.Action<UnityEngine.ParticleSystem, float, float> spin = (ps, degMin, degMax) =>
{
    var m = ps.main; m.startRotation = R(0f, UnityEngine.Mathf.PI * 2f);
    var r = ps.rotationOverLifetime; r.enabled = true; r.z = R(degMin * UnityEngine.Mathf.Deg2Rad, degMax * UnityEngine.Mathf.Deg2Rad);
};
System.Action<UnityEngine.ParticleSystem, float> tilt = (ps, deg) => { var m = ps.main; m.startRotation = R(-deg * UnityEngine.Mathf.Deg2Rad, deg * UnityEngine.Mathf.Deg2Rad); };
System.Action<UnityEngine.ParticleSystem, UnityEngine.ParticleSystem.MinMaxCurve, UnityEngine.ParticleSystem.MinMaxCurve> vel = (ps, x, y) =>
{
    var v = ps.velocityOverLifetime; v.enabled = true; v.space = UnityEngine.ParticleSystemSimulationSpace.Local;
    v.x = x; v.y = y; v.z = x.mode == UnityEngine.ParticleSystemCurveMode.TwoConstants ? new UnityEngine.ParticleSystem.MinMaxCurve(0f, 0f) : new UnityEngine.ParticleSystem.MinMaxCurve(0f); // x/y/z phải cùng mode
};
System.Action<UnityEngine.ParticleSystem, float> drag = (ps, d) =>
{
    var l = ps.limitVelocityOverLifetime; l.enabled = true; l.drag = d; l.multiplyDragByParticleSize = false; l.multiplyDragByParticleVelocity = true; l.limit = 100f;
};
System.Action<UnityEngine.ParticleSystem, UnityEngine.Transform> bounce = (ps, plane) =>
{
    var c = ps.collision; c.enabled = true; c.type = UnityEngine.ParticleSystemCollisionType.Planes;
    c.AddPlane(plane); c.bounce = R(0.25f, 0.4f); c.dampen = R(0.4f, 0.55f); c.lifetimeLoss = 0f; c.radiusScale = 0.35f;
};
System.Action<UnityEngine.ParticleSystem> local = ps => { var m = ps.main; m.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local; };

var guidBefore = UnityEditor.AssetDatabase.AssetPathToGUID(burstPath);
{
    var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    var root = new UnityEngine.GameObject("Shadow_PumpkinBurst");
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
    var t = root.transform;
    var plane = new UnityEngine.GameObject("GroundPlane").transform; plane.SetParent(t, false);
    var center = new UnityEngine.Vector3(cx, cy, 0f);

    // Vết cháy + vòng sóng dưới đất (sau quái / mảnh).
    var scorch = make(t, "Scorch", mScorch, 40);
    burstAt(scorch, 0.02f, 1); local(scorch); scorch.transform.localPosition = new UnityEngine.Vector3(0f, 0.05f, 0f);
    life(scorch, 1.4f, 1.4f, 1f, 1f); size2D(scorch, 4.6f * P, 4.6f * P, 2.3f * P, 2.3f * P);
    sizeOL(scorch, popOut(0.5f, 1f)); colorOL(scorch, grad(white, white, 0.04f, 0.55f));

    var ring = make(t, "GroundRing", mRing, 41);
    burstAt(ring, 0.04f, 1); local(ring); ring.transform.localPosition = new UnityEngine.Vector3(0f, 0.1f, 0f);
    life(ring, 0.42f, 0.42f, 1f, 1f); size2D(ring, 7.5f * P, 7.5f * P, 3.75f * P, 3.75f * P);
    sizeOL(ring, popOut(0.3f, 1.25f)); colorOL(ring, grad(white, white, 0f, 0.35f));

    // Chớp lõi: 2 khung đầu flipbook, to, rất nhanh.
    var flash = make(t, "CoreFlash", mFire, 52);
    burstAt(flash, 0f, 1); local(flash); flash.transform.localPosition = center;
    life(flash, 0.12f, 0.12f, 7f * P, 7f * P); flipbook(flash, 0, 1, null);
    sizeOL(flash, ease(0.7f, 1.2f)); colorOL(flash, grad(white, white, 0f, 0.4f));

    // Lửa phụt từ trong bí ngô: khung 2→15, nhanh đầu, chậm cuối.
    var fire = make(t, "FireBurst", mFire, 53);
    burstAt(fire, 0.02f, 1); local(fire); fire.transform.localPosition = center + new UnityEngine.Vector3(0f, 0.6f * P, 0f);
    life(fire, 0.7f, 0.7f, 7.6f * P, 7.6f * P);
    flipbook(fire, 2, 15, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0f, 0f, 2.2f), new UnityEngine.Keyframe(1f, 1f, 0.6f, 0f)));
    sizeOL(fire, ease(0.85f, 1.1f)); colorOL(fire, grad(white, white, 0f, 0.85f));

    // Mảnh lớn: mắt (trái), miệng (phải), cuống (thẳng lên). Mỗi mảnh 1 hệ để chắc chắn xuất hiện đủ.
    // Hướng bay = vector (vx, vy) qua cone hẹp; tốc độ = độ dài vector. Dùng startSpeed (không dùng velocityOverLifetime) để nảy đất đúng.
    System.Action<string, int, float, float, float> bigShard = (name, frame, vx, vy, size) =>
    {
        var ps = make(t, name, mShard, 56);
        burstAt(ps, 0f, 1); tiles(ps, 4, 2, frame, frame);
        ps.transform.localPosition = center;
        var dir = new UnityEngine.Vector3(vx, vy, 0f);
        var s = ps.shape; s.enabled = true; s.shapeType = UnityEngine.ParticleSystemShapeType.Cone; s.angle = 8f; s.radius = 0.05f;
        s.rotation = UnityEngine.Quaternion.FromToRotation(UnityEngine.Vector3.forward, dir.normalized).eulerAngles;
        life(ps, 1.15f, 1.3f, size * P, size * P);
        var m = ps.main; m.gravityModifier = 2.6f; m.startRotation = R(-0.3f, 0.3f);
        m.startSpeed = R(0.9f * dir.magnitude * SP, 1.1f * dir.magnitude * SP);
        var r = ps.rotationOverLifetime; r.enabled = true; r.z = R(-300f * UnityEngine.Mathf.Deg2Rad, 300f * UnityEngine.Mathf.Deg2Rad);
        bounce(ps, plane);
        sizeOL(ps, popOut(0.8f, 1f)); colorOL(ps, grad(white, white, 0f, 0.8f));
    };
    bigShard("ShardEye", 0, -6.5f, 10f, 2.4f);
    bigShard("ShardMouth", 1, 6.5f, 9f, 2.4f);
    bigShard("ShardStem", 2, -0.5f, 14f, 2f);
    bigShard("ShardTop", 3, 3.2f, 12f, 2f);

    var chunks = make(t, "ShardChunks", mShard, 55);
    burstAt(chunks, 0f, 9); tiles(chunks, 4, 2, 4, 7);
    var cs = chunks.shape; cs.enabled = true; cs.shapeType = UnityEngine.ParticleSystemShapeType.Circle; cs.radius = 1.3f * P; cs.radiusThickness = 0.3f; cs.arc = 180f; cs.rotation = UnityEngine.Vector3.zero;
    chunks.transform.localPosition = center;
    life(chunks, 1f, 1.3f, 0.8f * P, 1.5f * P); spin(chunks, -540f, 540f);
    var chm = chunks.main; chm.startSpeed = R(8f * SP, 12f * SP); chm.gravityModifier = 3f;
    bounce(chunks, plane); colorOL(chunks, grad(white, white, 0f, 0.8f));

    var seeds = make(t, "SeedsPulp", mSeed, 57);
    burstAt(seeds, 0.01f, 16); tiles(seeds, 2, 2, 0, 3);
    var ss = seeds.shape; ss.enabled = true; ss.shapeType = UnityEngine.ParticleSystemShapeType.Circle; ss.radius = 0.9f * P; ss.radiusThickness = 0.5f; ss.arc = 360f; ss.rotation = UnityEngine.Vector3.zero;
    seeds.transform.localPosition = center;
    life(seeds, 0.8f, 1.1f, 0.4f * P, 0.75f * P); spin(seeds, -720f, 720f);
    var sdm = seeds.main; sdm.startSpeed = R(6f * SP, 11f * SP); sdm.gravityModifier = 2.6f;
    bounce(seeds, plane); colorOL(seeds, grad(white, white, 0f, 0.75f));

    var sparks = make(t, "Embers", mSparkle, 58);
    burstAt(sparks, 0f, 14); tiles(sparks, 2, 2, 0, 3);
    var sps = sparks.shape; sps.enabled = true; sps.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sps.radius = 0.8f * P; sps.radiusThickness = 0.5f; sps.arc = 360f; sps.rotation = UnityEngine.Vector3.zero;
    sparks.transform.localPosition = center;
    life(sparks, 0.4f, 0.7f, 0.25f * P, 0.5f * P);
    var spm = sparks.main; spm.startSpeed = R(9f * SP, 15f * SP); spm.gravityModifier = 1.2f; spm.startColor = gold;
    drag(sparks, 0.12f); colorOL(sparks, grad(white, violet, 0f, 0.55f));

    var smoke = make(t, "Smoke", mSmoke, 50);
    burstAt(smoke, 0.1f, 7); tiles(smoke, 2, 2, 0, 3);
    box(smoke, new UnityEngine.Vector3(0f, -0.4f * ph, 0f), new UnityEngine.Vector3(0.8f * pw, 0.3f * ph, 0.1f));
    smoke.transform.localPosition = center;
    life(smoke, 0.8f, 1.1f, 2.2f * P, 3.4f * P); tilt(smoke, 15f);
    vel(smoke, R(-2.5f * SP, 2.5f * SP), R(1.5f * SP, 3f * SP)); drag(smoke, 0.08f);
    sizeOL(smoke, ease(0.55f, 1.35f)); colorOL(smoke, grad(white, white, 0.08f, 0.45f));

    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, burstPath);
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
}
log.AppendLine("built " + burstPath + " guid " + guidBefore + " -> " + UnityEditor.AssetDatabase.AssetPathToGUID(burstPath));

// ---- Gán vào Shadow_PumpkinDrop ----
{
    var contents = UnityEditor.PrefabUtility.LoadPrefabContents(dropPath);
    var view = contents.GetComponent<HeroTower.Hero.PumpkinDropView>();
    var so = new UnityEditor.SerializedObject(view);
    so.FindProperty("explosionPrefab").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(burstPath);
    so.FindProperty("explosionScale").vector3Value = UnityEngine.Vector3.one;
    so.FindProperty("explosionLifetime").floatValue = 1.6f;
    so.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(contents, dropPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(contents);
    log.AppendLine("Shadow_PumpkinDrop.explosionPrefab = Shadow_PumpkinBurst, lifetime 1.6");
}
UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(@"C:/Users/VoTuan/AppData/Local/Temp/claude/s/375208197309/scratchpad/pumpkin_burst_build.txt", log.ToString());
return log.ToString();
