// Chỉ dựng lại Prefabs/Pet/Vfx/FrostFox_ShieldForm (gió cuộn quanh hero). Không đụng prefab khác / SO.
// Chạy: unity command eval_file <file>. Code scale root 0.3→1 rồi co về 0 lúc roar_end.
var matDir = "Assets/_Game/Materials/Particle/Pet/";
var mStreak = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + "M_Frost_Streak.mat");
var mSnow = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + "M_Frost_Snowflake.mat");
var mSparkle = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + "M_Frost_Sparkle.mat");
var mGlow = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + "M_Frost_Glow.mat");
if (mStreak == null || mSnow == null) return "missing materials";

var ice = new UnityEngine.Color(0.55f, 0.88f, 1f, 1f);
var white = UnityEngine.Color.white;

System.Func<float, UnityEngine.ParticleSystem.MinMaxGradient> fadeInOut = peak =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(white, 0f), new UnityEngine.GradientColorKey(ice, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(peak, 0.2f), new UnityEngine.GradientAlphaKey(peak, 0.7f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    return new UnityEngine.ParticleSystem.MinMaxGradient(g);
};

var root = new UnityEngine.GameObject("FrostFox_ShieldForm");

// Vòng gió: ellipse (dẹt theo Y) ở 3 độ cao, hạt quay quanh tâm + kéo vệt (Trails) → dải gió cuộn.
System.Func<string, float, float, float, int, UnityEngine.ParticleSystem> ring = (name, y, radius, orbit, order) =>
{
    var holder = new UnityEngine.GameObject(name);
    holder.transform.SetParent(root.transform, false);
    holder.transform.localPosition = new UnityEngine.Vector3(0f, y, 0f);
    holder.transform.localScale = new UnityEngine.Vector3(1f, 0.32f, 1f);

    var p = holder.AddComponent<UnityEngine.ParticleSystem>();
    p.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var main = p.main;
    main.duration = 2f;
    main.loop = true;
    main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.55f, 0.75f);
    main.startSpeed = 0f;
    main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.45f, 0.7f);
    main.startColor = white;
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    main.maxParticles = 60;

    var em = p.emission;
    em.rateOverTime = 22f;
    em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)6) });

    var sh = p.shape;
    sh.enabled = true;
    sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle;
    sh.radius = radius;
    sh.radiusThickness = 0f;

    var vel = p.velocityOverLifetime;
    vel.enabled = true;
    vel.space = UnityEngine.ParticleSystemSimulationSpace.Local;
    vel.orbitalZ = new UnityEngine.ParticleSystem.MinMaxCurve(orbit);
    vel.radial = new UnityEngine.ParticleSystem.MinMaxCurve(-0.6f);
    vel.y = new UnityEngine.ParticleSystem.MinMaxCurve(1.2f);

    var col = p.colorOverLifetime;
    col.enabled = true;
    col.color = fadeInOut(0.9f);

    var tr = p.trails;
    tr.enabled = true;
    tr.mode = UnityEngine.ParticleSystemTrailMode.PerParticle;
    tr.lifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.55f);
    tr.minVertexDistance = 0.08f;
    tr.textureMode = UnityEngine.ParticleSystemTrailTextureMode.Stretch;
    tr.dieWithParticles = true;
    tr.inheritParticleColor = true;
    tr.widthOverTrail = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.Linear(0f, 1f, 1f, 0f));
    var trailGrad = new UnityEngine.Gradient();
    trailGrad.SetKeys(new[] { new UnityEngine.GradientColorKey(white, 0f), new UnityEngine.GradientColorKey(ice, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(1f, 0f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    tr.colorOverTrail = new UnityEngine.ParticleSystem.MinMaxGradient(trailGrad);

    var r = holder.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = mSparkle;
    r.renderMode = UnityEngine.ParticleSystemRenderMode.None;
    r.trailMaterial = mStreak;
    r.sortingLayerName = "Entity";
    r.sortingOrder = order;
    return p;
};

// orbit dương = ngược chiều kim đồng hồ; 3 vòng xen kẽ trước/sau hero để thấy cuộn quanh thân.
ring("WindLow", -1.5f, 2.2f, 9f, 2);
ring("WindMid", -0.3f, 2.4f, 9f, -1);
ring("WindHigh", 0.9f, 2.0f, 9f, 2);

// Bông tuyết nhỏ cuốn theo gió.
{
    var holder = new UnityEngine.GameObject("SnowSwirl");
    holder.transform.SetParent(root.transform, false);
    holder.transform.localScale = new UnityEngine.Vector3(1f, 0.6f, 1f);
    var p = holder.AddComponent<UnityEngine.ParticleSystem>();
    p.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var main = p.main;
    main.duration = 2f; main.loop = true;
    main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.6f, 0.9f);
    main.startSpeed = 0f;
    main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.25f, 0.45f);
    main.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.283f);
    main.startColor = white;
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    var em = p.emission; em.rateOverTime = 14f;
    var sh = p.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = 2.3f; sh.radiusThickness = 0.3f;
    var vel = p.velocityOverLifetime; vel.enabled = true; vel.orbitalZ = new UnityEngine.ParticleSystem.MinMaxCurve(5f); vel.radial = new UnityEngine.ParticleSystem.MinMaxCurve(-1f); vel.y = new UnityEngine.ParticleSystem.MinMaxCurve(0.8f);
    var rot = p.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-6f, 6f);
    var col = p.colorOverLifetime; col.enabled = true; col.color = fadeInOut(1f);
    var r = holder.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = mSnow; r.sortingLayerName = "Entity"; r.sortingOrder = 2;
}

// Quầng lạnh mờ sau lưng.
{
    var holder = new UnityEngine.GameObject("ColdAura");
    holder.transform.SetParent(root.transform, false);
    var p = holder.AddComponent<UnityEngine.ParticleSystem>();
    p.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var main = p.main;
    main.duration = 5f; main.loop = false;
    main.startLifetime = 5f; main.startSpeed = 0f; main.startSize = 5.5f;
    main.startColor = new UnityEngine.Color(0.3f, 0.65f, 1f, 0.35f);
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    var em = p.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)1) });
    var r = holder.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = mGlow; r.sortingLayerName = "Entity"; r.sortingOrder = -2;
}

foreach (var pr in root.GetComponentsInChildren<UnityEngine.ParticleSystemRenderer>(true)) pr.maxParticleSize = 5f;
var prefab = UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Game/Prefabs/Pet/Vfx/FrostFox_ShieldForm.prefab");
UnityEngine.Object.DestroyImmediate(root);
return prefab != null ? "ok" : "fail";
