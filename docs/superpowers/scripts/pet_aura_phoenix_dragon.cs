// Aura Phoenix = vài đốm lửa thưa quanh thân; Aura Dragon = than hồng + khói ấm quanh thân; Trail Dragon = khói ấm + than + tia lửa từ đuôi. Idempotent.
// Aura là con của visual (đã nhân visualScale 1.3, lật x); trail nhân 1.3 qua PetVfx.Scale → số trong prefab = kích thước màn hình / 1.3.
// Màu sáng ấm (không xám tối) theo yêu cầu user; Dragon đỏ cam / than hồng để khác dải lửa vàng của Phoenix.
const string vfxDir = "Assets/_Game/Prefabs/Pet/Vfx/";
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
System.Func<float[], UnityEngine.AnimationCurve> curve = kv =>
{
    var c = new UnityEngine.AnimationCurve();
    for (int i = 0; i < kv.Length; i += 2) c.AddKey(kv[i], kv[i + 1]);
    return c;
};
System.Func<string, string, float, UnityEngine.Material> copyMat = (source, name, emission) =>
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
System.Func<string, UnityEngine.Material> mat0 = name => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + name + ".mat");

var phoenixFlame = mat0("M_Phoenix_Flame");
var phoenixEmber = mat0("M_Phoenix_Ember");
var coalMat = copyMat("M_Dragon_Ember", "M_Dragon_Coal", 1.5f);
var warmSmokeMat = copyMat("M_Dragon_Smoke", "M_Dragon_WarmSmoke", 1.3f);
var sparkleMat = mat0("M_Frost_Sparkle");

// Cấu hình đầy đủ một hệ hạt: tắt mọi module phụ kế thừa từ template rồi bật lại đúng cái cần.
System.Action<UnityEngine.ParticleSystem, System.Collections.Generic.Dictionary<string, object>> setup = (ps, o) =>
{
    System.Func<string, float, float> f = (k, d) => o.ContainsKey(k) ? System.Convert.ToSingle(o[k]) : d;
    var m = ps.main;
    m.loop = true; m.playOnAwake = true; m.duration = 2f; m.prewarm = o.ContainsKey("prewarm");
    m.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(f("lifeMin", 1f), f("lifeMax", 1f));
    m.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(f("speedMin", 0f), f("speedMax", 0f));
    if (o.ContainsKey("sizeX"))
    {
        m.startSize3D = true;
        m.startSizeX = f("sizeX", 1f); m.startSizeY = f("sizeY", 1f); m.startSizeZ = 1f;
    }
    else
    {
        m.startSize3D = false;
        m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(f("sizeMin", 1f), f("sizeMax", 1f));
    }
    m.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(f("rotMin", 0f), f("rotMax", 0f));
    m.startColor = UnityEngine.Color.white;
    m.gravityModifier = f("gravity", 0f);
    m.simulationSpace = o.ContainsKey("world") ? UnityEngine.ParticleSystemSimulationSpace.World : UnityEngine.ParticleSystemSimulationSpace.Local;
    m.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    m.maxParticles = (int)f("max", 60);

    var e = ps.emission;
    e.enabled = true;
    e.rateOverTime = f("rate", 0f);
    e.rateOverDistance = f("rateD", 0f);
    e.SetBursts(new UnityEngine.ParticleSystem.Burst[0]);

    var s = ps.shape;
    s.enabled = o.ContainsKey("radius");
    if (s.enabled)
    {
        s.shapeType = UnityEngine.ParticleSystemShapeType.Circle;
        s.radius = f("radius", 1f);
        s.radiusThickness = f("thickness", 1f);
        s.arc = 360f;
        s.arcMode = o.ContainsKey("arcSpeed") ? UnityEngine.ParticleSystemShapeMultiModeValue.Loop : UnityEngine.ParticleSystemShapeMultiModeValue.Random;
        s.arcSpeed = f("arcSpeed", 1f);
        s.position = new UnityEngine.Vector3(0f, f("shapeY", 0f), 0f);
        s.rotation = UnityEngine.Vector3.zero;
        s.scale = new UnityEngine.Vector3(1f, f("squash", 1f), 1f);
    }

    var vel = ps.velocityOverLifetime; vel.enabled = false;
    var lim = ps.limitVelocityOverLifetime; lim.enabled = false;
    var inh = ps.inheritVelocity; inh.enabled = false;
    var force = ps.forceOverLifetime; force.enabled = false;
    var cbs = ps.colorBySpeed; cbs.enabled = false;
    var sbs = ps.sizeBySpeed; sbs.enabled = false;
    var rbs = ps.rotationBySpeed; rbs.enabled = false;
    var ext = ps.externalForces; ext.enabled = false;
    var col = ps.collision; col.enabled = false;
    var trg = ps.trigger; trg.enabled = false;
    var sub = ps.subEmitters; sub.enabled = false;
    var lights = ps.lights; lights.enabled = false;
    var trails = ps.trails; trails.enabled = false;

    var n = ps.noise;
    n.enabled = o.ContainsKey("noise");
    if (n.enabled) { n.strength = f("noise", 0f); n.frequency = f("noiseFreq", 0.6f); n.scrollSpeed = 0.4f; n.damping = true; }

    var rot = ps.rotationOverLifetime;
    rot.enabled = o.ContainsKey("spin");
    if (rot.enabled) rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-f("spin", 0f), f("spin", 0f));

    var c = ps.colorOverLifetime; c.enabled = true; c.color = (UnityEngine.Gradient)o["color"];
    var sl = ps.sizeOverLifetime; sl.enabled = true; sl.separateAxes = false; sl.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, (UnityEngine.AnimationCurve)o["size"]);

    var tsa = ps.textureSheetAnimation;
    tsa.enabled = o.ContainsKey("frames");
    if (tsa.enabled)
    {
        tsa.mode = UnityEngine.ParticleSystemAnimationMode.Grid;
        tsa.numTilesX = 2; tsa.numTilesY = 2;
        tsa.animation = UnityEngine.ParticleSystemAnimationType.WholeSheet;
        tsa.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
        tsa.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f, f("frames", 0.9999f));
        tsa.cycleCount = 1;
    }

    var r = ps.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.renderMode = UnityEngine.ParticleSystemRenderMode.Billboard;
    r.sharedMaterial = (UnityEngine.Material)o["mat"];
    r.trailMaterial = null;
    r.sortingOrder = (int)f("order", 0);
    ps.transform.localPosition = UnityEngine.Vector3.zero;
    ps.transform.localRotation = UnityEngine.Quaternion.identity;
    ps.transform.localScale = UnityEngine.Vector3.one;
};

// Dựng lại một prefab VFX: giữ root (GUID/fileID mà PetDataSO tham chiếu), mỗi lớp clone từ hệ hạt có sẵn, xoá lớp thừa.
System.Action<string, System.Collections.Generic.List<(string name, System.Collections.Generic.Dictionary<string, object> opts)>> rebuild = (prefabName, layers) =>
{
    var path = vfxDir + prefabName + ".prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    try
    {
        var template = root.GetComponentInChildren<UnityEngine.ParticleSystem>(true);
        var keep = new System.Collections.Generic.HashSet<string>();
        foreach (var layer in layers)
        {
            keep.Add(layer.name);
            var t = root.transform.Find(layer.name);
            if (t == null)
            {
                var go = UnityEngine.Object.Instantiate(template.gameObject, root.transform);
                go.name = layer.name;
                t = go.transform;
            }
            setup(t.GetComponent<UnityEngine.ParticleSystem>(), layer.opts);
        }
        var removed = new System.Collections.Generic.List<string>();
        for (int i = root.transform.childCount - 1; i >= 0; i--)
        {
            var child = root.transform.GetChild(i);
            if (keep.Contains(child.name)) continue;
            removed.Add(child.name);
            UnityEngine.Object.DestroyImmediate(child.gameObject);
        }
        for (int i = 0; i < layers.Count; i++) root.transform.Find(layers[i].name).SetSiblingIndex(i);
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
        log.Append(prefabName + " [-" + string.Join(",", removed) + "] ");
    }
    finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
};
System.Func<object[], System.Collections.Generic.Dictionary<string, object>> opts = kv =>
{
    var d = new System.Collections.Generic.Dictionary<string, object>();
    for (int i = 0; i < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1];
    return d;
};

// ---------- Phoenix aura: vài đốm lửa thưa quanh thân (≈ 0.5–0.7 trên màn hình, 3–4 đốm cùng lúc) ----------
// Vòng lửa dưới chân đã thử và bị bỏ (user: không ổn). Đốm nằm ngoài khung thân (r ≈ 2 trên màn hình) để không bị cánh che.
rebuild("Phoenix_Aura", new System.Collections.Generic.List<(string, System.Collections.Generic.Dictionary<string, object>)>
{
    ("BodyFlames", opts(new object[] { "mat", phoenixFlame, "lifeMin", 0.6f, "lifeMax", 0.8f, "sizeMin", 0.4f, "sizeMax", 0.55f, "gravity", -0.3f, "rate", 5f, "prewarm", true,
        "radius", 1.55f, "thickness", 0.2f, "squash", 0.85f, "noise", 0.2f, "frames", 0.9999f, "order", 1,
        "color", grad(new[] { "#FFE070", "#FF8A26", "#FF4A1E" }, new[] { 0f, 0.4f, 1f }, new[] { 0f, 1f, 1f, 0f }, new[] { 0f, 0.15f, 0.6f, 1f }),
        "size", curve(new[] { 0f, 0.4f, 0.25f, 1f, 1f, 0.3f }) })),
    ("BodyEmbers", opts(new object[] { "mat", phoenixEmber, "lifeMin", 0.8f, "lifeMax", 1.1f, "sizeMin", 0.25f, "sizeMax", 0.35f, "gravity", -0.6f, "rate", 3f, "prewarm", true,
        "radius", 1.6f, "thickness", 0.3f, "squash", 0.85f, "noise", 0.3f, "frames", 0.7499f, "order", 2,
        "color", grad(new[] { "#FFE27A", "#FF8A2A", "#FF4A1E" }, new[] { 0f, 0.5f, 1f }, new[] { 0f, 1f, 1f, 0f }, new[] { 0f, 0.1f, 0.6f, 1f }),
        "size", curve(new[] { 0f, 1f, 1f, 0.3f }) })),
});

// ---------- Dragon aura: than hồng quanh thân + khói ấm dưới bụng + tia lửa ----------
var coalColor = grad(new[] { "#FFE070", "#FF7A2A", "#F0402A" }, new[] { 0f, 0.25f, 1f }, new[] { 0f, 1f, 1f, 0f }, new[] { 0f, 0.15f, 0.7f, 1f });
rebuild("Dragon_Aura", new System.Collections.Generic.List<(string, System.Collections.Generic.Dictionary<string, object>)>
{
    ("WarmSmoke", opts(new object[] { "mat", warmSmokeMat, "lifeMin", 1.4f, "lifeMax", 1.8f, "sizeMin", 1.0f, "sizeMax", 1.3f, "speedMin", 0.3f, "speedMax", 0.5f, "gravity", -0.15f,
        "rate", 2.5f, "prewarm", true, "radius", 0.9f, "thickness", 1f, "squash", 0.5f, "shapeY", -0.6f, "rotMin", 0f, "rotMax", 6.28f, "spin", 0.4f, "frames", 0.9999f, "order", -1,
        "color", grad(new[] { "#FFB48A", "#FFD0B0" }, new[] { 0f, 1f }, new[] { 0f, 0.6f, 0f }, new[] { 0f, 0.2f, 1f }),
        "size", curve(new[] { 0f, 0.6f, 1f, 1.3f }) })),
    ("Coals", opts(new object[] { "mat", coalMat, "lifeMin", 1.2f, "lifeMax", 1.6f, "sizeMin", 0.62f, "sizeMax", 0.8f, "speedMin", 0.05f, "speedMax", 0.15f, "gravity", -0.05f,
        "rate", 3.5f, "prewarm", true, "radius", 1.5f, "thickness", 0.25f, "squash", 0.85f, "noise", 0.3f, "noiseFreq", 0.5f, "rotMin", 0f, "rotMax", 6.28f, "spin", 0.8f,
        "frames", 0.7499f, "order", 1, "color", coalColor, "size", curve(new[] { 0f, 0.6f, 0.2f, 1f, 1f, 0.8f }) })),
    ("Sparks", opts(new object[] { "mat", sparkleMat, "lifeMin", 0.6f, "lifeMax", 0.9f, "sizeMin", 0.3f, "sizeMax", 0.42f, "gravity", -0.4f, "rate", 4f, "prewarm", true,
        "radius", 1.6f, "thickness", 0.2f, "squash", 0.85f, "frames", 0.9999f, "order", 2,
        "color", grad(new[] { "#FFF0A0", "#FFA030" }, new[] { 0f, 1f }, new[] { 0f, 1f, 1f, 0f }, new[] { 0f, 0.1f, 0.6f, 1f }),
        "size", curve(new[] { 0f, 0.5f, 0.15f, 1f, 1f, 0.3f }) })),
});

// ---------- Dragon trail: phát từ đuôi (trailBone); than nặng rơi xuống, khác tàn bay lên của Phoenix ----------
rebuild("Dragon_Trail", new System.Collections.Generic.List<(string, System.Collections.Generic.Dictionary<string, object>)>
{
    ("WarmSmoke", opts(new object[] { "mat", warmSmokeMat, "world", true, "lifeMin", 0.6f, "lifeMax", 0.8f, "sizeMin", 0.8f, "sizeMax", 1.0f, "speedMin", 0.2f, "speedMax", 0.5f,
        "gravity", -0.2f, "rate", 3f, "rateD", 0.5f, "radius", 0.3f, "rotMin", 0f, "rotMax", 6.28f, "spin", 0.6f, "frames", 0.9999f, "order", -2,
        "color", grad(new[] { "#FF9A6A", "#FFC4A0" }, new[] { 0f, 1f }, new[] { 0f, 0.6f, 0f }, new[] { 0f, 0.15f, 1f }),
        "size", curve(new[] { 0f, 0.7f, 1f, 1.5f }) })),
    ("Coals", opts(new object[] { "mat", coalMat, "world", true, "lifeMin", 0.6f, "lifeMax", 0.9f, "sizeMin", 0.45f, "sizeMax", 0.6f, "speedMin", 0.4f, "speedMax", 1.0f,
        "gravity", 0.35f, "rate", 3f, "rateD", 0.35f, "radius", 0.3f, "rotMin", 0f, "rotMax", 6.28f, "spin", 1.5f, "frames", 0.7499f, "order", -1,
        "color", coalColor, "size", curve(new[] { 0f, 1f, 1f, 0.4f }) })),
    ("Sparks", opts(new object[] { "mat", sparkleMat, "world", true, "lifeMin", 0.4f, "lifeMax", 0.6f, "sizeMin", 0.3f, "sizeMax", 0.42f, "speedMin", 0.6f, "speedMax", 1.2f,
        "gravity", -0.2f, "rate", 3f, "rateD", 0.3f, "radius", 0.3f, "frames", 0.9999f, "order", 1,
        "color", grad(new[] { "#FFF0A0", "#FFA030" }, new[] { 0f, 1f }, new[] { 0f, 1f, 1f, 0f }, new[] { 0f, 0.1f, 0.6f, 1f }),
        "size", curve(new[] { 0f, 0.5f, 0.15f, 1f, 1f, 0.3f }) })),
});

// ---------- Data ----------
System.Action<string, System.Action<UnityEditor.SerializedObject>> editData = (pet, edit) =>
{
    var data = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/_Game/Data/Configs/Pet/" + pet + ".asset");
    var so = new UnityEditor.SerializedObject(data);
    edit(so);
    so.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.AssetDatabase.SaveAssetIfDirty(data);
};
// Phoenix bay cao followOffset.y = 2; aura là con của visual (scale 1.3) → mặt đất ở y = -2 / 1.3 trong local.
// Tâm thân Phoenix ≈ y 1.76 trên màn hình / visualScale 1.3.
editData("Pet_RedPhoenix", so => so.FindProperty("auraOffset").vector2Value = new UnityEngine.Vector2(0f, 1.35f));
editData("Pet_DominanceDragon", so =>
{
    so.FindProperty("auraOffset").vector2Value = new UnityEngine.Vector2(0f, 1.1f);
    so.FindProperty("trailBone").stringValue = "dragon_body6";
    so.FindProperty("trailOffset").vector2Value = new UnityEngine.Vector2(-0.77f, 0.35f);
});
return log.ToString() + "saved";
