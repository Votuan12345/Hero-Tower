// Gắn texture batch 2 (Common/FrostFox/Slime/Mushroom) vào material + prefab pet ĐANG CÓ (giữ chỉnh tay, không dựng lại prefab).
// Chạy: unity command eval_file <file> --detach. Chạy lại an toàn (idempotent).
var texRoot = "Assets/_Game/Texture/VFX/Pet/";
var matDir = "Assets/_Game/Materials/Particle/Pet/";
var vfxDir = "Assets/_Game/Prefabs/Pet/Vfx/";
var log = new System.Text.StringBuilder();
var shader = UnityEngine.Shader.Find("HeroTower/VFX/Particle Blend");

var texFiles = new[] { "Common/pet_sparkle_2x2", "Common/pet_ring", "Common/pet_star",
    "FrostFox/frost_snowflake_2x2", "FrostFox/frost_shield", "FrostFox/frost_shard_2x2", "FrostFox/frost_mist_2x2",
    "Slime/slime_drop_2x2", "Slime/slime_bubble", "Slime/slime_splash_2x2",
    "Mushroom/mushroom_leaf_2x2", "Mushroom/mushroom_spore_2x2" };
foreach (var n in texFiles)
{
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texRoot + n + ".png");
    imp.alphaIsTransparency = true;
    imp.wrapMode = UnityEngine.TextureWrapMode.Clamp;
    imp.mipmapEnabled = false;
    imp.maxTextureSize = 512;
    imp.SaveAndReimport();
}
System.Func<string, UnityEngine.Texture2D> tex = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texRoot + n + ".png");

// Alpha blend: texture mới có viền tối, cần blend thường để thấy trên map sáng.
System.Func<string, UnityEngine.Texture2D, UnityEngine.Material> mat = (name, t) =>
{
    var path = matDir + name + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(shader); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    m.shader = shader;
    m.SetTexture("_MainTex", t);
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
var mSparkle = mat("M_Frost_Sparkle", tex("Common/pet_sparkle_2x2"));
mat("M_Frost_Ring", tex("Common/pet_ring"));
mat("M_Pet_RingThin", tex("Common/pet_ring"));
mat("M_Pet_Star", tex("Common/pet_star"));
var mSnow = mat("M_Frost_Snowflake", tex("FrostFox/frost_snowflake_2x2"));
var mMist = mat("M_Frost_Mist", tex("FrostFox/frost_mist_2x2"));
var mShield = mat("M_Frost_Shield", tex("FrostFox/frost_shield"));
var mShard = mat("M_Frost_Shard", tex("FrostFox/frost_shard_2x2"));
var mDrop = mat("M_Pet_Drop", tex("Slime/slime_drop_2x2"));
mat("M_Pet_Bubble", tex("Slime/slime_bubble"));
var mSplash = mat("M_Slime_Splash", tex("Slime/slime_splash_2x2"));
var mLeaf = mat("M_Mushroom_Leaf", tex("Mushroom/mushroom_leaf_2x2"));
var mSpore = mat("M_Mushroom_Spore", tex("Mushroom/mushroom_spore_2x2"));
var mDust = mat("M_Mushroom_Dust", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texRoot + "Reaper/reaper_smokepuff_2x2.png"));
UnityEditor.AssetDatabase.SaveAssets();

System.Action<UnityEngine.ParticleSystem> sheet2 = p =>
{
    var t = p.textureSheetAnimation; t.enabled = true; t.numTilesX = 2; t.numTilesY = 2;
    t.frameOverTime = new UnityEngine.ParticleSystem.MinMaxCurve(0f);
    t.startFrame = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 4f);
    t.cycleCount = 1;
};
System.Action<UnityEngine.ParticleSystem, float> scaleSize = (p, k) =>
{
    var m = p.main; var s = m.startSize;
    m.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(s.constantMin * k, s.constantMax * k);
};
System.Func<UnityEngine.Color, UnityEngine.ParticleSystem.MinMaxGradient> fade = c =>
{
    var g = new UnityEngine.Gradient();
    g.SetKeys(new[] { new UnityEngine.GradientColorKey(c, 0f), new UnityEngine.GradientColorKey(c, 1f) },
        new[] { new UnityEngine.GradientAlphaKey(0f, 0f), new UnityEngine.GradientAlphaKey(1f, 0.1f), new UnityEngine.GradientAlphaKey(1f, 0.55f), new UnityEngine.GradientAlphaKey(0f, 1f) });
    return new UnityEngine.ParticleSystem.MinMaxGradient(g);
};
System.Func<float, float, UnityEngine.ParticleSystem.MinMaxCurve> curve = (a, b) =>
    new UnityEngine.ParticleSystem.MinMaxCurve(1f, UnityEngine.AnimationCurve.EaseInOut(0f, a, 1f, b));
System.Func<UnityEngine.GameObject, string, UnityEngine.ParticleSystem> find = (root, child) =>
{
    var tr = root.transform.Find(child);
    if (tr == null) { log.AppendLine("MISSING " + root.name + "/" + child); return null; }
    return tr.GetComponent<UnityEngine.ParticleSystem>();
};

// Splash đứng trên mặt đất: đáy vũng texture ~ đáy ô, nên dời tâm hạt lên.
System.Action<UnityEngine.GameObject, float, int> addSplash = (root, size, order) =>
{
    if (root.transform.Find("SplashCrown") != null) return;
    var go = new UnityEngine.GameObject("SplashCrown");
    go.transform.SetParent(root.transform, false);
    go.transform.localPosition = new UnityEngine.Vector3(0f, size * 0.36f, 0f);
    var p = go.AddComponent<UnityEngine.ParticleSystem>();
    p.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
    var m = p.main; m.duration = 0.6f; m.loop = false;
    m.startLifetime = 0.42f; m.startSpeed = 0f; m.startSize = size;
    var c = new UnityEngine.Color(0.45f, 0.85f, 1f, 1f);
    m.startColor = c; m.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local;
    m.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy; m.maxParticles = 2;
    var em = p.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)1) });
    var sh = p.shape; sh.enabled = false;
    var col = p.colorOverLifetime; col.enabled = true; col.color = fade(c);
    var sz = p.sizeOverLifetime; sz.enabled = true;
    sz.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, new UnityEngine.AnimationCurve(new UnityEngine.Keyframe(0f, 0.35f), new UnityEngine.Keyframe(0.3f, 1.05f), new UnityEngine.Keyframe(1f, 1.15f)));
    sheet2(p);
    var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
    r.sharedMaterial = mSplash; r.sortingLayerName = "Entity"; r.sortingOrder = order; r.maxParticleSize = 5f;
};

var sheetMats = new System.Collections.Generic.HashSet<UnityEngine.Material> { mSparkle, mSnow, mMist, mShard, mDrop, mLeaf, mSpore, mDust, mSplash };
foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Prefabs/Pet/Vfx" }))
{
    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    var name = root.name;

    if (name == "FrostFox_ShieldComplete")
    {
        var shards = find(root, "Shards");
        if (shards != null) shards.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = mShard;
        var ring = find(root, "Ring");
        if (ring != null && root.transform.Find("ShellPop") == null)
        {
            var go = UnityEngine.Object.Instantiate(ring.gameObject, root.transform); go.name = "ShellPop";
            var p = go.GetComponent<UnityEngine.ParticleSystem>(); var m = p.main;
            var c = new UnityEngine.Color(0.65f, 0.85f, 1f, 0.9f);
            m.startSize = 4.6f; m.startColor = c; m.startLifetime = 0.3f;
            var sz = p.sizeOverLifetime; sz.enabled = true; sz.size = curve(1f, 1.3f);
            var col = p.colorOverLifetime; col.enabled = true;
            var g = new UnityEngine.Gradient();
            g.SetKeys(new[] { new UnityEngine.GradientColorKey(UnityEngine.Color.white, 0f), new UnityEngine.GradientColorKey(c, 1f) },
                new[] { new UnityEngine.GradientAlphaKey(1f, 0f), new UnityEngine.GradientAlphaKey(0f, 1f) });
            col.color = new UnityEngine.ParticleSystem.MinMaxGradient(g);
            go.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = mShield;
        }
    }
    if (name == "FrostFox_ShieldForm")
    {
        var aura = find(root, "ColdAura");
        if (aura != null && root.transform.Find("Shell") == null)
        {
            var go = UnityEngine.Object.Instantiate(aura.gameObject, root.transform); go.name = "Shell";
            var p = go.GetComponent<UnityEngine.ParticleSystem>(); var m = p.main;
            m.startSize = 4.6f; m.startColor = new UnityEngine.Color(0.65f, 0.85f, 1f, 0.7f);
            var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
            r.sharedMaterial = mShield; r.sortingOrder = 1;
        }
    }
    if (name == "FrostFox_Breath" || name == "FrostFox_Trail")
    {
        var mist = find(root, name == "FrostFox_Breath" ? "MistPuff" : "Mist");
        if (mist != null) { var m = mist.main; var c = m.startColor.color; c.a = 0.75f; m.startColor = c; }
    }
    if (name == "Slime_Ripple") addSplash(root, 1.6f, 1);
    if (name == "Slime_WinLand") addSplash(root, 2.2f, 1);

    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var r = ps.GetComponent<UnityEngine.ParticleSystemRenderer>();
        if (r.renderMode == UnityEngine.ParticleSystemRenderMode.None || !sheetMats.Contains(r.sharedMaterial)) continue;
        sheet2(ps);
        var max = ps.main.startSize.constantMax;
        if (r.sharedMaterial == mSpore && max < 0.25f) scaleSize(ps, 1.6f);
        if (r.sharedMaterial == mDrop && max < 0.25f) scaleSize(ps, 1.4f);
    }

    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine("saved " + name);
}
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
