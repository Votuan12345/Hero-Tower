// Nấm pháp sư (Nam_Level_3): VFX độc theo hướng CFXR + art spine.
// - Vận phép: đổi anim sang fight_co_effect (vòng xoáy độc họa sĩ vẽ) + chớp xanh ở quả cầu trượng lúc nhả đạn.
// - Đạn: PoisonOrb_NamEnemy (copy khung Bullet_NamEnemy) — lõi = sprite qua_cau lấy từ atlas spine, tự xoay; quầng + vệt khói xanh độc.
// - Trúng: Poison Hit - Nam (giữ GUID) = Impact Glowing xanh + gai Hit A xanh + mây độc đầu lâu thu nhỏ.
// Chạy lại được, nhưng sẽ GHI ĐÈ mọi chỉnh tay trên 3 prefab trên.
var log = new System.Text.StringBuilder();
var J = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/";
var glowSrc = J + "Impacts/Variants/CFXR Impact Glowing HDR (Green, No Flare).prefab";
var hitASrc = J + "Impacts/Variants/CFXR Hit A (Green).prefab";
var cloudSrc = J + "Eerie/CFXR2 Poison Cloud + Skulls.prefab";
var vfxDir = "Assets/_Game/Prefabs/Particle/Combat/Nam/";
var texDir = "Assets/_Game/Texture/VFX/Enemy/Nam/";
System.Func<string, UnityEngine.GameObject> load = p => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);

System.Func<UnityEngine.Color, UnityEngine.Color, UnityEngine.Color> mul = (a, b) => new UnityEngine.Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
System.Func<UnityEngine.Color, float, UnityEngine.Color> toHue = (c, hue) =>
{
    UnityEngine.Color.RGBToHSV(c, out var h, out var s, out var v);
    if (s < 0.15f) return c;
    var n = UnityEngine.Color.HSVToRGB(hue, s, v); n.a = c.a; return n;
};
System.Func<UnityEngine.ParticleSystem.MinMaxGradient, System.Func<UnityEngine.Color, UnityEngine.Color>, UnityEngine.ParticleSystem.MinMaxGradient> mapM = (m, f) =>
{
    System.Func<UnityEngine.Gradient, UnityEngine.Gradient> g = src =>
    {
        var k = src.colorKeys; for (int i = 0; i < k.Length; i++) k[i].color = f(k[i].color);
        var n = new UnityEngine.Gradient { mode = src.mode }; n.SetKeys(k, src.alphaKeys); return n;
    };
    switch (m.mode)
    {
        case UnityEngine.ParticleSystemGradientMode.Color: return new UnityEngine.ParticleSystem.MinMaxGradient(f(m.color));
        case UnityEngine.ParticleSystemGradientMode.TwoColors: return new UnityEngine.ParticleSystem.MinMaxGradient(f(m.colorMin), f(m.colorMax));
        case UnityEngine.ParticleSystemGradientMode.Gradient: return new UnityEngine.ParticleSystem.MinMaxGradient(g(m.gradient));
        case UnityEngine.ParticleSystemGradientMode.TwoGradients: return new UnityEngine.ParticleSystem.MinMaxGradient(g(m.gradientMin), g(m.gradientMax));
        default: var r = new UnityEngine.ParticleSystem.MinMaxGradient(g(m.gradient)); r.mode = UnityEngine.ParticleSystemGradientMode.RandomColor; return r;
    }
};
System.Action<UnityEngine.ParticleSystem, System.Func<UnityEngine.Color, UnityEngine.Color>> recolor = (ps, f) =>
{
    var main = ps.main; main.startColor = mapM(main.startColor, f);
    var col = ps.colorOverLifetime; if (col.enabled) col.color = mapM(col.color, f);
};
System.Func<string, UnityEngine.Transform, UnityEngine.GameObject> addUnpacked = (src, parent) =>
{
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(load(src), parent.gameObject.scene);
    UnityEditor.PrefabUtility.UnpackPrefabInstance(go, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
    go.transform.SetParent(parent, false);
    go.SetActive(true);
    foreach (var c in go.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(c);
    return go;
};
System.Action<UnityEngine.GameObject> finish = root =>
{
    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var main = ps.main;
        main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
        main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
        main.playOnAwake = true;
        main.loop = false;
    }
    foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>(true)) r.sortingLayerName = "VFX";
    foreach (var a in root.GetComponentsInChildren<UnityEngine.AudioSource>(true)) UnityEngine.Object.DestroyImmediate(a);
    foreach (var l in root.GetComponentsInChildren<UnityEngine.Light>(true)) UnityEngine.Object.DestroyImmediate(l);
};
System.Action<string, System.Action<UnityEngine.Transform>> build = (path, fill) =>
{
    var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    var root = new UnityEngine.GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
    fill(root.transform);
    finish(root);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    log.AppendLine("built " + path);
};

// ================= 1. Texture quả cầu độc: nam_poison_orb.png (cắt sẵn từ atlas quai5_lv5 bằng Python, đã bỏ PMA) =================
var orbTexPath = texDir + "nam_poison_orb.png";
{
    UnityEditor.AssetDatabase.ImportAsset(orbTexPath);
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(orbTexPath);
    imp.textureType = UnityEditor.TextureImporterType.Default; imp.alphaIsTransparency = true; imp.mipmapEnabled = false;
    imp.wrapMode = UnityEngine.TextureWrapMode.Clamp; imp.maxTextureSize = 256;
    imp.SaveAndReimport();
}

// ================= 2. Đạn: PoisonOrb_NamEnemy =================
var orbPath = "Assets/_Game/Prefabs/Arrow/PoisonOrb_NamEnemy.prefab";
UnityEditor.AssetDatabase.DeleteAsset(orbPath);
UnityEditor.AssetDatabase.CopyAsset("Assets/_Game/Prefabs/Arrow/Bullet_NamEnemy.prefab", orbPath);
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(orbPath);
    root.name = "PoisonOrb_NamEnemy";
    var shell = root.transform.Find("CannonShell"); shell.name = "OrbShell";
    var toxic = new UnityEngine.Color(0.45f, 1f, 0.2f, 1f);
    recolor(shell.GetComponent<UnityEngine.ParticleSystem>(), c => toHue(c, 0.27f));
    recolor(shell.Find("WhiteGlobe").GetComponent<UnityEngine.ParticleSystem>(), c => mul(c, toxic));
    recolor(shell.Find("Trail").GetComponent<UnityEngine.ParticleSystem>(), c => mul(c, new UnityEngine.Color(0.55f, 0.85f, 0.35f, 0.9f)));

    var ball = shell.Find("Ball").GetComponent<UnityEngine.ParticleSystem>();
    var ballR = ball.GetComponent<UnityEngine.ParticleSystemRenderer>();
    var matPath = texDir + "M_nam_poison_orb.mat";
    UnityEditor.AssetDatabase.DeleteAsset(matPath);
    var mat = new UnityEngine.Material(ballR.sharedMaterial);
    var orbTex = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(orbTexPath);
    foreach (var prop in new[] { "_BaseMap", "_MainTex" }) if (mat.HasProperty(prop)) mat.SetTexture(prop, orbTex);
    UnityEditor.AssetDatabase.CreateAsset(mat, matPath);
    ballR.sharedMaterial = mat;
    var bm = ball.main; bm.startColor = UnityEngine.Color.white;
    var rotL = ball.rotationOverLifetime; rotL.enabled = true; rotL.z = new UnityEngine.ParticleSystem.MinMaxCurve(-540f * UnityEngine.Mathf.Deg2Rad);

    var srcAp = load("Assets/_Game/Prefabs/Arrow/PoisonBall_NamEnemy.prefab").GetComponent<HeroTower.Player.ArrowProjectile>();
    UnityEditor.EditorUtility.CopySerialized(srcAp, root.GetComponent<HeroTower.Player.ArrowProjectile>());
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, orbPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine("built " + orbPath + " (ball shader " + mat.shader.name + ")");
}

// ================= 3. Trúng: Poison Hit - Nam (ghi đè, giữ GUID) =================
build(vfxDir + "Poison Hit - Nam.prefab", root =>
{
    var core = addUnpacked(glowSrc, root); core.name = "Core"; core.transform.localScale = UnityEngine.Vector3.one * 0.8f;
    var spikes = addUnpacked(hitASrc, root); spikes.name = "Spikes"; spikes.transform.localScale = UnityEngine.Vector3.one * 0.9f;
    var cloud = addUnpacked(cloudSrc, root); cloud.name = "PoisonCloud";
    cloud.transform.localScale = UnityEngine.Vector3.one * 0.5f;
    cloud.transform.localPosition = new UnityEngine.Vector3(0f, 0.2f, 0f);
    foreach (var ps in cloud.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var m = ps.main; m.startLifetimeMultiplier *= 0.7f; m.startDelay = 0.05f;
    }
});

// ================= 4. Vận phép: chớp xanh tại quả cầu trượng lúc nhả đạn =================
var castPath = vfxDir + "Poison Cast - Nam.prefab";
build(castPath, root =>
{
    var glow = addUnpacked(glowSrc, root); glow.name = "Flash"; glow.transform.localScale = UnityEngine.Vector3.one * 0.5f;
    var spikes = addUnpacked(hitASrc, root); spikes.name = "Spikes"; spikes.transform.localScale = UnityEngine.Vector3.one * 0.55f;
});

// ================= 5. SO + prefab =================
var data = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Enemies/Enemy_Nam_3.asset");
var cast = data.attackVFXs[0];
cast.vfxPrefab = load(castPath);
cast.offset = new UnityEngine.Vector3(1.9f, 7f, 0f);
cast.delay = 0.9f;
cast.localScale = UnityEngine.Vector3.one;
cast.autoStopDelay = 1.2f;
data.rangedAttack.projectilePrefab = load(orbPath).GetComponent<HeroTower.Player.ArrowProjectile>();
data.rangedAttack.worldTargetVfx.localScale = UnityEngine.Vector3.one;
UnityEditor.EditorUtility.SetDirty(data);

var enemyPath = "Assets/_Game/Prefabs/Enemies/Nam_Level_3.prefab";
var e = UnityEditor.PrefabUtility.LoadPrefabContents(enemyPath);
var anim = e.GetComponentInChildren<HeroTower.Entities.EnemySpineAnimator>(true);
var so = new UnityEditor.SerializedObject(anim);
so.FindProperty("fightAnimation").stringValue = "fight_co_effect";
so.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.PrefabUtility.SaveAsPrefabAsset(e, enemyPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(e);
UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("SO + prefab updated");
return log.ToString();
