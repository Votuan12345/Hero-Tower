// Nấm súng: VFX pháo v3 — dựa trên Cartoon FX Remaster (cùng họ với nổ trap Boom / bom Bomber) thay cho texture tự vẽ.
// - Nổ: copy "CFXR Explosion 2 Variant" (nổ trap) rồi biến tấu: lửa đỏ cam hơn, khói muội đen, tiếng nổ phụ, than hồng rơi.
// - Họng súng: dựng lại bằng particle CFXR (vệt sáng hình nón dọc nòng + chớp + tia lửa + khói poof).
// Chạy lại an toàn (ghi đè 2 prefab Cannon*, giữ GUID).
var log = new System.Text.StringBuilder();
var vfxDir = "Assets/_Game/Prefabs/Particle/Combat/Nam/";
var boomSrc = "Assets/_Game/Prefabs/Particle/CFXR Explosion 2 Variant.prefab";
var poofSrc = "Assets/_Game/Prefabs/Particle/CFXR Smoke Poof Variant.prefab";
System.Func<string, UnityEngine.GameObject> load = p => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);

System.Func<UnityEngine.Color, float, float, UnityEngine.Color> hsv = (c, hueShift, valMul) =>
{
    UnityEngine.Color.RGBToHSV(c, out var h, out var s, out var v);
    if (s >= 0.15f) h = UnityEngine.Mathf.Repeat(h + hueShift, 1f);
    var n = UnityEngine.Color.HSVToRGB(h, s, UnityEngine.Mathf.Clamp01(v * valMul));
    n.a = c.a;
    return n;
};
System.Func<UnityEngine.Gradient, float, float, UnityEngine.Gradient> hsvG = (g, hs, vm) =>
{
    var k = g.colorKeys;
    for (int i = 0; i < k.Length; i++) k[i].color = hsv(k[i].color, hs, vm);
    var n = new UnityEngine.Gradient { mode = g.mode };
    n.SetKeys(k, g.alphaKeys);
    return n;
};
System.Func<UnityEngine.ParticleSystem.MinMaxGradient, float, float, UnityEngine.ParticleSystem.MinMaxGradient> hsvM = (m, hs, vm) =>
{
    switch (m.mode)
    {
        case UnityEngine.ParticleSystemGradientMode.Color: return new UnityEngine.ParticleSystem.MinMaxGradient(hsv(m.color, hs, vm));
        case UnityEngine.ParticleSystemGradientMode.TwoColors: return new UnityEngine.ParticleSystem.MinMaxGradient(hsv(m.colorMin, hs, vm), hsv(m.colorMax, hs, vm));
        case UnityEngine.ParticleSystemGradientMode.Gradient: return new UnityEngine.ParticleSystem.MinMaxGradient(hsvG(m.gradient, hs, vm));
        case UnityEngine.ParticleSystemGradientMode.TwoGradients: return new UnityEngine.ParticleSystem.MinMaxGradient(hsvG(m.gradientMin, hs, vm), hsvG(m.gradientMax, hs, vm));
        default: var r = new UnityEngine.ParticleSystem.MinMaxGradient(hsvG(m.gradient, hs, vm)); r.mode = UnityEngine.ParticleSystemGradientMode.RandomColor; return r;
    }
};
System.Action<UnityEngine.ParticleSystem, float, float> tint = (ps, hs, vm) =>
{
    var main = ps.main; main.startColor = hsvM(main.startColor, hs, vm);
    var col = ps.colorOverLifetime; if (col.enabled) col.color = hsvM(col.color, hs, vm);
};
System.Func<string, UnityEngine.Transform, UnityEngine.GameObject> addUnpacked = (src, parent) =>
{
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(load(src), parent.gameObject.scene);
    UnityEditor.PrefabUtility.UnpackPrefabInstance(go, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
    go.transform.SetParent(parent, false);
    go.SetActive(true);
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
    }
    foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>(true)) r.sortingLayerName = "VFX";
    foreach (var a in root.GetComponentsInChildren<UnityEngine.AudioSource>(true)) UnityEngine.Object.DestroyImmediate(a);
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

// ================= NỔ ĐẠN PHÁO =================
build(vfxDir + "Cannon Hit - Nam.prefab", root =>
{
    var boom = addUnpacked(boomSrc, root);
    boom.name = "Explosion";
    boom.transform.localScale = UnityEngine.Vector3.one * 1.15f;
    var t = boom.transform;
    foreach (var ps in boom.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
        if (ps.name != "Smoke") tint(ps, -0.035f, 1f);

    var smoke = t.Find("Smoke").GetComponent<UnityEngine.ParticleSystem>();
    tint(smoke, 0f, 0.62f);
    var sm = smoke.main; sm.startLifetimeMultiplier *= 1.0f;

    var sparks = t.Find("Sparks").GetComponent<UnityEngine.ParticleSystem>();
    var spm = sparks.main; spm.gravityModifier = 1.4f; spm.startLifetimeMultiplier *= 1.3f;
    var spe = sparks.emission;
    if (spe.burstCount > 0) { var b = spe.GetBurst(0); b.count = new UnityEngine.ParticleSystem.MinMaxCurve(b.count.constantMax * 1.6f); spe.SetBurst(0, b); }

    var pop = UnityEngine.Object.Instantiate(t.Find("Impact small").gameObject, t);
    pop.name = "SecondPop";
    pop.transform.localPosition = new UnityEngine.Vector3(0.7f, 0.55f, 0f);
    pop.transform.localScale = UnityEngine.Vector3.one * 0.75f;
    var pm = pop.GetComponent<UnityEngine.ParticleSystem>().main; pm.startDelay = 0.12f;
});

// ================= HỌNG SÚNG (prefab dưới GunBone, +X = hướng nòng, đơn vị world) =================
build(vfxDir + "Cannon Muzzle - Nam Gun.prefab", root =>
{
    var blast = addUnpacked(boomSrc, root);
    blast.name = "Blast";
    blast.transform.localScale = UnityEngine.Vector3.one * 0.55f;
    var t = blast.transform;
    UnityEngine.Object.DestroyImmediate(t.Find("Smoke").gameObject);

    // Vệt sáng + tia lửa phun hình nón dọc nòng (shape Cone mặc định theo +Z → xoay về +X).
    foreach (var n in new[] { "White Lines", "Sparks" })
    {
        var ps = t.Find(n).GetComponent<UnityEngine.ParticleSystem>();
        var shape = ps.shape; shape.enabled = true;
        shape.shapeType = UnityEngine.ParticleSystemShapeType.Cone;
        shape.angle = n == "Sparks" ? 22f : 12f; shape.radius = 0.05f;
        shape.rotation = new UnityEngine.Vector3(0f, 90f, 0f);
        var main = ps.main; main.startSpeedMultiplier *= 1.6f; main.gravityModifier = n == "Sparks" ? 0.6f : 0f;
    }
    var circle = t.Find("Circle").GetComponent<UnityEngine.ParticleSystem>().main; circle.startSizeMultiplier *= 0.6f;
    var core = blast.GetComponent<UnityEngine.ParticleSystem>().main; core.startSizeMultiplier *= 0.7f;
    var impact = t.Find("Impact small");
    impact.localPosition = new UnityEngine.Vector3(0.6f, 0f, 0f);

    var poof = addUnpacked(poofSrc, root);
    poof.name = "Smoke";
    poof.transform.localPosition = new UnityEngine.Vector3(0.4f, 0f, 0f);
    poof.transform.localScale = UnityEngine.Vector3.one * 0.6f;
    foreach (var ps in poof.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = UnityEngine.ParticleSystemSimulationSpace.Local;
        vel.x = new UnityEngine.ParticleSystem.MinMaxCurve(0.8f, 1.6f); vel.y = new UnityEngine.ParticleSystem.MinMaxCurve(0.1f, 0.4f); vel.z = 0f;
        var main = ps.main; main.startDelay = 0.03f;
    }
});

// ================= Vệt khói đạn: dùng khói CFXR thay khói tự vẽ =================
var cfxrSmokeMat = load(boomSrc).transform.Find("Smoke").GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial;
var bulletPath = "Assets/_Game/Prefabs/Arrow/Bullet_NamEnemy.prefab";
var bullet = UnityEditor.PrefabUtility.LoadPrefabContents(bulletPath);
bullet.transform.Find("CannonShell/Trail").GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial = cfxrSmokeMat;
UnityEditor.PrefabUtility.SaveAsPrefabAsset(bullet, bulletPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(bullet);
log.AppendLine("trail material = " + cfxrSmokeMat.name);

var data = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Enemies/Enemy_Nam_2.asset");
data.attackVFXs[0].localScale = UnityEngine.Vector3.one;
data.rangedAttack.worldTargetVfx.localScale = UnityEngine.Vector3.one;
UnityEditor.EditorUtility.SetDirty(data);
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
