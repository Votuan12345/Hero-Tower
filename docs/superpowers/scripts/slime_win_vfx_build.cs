// Dựng Prefabs/Pet/Vfx/Slime_WinLand (đáp đất trong jump_win) + gán winStepVfx/winStepTimes cho Pet_KnightSlime.
// Chỉ ghi đè Slime_WinLand.
var texDir = "Assets/Epic Toon FX/Textures/";
var matDir = "Assets/_Game/Materials/Particle/Pet/";
var shader = UnityEngine.Shader.Find("HeroTower/VFX/Particle Blend");
var mRing = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + "M_Pet_RingThin.mat");
var mDrop = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + "M_Pet_Drop.mat");
var mGlow = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + "M_Frost_Glow.mat");
var mSparkle = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matDir + "M_Frost_Sparkle.mat");
var starPath = matDir + "M_Pet_Star.mat";
var mStar = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(starPath);
if (mStar == null)
{
    mStar = new UnityEngine.Material(shader);
    mStar.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texDir + "star.png"));
    mStar.SetFloat("_Emission", 1.2f); mStar.SetFloat("_Opacity", 1f);
    mStar.SetFloat("_SrcBlend", 5f); mStar.SetFloat("_DstBlend", 1f); mStar.SetFloat("_SrcBlendAlpha", 1f); mStar.SetFloat("_DstBlendAlpha", 1f);
    mStar.SetFloat("_ZWrite", 0f); mStar.renderQueue = 3000;
    UnityEditor.AssetDatabase.CreateAsset(mStar, starPath);
}

var aqua = new UnityEngine.Color(0.45f, 0.85f, 1f, 1f);
var gold = new UnityEngine.Color(1f, 0.82f, 0.35f, 1f);
var white = UnityEngine.Color.white;
System.Func<UnityEngine.Color, UnityEngine.ParticleSystem.MinMaxGradient> fade = c =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(white, 0f), new UnityEngine.GradientColorKey(c, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(1f, 0.1f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    return new UnityEngine.ParticleSystem.MinMaxGradient(g);
};
System.Func<string, UnityEngine.Transform, UnityEngine.Material, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Vector2, int, float, UnityEngine.Color, int, UnityEngine.ParticleSystem> ps =
    (name, parent, m, life, speed, size, burst, burstTime, color, order) =>
{
    var go = new UnityEngine.GameObject(name);
    go.transform.SetParent(parent, false);
    var p = go.AddComponent<UnityEngine.ParticleSystem>();
    p.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var main = p.main;
    main.duration = 1f; main.loop = false;
    main.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(life.x, life.y);
    main.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(speed.x, speed.y);
    main.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(size.x, size.y);
    main.startRotation = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 6.283f);
    main.startColor = color;
    main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local;
    main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
    var em = p.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(burstTime, (short)burst) });
    var col = p.colorOverLifetime; col.enabled = true; col.color = fade(color);
    var sh = p.shape; sh.enabled = false;
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = m; r.sortingLayerName = "Entity"; r.sortingOrder = order; r.maxParticleSize = 5f;
    return p;
};
System.Action<UnityEngine.ParticleSystem, float, float> grow = (p, a, b) =>
{
    var s = p.sizeOverLifetime; s.enabled = true;
    s.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.EaseInOut(0f, a, 1f, b));
};
System.Action<UnityEngine.ParticleSystem, float, float> coneUp = (p, angle, radius) =>
{
    var sh = p.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Cone;
    sh.angle = angle; sh.radius = radius; sh.rotation = new UnityEngine.Vector3(-90f, 0f, 0f);
};
var V2 = (System.Func<float, float, UnityEngine.Vector2>)((a, b) => new UnityEngine.Vector2(a, b));
var zero = V2(0f, 0f);

var root = new UnityEngine.GameObject("Slime_WinLand");
var ground = new UnityEngine.GameObject("Ground");
ground.transform.SetParent(root.transform, false);
ground.transform.localScale = new UnityEngine.Vector3(1f, 0.3f, 1f);
var r1 = ps("RingBig", ground.transform, mRing, V2(0.6f, 0.6f), zero, V2(4.5f, 4.5f), 1, 0f, aqua, -1); grow(r1, 0.15f, 1f);
var r2 = ps("RingMid", ground.transform, mRing, V2(0.55f, 0.55f), zero, V2(3.2f, 3.2f), 1, 0.07f, white, -1); grow(r2, 0.15f, 1f);
var r3 = ps("RingGold", ground.transform, mRing, V2(0.5f, 0.5f), zero, V2(2.2f, 2.2f), 1, 0.14f, gold, -1); grow(r3, 0.15f, 1f);
var r4 = ps("Glow", ground.transform, mGlow, V2(0.35f, 0.35f), zero, V2(3f, 3f), 1, 0f, new UnityEngine.Color(0.4f, 0.8f, 1f, 0.6f), -1); grow(r4, 0.4f, 1f);
var d1 = ps("Splash", root.transform, mDrop, V2(0.45f, 0.65f), V2(5f, 7.5f), V2(0.2f, 0.35f), 12, 0f, aqua, 2);
coneUp(d1, 40f, 0.5f); { var m = d1.main; m.gravityModifier = 1.4f; }
var s1 = ps("Stars", root.transform, mStar, V2(0.7f, 1f), V2(6.5f, 9f), V2(0.4f, 0.65f), 8, 0f, gold, 2);
coneUp(s1, 28f, 0.6f); { var m = s1.main; m.gravityModifier = 0.8f; var rot = s1.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(-5f, 5f); }
var s2 = ps("Sparkles", root.transform, mSparkle, V2(0.45f, 0.65f), V2(4f, 7f), V2(0.15f, 0.28f), 16, 0f, white, 2);
coneUp(s2, 35f, 0.8f); grow(s2, 1f, 0f);

var prefab = UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Game/Prefabs/Pet/Vfx/Slime_WinLand.prefab");
UnityEngine.Object.DestroyImmediate(root);

var so = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/_Game/Data/Configs/Pet/Pet_KnightSlime.asset");
var s = new UnityEditor.SerializedObject(so);
s.FindProperty("winStepVfx").objectReferenceValue = prefab;
var times = s.FindProperty("winStepTimes"); times.arraySize = 2;
times.GetArrayElementAtIndex(0).floatValue = 0.6f;
times.GetArrayElementAtIndex(1).floatValue = 1.233f;
s.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.EditorUtility.SetDirty(so);
UnityEditor.AssetDatabase.SaveAssets();
return "ok";
