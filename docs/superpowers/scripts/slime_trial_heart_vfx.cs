// Dựng VFX tim cho cutscene dùng thử Slime: Prefabs/Pet/Vfx/Slime_TrialHearts + gán GameManager.petTrialCutscene.heartVfx (scene Main).
// Chạy: unity command eval_file <file>. Chạy lại an toàn (ghi đè prefab Slime_TrialHearts). Scene chỉ tự Save nếu trước đó không dirty.
var texRoot = "Assets/_Game/Texture/VFX/Pet/Slime/";
var matDir = "Assets/_Game/Materials/Particle/Pet/";
var vfxDir = "Assets/_Game/Prefabs/Pet/Vfx/";
var log = new System.Text.StringBuilder();
var shader = UnityEngine.Shader.Find("HeroTower/VFX/Particle Blend");

foreach (var n in new[] { "slime_heart_2x2", "slime_heart_big" })
{
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texRoot + n + ".png");
    imp.textureType = UnityEditor.TextureImporterType.Default;
    imp.alphaIsTransparency = true;
    imp.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    imp.mipmapEnabled = false;
    imp.maxTextureSize = 512;
    imp.SaveAndReimport();
}

System.Func<string, string, UnityEngine.Material> mat = (name, texName) =>
{
    var path = matDir + name + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    m.shader = shader;
    m.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texRoot + texName + ".png"));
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
var mHearts = mat("M_Slime_Heart", "slime_heart_2x2");
var mBig = mat("M_Slime_HeartBig", "slime_heart_big");
var mSparkle = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + "M_Frost_Sparkle.mat");
UnityEditor.AssetDatabase.SaveAssets();

System.Func<float, float, UnityEngine.ParticleSystem.MinMaxCurve> range = (a, b) => new UnityEngine.ParticleSystem.MinMaxCurve(a, b);
System.Func<UnityEngine.ParticleSystem.MinMaxGradient> fadeOut = () =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(UnityEngine.Color.white, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(1f, 0.08f), new UnityEngine.GradientAlphaKey(1f, 0.65f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    return new UnityEngine.ParticleSystem.MinMaxGradient(g);
};

System.Func<string, UnityEngine.Transform, UnityEngine.Material, int, UnityEngine.ParticleSystem> ps = (name, parent, m, order) =>
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(parent, false);
    var p = go.AddComponent<UnityEngine.ParticleSystem>();
    p.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var main = p.main;
    main.duration = 1f; main.loop = false; main.playOnAwake = true;
    main.startSpeed = 0f;
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    main.maxParticles = 50;
    var em = p.emission; em.rateOverTime = 0f;
    var col = p.colorOverLifetime; col.enabled = true; col.color = fadeOut();
    var shape = p.shape; shape.enabled = false;
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = m;
    r.sortingLayerName = "Entity";
    r.sortingOrder = order;
    r.maxParticleSize = 5f;
    return p;
};
System.Action<UnityEngine.ParticleSystem, float, float, float, float> rise = (p, xMin, xMax, yMin, yMax) =>
{
    var v = p.velocityOverLifetime; v.enabled = true; v.space = UnityEngine.ParticleSystemSimulationSpace.World;
    v.x = range(xMin, xMax); v.y = range(yMin, yMax); v.z = range(0f, 0f);
};

var root = new UnityEngine.GameObject("Slime_TrialHearts");

// Tim lớn: bật nảy lên trên đầu pet rồi trôi nhẹ, tan dần.
var big = ps("BigHeart", root.transform, mBig, 3);
{
    var m = big.main; m.startLifetime = 1.5f; m.startSize = 1.1f;
    var em = big.emission; em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)1) });
    rise(big, 0f, 0f, 0.55f, 0.55f);
    var s = big.sizeOverLifetime; s.enabled = true;
    s.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(
        new UnityEngine.Keyframe(0f, 0.2f), new UnityEngine.Keyframe(0.12f, 1.2f), new UnityEngine.Keyframe(0.24f, 0.95f),
        new UnityEngine.Keyframe(0.34f, 1f), new UnityEngine.Keyframe(1f, 1f)));
}

// Tim nhỏ: bay lên lắc lư, hồng/đỏ ngẫu nhiên, nhả trong 0.6s.
var small = ps("SmallHearts", root.transform, mHearts, 2);
{
    var m = small.main; m.duration = 0.6f; m.startLifetime = range(1.1f, 1.6f); m.startSize = range(0.28f, 0.45f);
    m.startRotation = range(-0.35f, 0.35f);
    m.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(new UnityEngine.Color(1f, 0.44f, 0.66f), new UnityEngine.Color(1f, 0.23f, 0.36f));
    var em = small.emission; em.rateOverTime = 8f; em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)4) });
    var sh = small.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = 0.45f; sh.radiusThickness = 1f;
    rise(small, -0.4f, 0.4f, 1.2f, 2f);
    var noise = small.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.8f; noise.scrollSpeed = 0.5f;
    var t = small.textureSheetAnimation; t.enabled = true; t.numTilesX = 2; t.numTilesY = 2;
    t.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f); t.startFrame = range(0f, 4f); t.cycleCount = 1;
    var s = small.sizeOverLifetime; s.enabled = true;
    s.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(
        new UnityEngine.Keyframe(0f, 0.3f), new UnityEngine.Keyframe(0.15f, 1.1f), new UnityEngine.Keyframe(0.3f, 1f), new UnityEngine.Keyframe(1f, 0.8f)));
}

// Lấp lánh quanh tim lớn.
if (mSparkle != null)
{
    var sp = ps("Sparkles", root.transform, mSparkle, 4);
    var m = sp.main; m.startLifetime = range(0.4f, 0.7f); m.startSize = range(0.12f, 0.22f);
    m.startColor = new UnityEngine.Color(1f, 0.9f, 0.6f);
    var em = sp.emission; em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0.05f, (short)8) });
    var sh = sp.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; sh.radius = 0.6f;
    rise(sp, -0.3f, 0.3f, 0.3f, 0.9f);
    var t = sp.textureSheetAnimation; t.enabled = true; t.numTilesX = 2; t.numTilesY = 2;
    t.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f); t.startFrame = range(0f, 4f); t.cycleCount = 1;
}
else log.AppendLine("MISSING M_Frost_Sparkle → bỏ Sparkles");

var prefabPath = vfxDir + "Slime_TrialHearts.prefab";
var prefab = UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
UnityEngine.Object.DestroyImmediate(root);
log.AppendLine("prefab=" + (prefab != null));

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var gm = UnityEngine.Object.FindObjectOfType<GameManager>(true);
if (gm != null && prefab != null && !UnityEditor.EditorApplication.isPlaying)
{
    bool wasDirty = scene.isDirty;
    var so = new UnityEditor.SerializedObject(gm);
    so.FindProperty("petTrialCutscene.heartVfx").objectReferenceValue = prefab;
    so.ApplyModifiedProperties();
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
    if (!wasDirty) { UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene); log.AppendLine("scene saved"); }
    else log.AppendLine("scene NOT saved (had unsaved changes) — bạn tự Save");
}
else log.AppendLine("gm=" + (gm != null) + " playing=" + UnityEditor.EditorApplication.isPlaying + " → chưa gán heartVfx");

return log.ToString();
