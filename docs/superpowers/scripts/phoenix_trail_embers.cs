// Phoenix_Trail: bỏ lông vũ; dải lửa mềm (texture ribbon của Reaper, Ribbon mode) + lưỡi lửa + đốm lửa to; bám bone đuôi qua PetDataSO.trailBone. Idempotent.
// Rate over Distance (hạt/unit) chiếm phần lớn số hạt vì pet bay 8–16 u/s — giảm số hạt phải giảm cả nó.
// Kích thước trong prefab = kích thước mong muốn trên màn hình / visualScale (1.3), vì PetVfx.Scale nhân root.
const string trailPath = "Assets/_Game/Prefabs/Pet/Vfx/Phoenix_Trail.prefab";
const string reaperPath = "Assets/_Game/Prefabs/Pet/Vfx/Reaper_Trail.prefab";
const string matDir = "Assets/_Game/Materials/Particle/Pet/";
var log = new System.Text.StringBuilder();

System.Func<string, UnityEngine.Color> hex = h => { UnityEngine.ColorUtility.TryParseHtmlString(h, out var c); return c; };
System.Func<string[], float[], float[], float[], UnityEngine.Gradient> grad = (cols, ct, alphas, at) =>
{
    var g = new UnityEngine.Gradient();
    var ck = new UnityEngine.GradientColorKey[cols.Length];
    for (int i = 0; i < cols.Length; i++) ck[i] = new UnityEngine.GradientColorKey(hex(cols[i]), ct[i]);
    var ak = new UnityEngine.GradientAlphaKey[alphas.Length];
    for (int i = 0; i < alphas.Length; i++) ak[i] = new UnityEngine.GradientAlphaKey(alphas[i], at[i]);
    g.SetKeys(ck, ak);
    return g;
};
System.Func<float, float, float, UnityEngine.AnimationCurve> shrink = (a, mid, b) =>
    new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, a), new UnityEngine.Keyframe(0.4f, mid), new UnityEngine.Keyframe(1f, b));

// Lõi ribbon: copy M_Frost_Streak (glow1, additive) sang alpha blend luma để không chói / bạc màu.
var corePath = matDir + "M_Phoenix_RibbonCore.mat";
var coreMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(corePath);
if (coreMat == null)
{
    UnityEditor.AssetDatabase.CopyAsset(matDir + "M_Frost_Streak.mat", corePath);
    coreMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(corePath);
}
coreMat.SetFloat("_UseLumaAlpha", 1f);
coreMat.EnableKeyword("_LUMAALPHA_ON");
coreMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
coreMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
UnityEditor.EditorUtility.SetDirty(coreMat);
// Texture xám (viền đậm) × màu lửa dễ ra màu ô-liu trên nền sáng → bản sao riêng cho Phoenix, tăng Emission. Không đụng mat của Dragon/Reaper/Frost.
System.Func<string, string, float, UnityEngine.Material> phoenixMat = (source, name, emission) =>
{
    var path = matDir + name + ".mat";
    var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (mat == null)
    {
        UnityEditor.AssetDatabase.CopyAsset(matDir + source + ".mat", path);
        mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    }
    mat.SetFloat("_Emission", emission);
    UnityEditor.EditorUtility.SetDirty(mat);
    UnityEditor.AssetDatabase.SaveAssetIfDirty(mat);
    return mat;
};
var ribbonMat = phoenixMat("M_Reaper_SoulRibbon", "M_Phoenix_FireRibbon", 1.5f);
var sparkleMat = phoenixMat("M_Frost_Sparkle", "M_Phoenix_Spark", 1.2f);
var flameMat = phoenixMat("M_Dragon_Flame", "M_Phoenix_Flame", 1.6f);
var emberMat = phoenixMat("M_Dragon_Ember", "M_Phoenix_Ember", 1.6f);

var root = UnityEditor.PrefabUtility.LoadPrefabContents(trailPath);
var reaper = UnityEditor.PrefabUtility.LoadPrefabContents(reaperPath);
try
{
    System.Func<string, UnityEngine.Transform, UnityEngine.ParticleSystem> ensure = (name, source) =>
    {
        var t = root.transform.Find(name);
        if (t == null)
        {
            var go = UnityEngine.Object.Instantiate(source.gameObject, root.transform);
            go.name = name;
            t = go.transform;
            log.Append("+" + name + " ");
        }
        t.localPosition = UnityEngine.Vector3.zero;
        t.localRotation = UnityEngine.Quaternion.identity;
        t.localScale = UnityEngine.Vector3.one;
        return t.GetComponent<UnityEngine.ParticleSystem>();
    };

    var feathers = root.transform.Find("Feathers");
    if (feathers != null) { UnityEngine.Object.DestroyImmediate(feathers.gameObject); log.Append("-Feathers "); }

    var ribbonFire = ensure("RibbonFire", reaper.transform.Find("SoulRibbonDark"));
    var ribbonCore = ensure("RibbonCore", reaper.transform.Find("SoulRibbonLight"));
    var flames = root.transform.Find("Flames").GetComponent<UnityEngine.ParticleSystem>();
    var embers = root.transform.Find("Embers").GetComponent<UnityEngine.ParticleSystem>();
    var sparks = ensure("Sparks", embers.transform);

    System.Action<UnityEngine.ParticleSystem, float, float, float, float, float, float, float, int, float, int> common =
        (ps, lifeMin, lifeMax, sizeMin, sizeMax, speedMin, speedMax, gravity, rateTime, rateDistance, order) =>
    {
        var m = ps.main;
        m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(speedMin, speedMax);
        m.gravityModifier = gravity;
        m.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
        m.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
        m.startColor = UnityEngine.Color.white;
        m.maxParticles = 120;
        m.playOnAwake = true;
        m.loop = true;
        var e = ps.emission;
        e.rateOverTime = rateTime;
        e.rateOverDistance = rateDistance;
        ps.GetComponent<UnityEngine.ParticleSystemRenderer>().sortingOrder = order;
    };
    System.Action<UnityEngine.ParticleSystem, float> shape = (ps, radius) =>
    {
        var s = ps.shape;
        s.enabled = true;
        s.shapeType = UnityEngine.ParticleSystemShapeType.Circle;
        s.radius = radius;
        s.rotation = UnityEngine.Vector3.zero;
    };
    System.Action<UnityEngine.ParticleSystem, float, float> noise = (ps, strength, freq) =>
    {
        var n = ps.noise;
        n.enabled = strength > 0f;
        n.strength = strength;
        n.frequency = freq;
        n.scrollSpeed = 0.6f;
        n.damping = true;
    };
    System.Action<UnityEngine.ParticleSystem, UnityEngine.Gradient> col = (ps, g) =>
    {
        var c = ps.colorOverLifetime;
        c.enabled = true;
        c.color = g;
    };
    System.Action<UnityEngine.ParticleSystem, UnityEngine.AnimationCurve> sol = (ps, curve) =>
    {
        var s = ps.sizeOverLifetime;
        s.enabled = true;
        s.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, curve);
    };

    // 1. Dải lửa mềm (texture reaper_soulribbon tô cam → đỏ): Ribbon mode nối các hạt thành 1 dải liền theo đường bay,
    //    uốn theo đuôi lắc; đầu dải rộng ≈ 1.8 trên màn hình, thon dần nhờ sizeOverLifetime.
    common(ribbonFire, 0.55f, 0.55f, 1.4f, 1.4f, 0.1f, 0.3f, -0.1f, 15, 5f, -4);
    shape(ribbonFire, 0.05f);
    noise(ribbonFire, 0.35f, 0.8f);
    col(ribbonFire, grad(new[] { "#FFFFFF", "#FFFFFF" }, new[] { 0f, 1f }, new[] { 1f, 1f, 0f }, new[] { 0f, 0.55f, 1f }));
    sol(ribbonFire, shrink(1f, 0.7f, 0.15f));
    {
        var t = ribbonFire.trails;
        t.enabled = true;
        t.mode = UnityEngine.ParticleSystemTrailMode.Ribbon;
        t.ribbonCount = 1;
        t.sizeAffectsWidth = true;
        t.widthOverTrail = 1f;
        t.textureMode = UnityEngine.ParticleSystemTrailTextureMode.Stretch;
        t.inheritParticleColor = true;
        t.colorOverTrail = grad(new[] { "#FFA030", "#FF6A1E", "#FF3A1A" }, new[] { 0f, 0.4f, 1f },
                                new[] { 1f, 1f }, new[] { 0f, 1f });
        var r = ribbonFire.GetComponent<UnityEngine.ParticleSystemRenderer>();
        r.renderMode = UnityEngine.ParticleSystemRenderMode.None;
        r.trailMaterial = ribbonMat;
    }

    // 2. Lõi sáng của dải lửa: vàng nhạt, mảnh.
    common(ribbonCore, 0.3f, 0.3f, 0.55f, 0.55f, 0.1f, 0.3f, -0.1f, 15, 5f, -3);
    shape(ribbonCore, 0.05f);
    noise(ribbonCore, 0.35f, 0.8f);
    col(ribbonCore, grad(new[] { "#FFFFFF", "#FFFFFF" }, new[] { 0f, 1f }, new[] { 1f, 0.9f, 0f }, new[] { 0f, 0.5f, 1f }));
    sol(ribbonCore, shrink(1f, 0.6f, 0.1f));
    {
        var t = ribbonCore.trails;
        t.enabled = true;
        t.mode = UnityEngine.ParticleSystemTrailMode.Ribbon;
        t.ribbonCount = 1;
        t.sizeAffectsWidth = true;
        t.widthOverTrail = 1f;
        t.textureMode = UnityEngine.ParticleSystemTrailTextureMode.Stretch;
        t.inheritParticleColor = true;
        t.colorOverTrail = grad(new[] { "#FFF8D0", "#FFE070" }, new[] { 0f, 1f },
                                new[] { 1f, 1f }, new[] { 0f, 1f });
        var r = ribbonCore.GetComponent<UnityEngine.ParticleSystemRenderer>();
        r.renderMode = UnityEngine.ParticleSystemRenderMode.None;
        r.trailMaterial = coreMat;
    }

    // 3. Lưỡi lửa ở gốc vệt: ≈ 1.4–1.8 trên màn hình, co dần.
    common(flames, 0.3f, 0.42f, 1.1f, 1.4f, 0.4f, 0.9f, -0.25f, 4, 0.3f, -2);
    shape(flames, 0.3f);
    noise(flames, 0f, 1f);
    col(flames, grad(new[] { "#FFE070", "#FF8A26", "#FF4A1E" }, new[] { 0f, 0.35f, 1f },
                     new[] { 0f, 1f, 0.9f, 0f }, new[] { 0f, 0.1f, 0.5f, 1f }));
    sol(flames, shrink(1f, 0.75f, 0.3f));
    flames.GetComponent<UnityEngine.ParticleSystemRenderer>().renderMode = UnityEngine.ParticleSystemRenderMode.Billboard;
    flames.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = flameMat;

    // 4. Đốm lửa chính (sparkle 4 cánh): ≈ 1.0–1.4 trên màn hình, bật to rồi co, xoay nhẹ, bay lơ lửng.
    common(sparks, 0.55f, 0.75f, 0.8f, 1.1f, 0.5f, 1.2f, -0.2f, 4, 0.4f, 1);
    shape(sparks, 0.4f);
    noise(sparks, 0.6f, 0.8f);
    {
        var m = sparks.main;
        m.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
        var rot = sparks.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-2f, 2f);
        var tsa = sparks.textureSheetAnimation;
        tsa.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 0.9999f);
    }
    col(sparks, grad(new[] { "#FFF8C8", "#FFD24A", "#FF8A26" }, new[] { 0f, 0.35f, 1f },
                     new[] { 0f, 1f, 1f, 0f }, new[] { 0f, 0.06f, 0.7f, 1f }));
    sol(sparks, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0.5f), new UnityEngine.Keyframe(0.12f, 1f),
                                               new UnityEngine.Keyframe(0.6f, 0.85f), new UnityEngine.Keyframe(1f, 0.3f)));
    sparks.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = sparkleMat;

    // 5. Tàn lửa nhỏ (3 khung tròn của dragon_ember, bỏ khung sao): ≈ 0.45–0.65 trên màn hình.
    common(embers, 0.6f, 0.9f, 0.35f, 0.5f, 0.6f, 1.4f, -0.3f, 4, 0.4f, -1);
    shape(embers, 0.45f);
    noise(embers, 0.5f, 1.2f);
    {
        var tsa = embers.textureSheetAnimation;
        tsa.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 0.7499f);
    }
    col(embers, grad(new[] { "#FFD050", "#FF7A22", "#FF3A1A" }, new[] { 0f, 0.5f, 1f },
                     new[] { 0f, 1f, 1f, 0f }, new[] { 0f, 0.1f, 0.6f, 1f }));
    sol(embers, shrink(1f, 0.8f, 0.2f));
    embers.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = emberMat;

    // Thứ tự con = thứ tự đọc trong Inspector.
    string[] order = { "RibbonFire", "RibbonCore", "Flames", "Embers", "Sparks" };
    for (int i = 0; i < order.Length; i++) root.transform.Find(order[i]).SetSiblingIndex(i);

    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, trailPath);
}
finally
{
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    UnityEditor.PrefabUtility.UnloadPrefabContents(reaper);
}

// Bám bone đuôi; trailOffset giữ làm dự phòng (giữa đuôi, mặt phải).
var data = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/_Game/Data/Configs/Pet/Pet_RedPhoenix.asset");
var so = new UnityEditor.SerializedObject(data);
so.FindProperty("trailBone").stringValue = "phoenix_body6";
so.FindProperty("trailOffset").vector2Value = new UnityEngine.Vector2(-1.25f, 0.55f);
so.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.AssetDatabase.SaveAssetIfDirty(data);
UnityEditor.AssetDatabase.SaveAssetIfDirty(coreMat);
return log.ToString() + "saved";
