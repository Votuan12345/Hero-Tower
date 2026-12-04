// Trail bay Chrono: ChronoTrail (SortingGroup sau player) gồm Motes (cát thời gian), Glyphs (vòng đồng hồ gãy), Streak (vệt tốc độ). Chạy lại = dựng lại.
const string PrefabPath = "Assets/_Game/Prefabs/Character/Heroes/ChronoKnight/Hero_ChronoKnight.prefab";
const string MatDir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Trail";
const string BaseMat = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Sword/Materials/M_chrono_dust_2x2.mat";
var log = new System.Text.StringBuilder();
const string TexDir = "Assets/_Game/Texture/VFX/Hero/ChronoKnight/";
UnityEditor.AssetDatabase.Refresh();
var refImporter = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(TexDir + "chrono_spark_2x2.png");
foreach (var n in new[] { "chrono_trail_mote_2x2", "chrono_trail_glyph", "chrono_trail_streak" })
{
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(TexDir + n + ".png");
    if (imp == null) return "missing texture " + n;
    var settings = new UnityEditor.TextureImporterSettings();
    refImporter.ReadTextureSettings(settings);
    imp.SetTextureSettings(settings);
    imp.SetPlatformTextureSettings(refImporter.GetDefaultPlatformTextureSettings());
    foreach (var platform in new[] { "Android", "iPhone" })
    {
        var ps = refImporter.GetPlatformTextureSettings(platform);
        ps.name = platform;
        imp.SetPlatformTextureSettings(ps);
    }
    imp.SaveAndReimport();
}

if (!UnityEditor.AssetDatabase.IsValidFolder(MatDir))
    UnityEditor.AssetDatabase.CreateFolder("Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System", "Trail");

UnityEngine.Material MakeMat(string name, string texPath)
{
    var path = MatDir + "/" + name + ".mat";
    var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (mat == null)
    {
        mat = new UnityEngine.Material(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(BaseMat));
        UnityEditor.AssetDatabase.CreateAsset(mat, path);
    }
    mat.mainTexture = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texPath);
    UnityEditor.EditorUtility.SetDirty(mat);
    return mat;
}
var moteMat = MakeMat("M_chrono_trail_mote", TexDir + "chrono_trail_mote_2x2.png");
var glyphMat = MakeMat("M_chrono_trail_glyph", TexDir + "chrono_trail_glyph.png");
var streakMat = MakeMat("M_chrono_trail_streak", TexDir + "chrono_trail_streak.png");
UnityEditor.AssetDatabase.SaveAssets();

var root = UnityEditor.PrefabUtility.LoadPrefabContents(PrefabPath);
var old = root.transform.Find("ChronoTrail");
if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

var wing = root.transform.Find("WingVfx_Back");
var wingFollower = wing != null ? wing.GetComponent<HeroTower.Player.SortingOffsetFollower>() : null;
if (wingFollower == null) { UnityEditor.PrefabUtility.UnloadPrefabContents(root); return "WingVfx_Back / SortingOffsetFollower missing"; }

var trail = new UnityEngine.GameObject("ChronoTrail");
trail.transform.SetParent(root.transform, false);
trail.transform.localPosition = new UnityEngine.Vector3(wing.localPosition.x, wing.localPosition.y, 0f);
trail.AddComponent<UnityEngine.Rendering.SortingGroup>();
var follower = trail.AddComponent<HeroTower.Player.SortingOffsetFollower>();
var fso = new UnityEditor.SerializedObject(follower);
var wso = new UnityEditor.SerializedObject(wingFollower);
fso.FindProperty("target").objectReferenceValue = wso.FindProperty("target").objectReferenceValue;
fso.FindProperty("orderOffset").intValue = -1;
fso.ApplyModifiedPropertiesWithoutUndo();

UnityEngine.ParticleSystem MakePs(string name, UnityEngine.Material mat, int order)
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(trail.transform, false);
    var ps = go.AddComponent<UnityEngine.ParticleSystem>();
    ps.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var main = ps.main;
    main.loop = true;
    main.playOnAwake = true;
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    main.startSpeed = 0f;
    main.maxParticles = 60;
    var em = ps.emission;
    em.rateOverTime = 0f;
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = mat;
    r.sortingOrder = order;
    return ps;
}

UnityEngine.ParticleSystem.MinMaxGradient Fade(UnityEngine.Color c, float peak)
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(
        new[] { new UnityEngine.GradientColorKey(c, 0f), new UnityEngine.GradientColorKey(c, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(peak, 0.15f), new UnityEngine.GradientAlphaKey(peak * 0.8f, 0.6f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    return new UnityEngine.ParticleSystem.MinMaxGradient(g);
}

var cyan = new UnityEngine.Color(0.55f, 0.95f, 1f);

var motes = MakePs("Motes", moteMat, 1);
{
    var main = motes.main;
    main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.5f, 0.85f);
    main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.5f, 0.95f);
    main.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
    main.startColor = new UnityEngine.ParticleSystem.MinMaxGradient(UnityEngine.Color.white, new UnityEngine.Color(0.85f, 1f, 1f));
    main.gravityModifier = 0.08f;
    var em = motes.emission;
    em.rateOverDistance = 7f;
    var shape = motes.shape;
    shape.shapeType = UnityEngine.ParticleSystemShapeType.Circle;
    shape.radius = 1.1f;
    shape.rotation = new UnityEngine.Vector3(0f, 0f, 0f);
    var col = motes.colorOverLifetime;
    col.enabled = true;
    col.color = Fade(UnityEngine.Color.white, 1f);
    var size = motes.sizeOverLifetime;
    size.enabled = true;
    size.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0.6f), new UnityEngine.Keyframe(0.2f, 1f), new UnityEngine.Keyframe(1f, 0.2f)));
    var sheet = motes.textureSheetAnimation;
    sheet.enabled = true;
    sheet.numTilesX = 2;
    sheet.numTilesY = 2;
    sheet.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
    sheet.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 3.99f);
}

var glyphs = MakePs("Glyphs", glyphMat, 0);
{
    var main = glyphs.main;
    main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.55f, 0.75f);
    main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(1.3f, 1.8f);
    main.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
    main.startColor = cyan;
    main.maxParticles = 8;
    var em = glyphs.emission;
    em.rateOverDistance = 0.7f;
    var shape = glyphs.shape;
    shape.shapeType = UnityEngine.ParticleSystemShapeType.Circle;
    shape.radius = 0.5f;
    var col = glyphs.colorOverLifetime;
    col.enabled = true;
    col.color = Fade(UnityEngine.Color.white, 0.55f);
    var size = glyphs.sizeOverLifetime;
    size.enabled = true;
    size.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0.7f), new UnityEngine.Keyframe(1f, 1.15f)));
    var rot = glyphs.rotationOverLifetime;
    rot.enabled = true;
    rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-1.2f);
}

var streak = MakePs("Streak", streakMat, 2);
{
    var main = streak.main;
    main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.22f, 0.3f);
    main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(0.9f, 1.3f);
    main.startColor = cyan;
    main.maxParticles = 12;
    var em = streak.emission;
    em.rateOverDistance = 1.2f;
    var shape = streak.shape;
    shape.shapeType = UnityEngine.ParticleSystemShapeType.Circle;
    shape.radius = 0.6f;
    var inherit = streak.inheritVelocity;
    inherit.enabled = true;
    inherit.mode = UnityEngine.ParticleSystemInheritVelocityMode.Initial;
    inherit.curve = new UnityEngine.ParticleSystem.MinMaxCurve(0.25f);
    var col = streak.colorOverLifetime;
    col.enabled = true;
    col.color = Fade(UnityEngine.Color.white, 0.7f);
    var r = streak.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.renderMode = UnityEngine.ParticleSystemRenderMode.Stretch;
    r.lengthScale = 2.5f;
    r.velocityScale = 0.1f;
}

UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
var wingPos = wing.localPosition; var rootScale = root.transform.localScale;
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
log.Append("ChronoTrail built (y=" + wingPos.y + ", rootScale=" + rootScale + "), mats in " + MatDir);
return log.ToString();
