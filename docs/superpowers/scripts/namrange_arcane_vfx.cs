// Nấm pháp sư trượng (Nam_Range, spine quai5_lv4): VFX "arcane" tím, cùng khung với bộ độc Nam_Level_3 đã được duyệt.
// - Copy 4 prefab của Nam_Level_3 (Poison Charge/Cast/Hit - Nam, PoisonOrb_NamEnemy) → bản Arcane, đổi hue mọi particle sang tím.
// - Đạn: lõi = sprite qua_cau của quai5_lv4, thêm Wisps = sprite qua_cau1 (lửa tím vờn) xoay ngược chiều.
// - Trúng: bỏ mây đầu lâu (dành cho độc), thay bằng CFXR Sparks Impact (Purple); giọt văng thành tia lơ lửng.
// - Prefab: thêm Model/StaffOrb (BoneFollower qua_cau) làm bowVfxAnchor — trượng giơ lên trong 0.2s anim fight.
//   Điểm bắn giữ ArrowIdle (-0.61, 6.4) = quả cầu ở cuối anim (quái giữ tư thế này tới lúc bắn).
// ⚠ Chạy lại sẽ ghi đè chỉnh tay trên 4 prefab Arcane.
var log = new System.Text.StringBuilder();
var J = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/";
var vfxDir = "Assets/_Game/Prefabs/Particle/Combat/Nam/";
var arrowDir = "Assets/_Game/Prefabs/Arrow/";
var texDir = "Assets/_Game/Texture/VFX/Enemy/Nam/";
const float Hue = 0.79f;
System.Func<string, UnityEngine.GameObject> load = p => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);

System.Func<UnityEngine.Color, UnityEngine.Color> toHue = c =>
{
    UnityEngine.Color.RGBToHSV(c, out var h, out var s, out var v);
    if (s < 0.15f) return c;
    var n = UnityEngine.Color.HSVToRGB(Hue, UnityEngine.Mathf.Min(1f, s * 1.05f), v, true); n.a = c.a; return n;
};
System.Func<UnityEngine.ParticleSystem.MinMaxGradient, UnityEngine.ParticleSystem.MinMaxGradient> mapM = m =>
{
    System.Func<UnityEngine.Gradient, UnityEngine.Gradient> g = src =>
    {
        var k = src.colorKeys; for (int i = 0; i < k.Length; i++) k[i].color = toHue(k[i].color);
        var n = new UnityEngine.Gradient { mode = src.mode }; n.SetKeys(k, src.alphaKeys); return n;
    };
    switch (m.mode)
    {
        case UnityEngine.ParticleSystemGradientMode.Color: return new UnityEngine.ParticleSystem.MinMaxGradient(toHue(m.color));
        case UnityEngine.ParticleSystemGradientMode.TwoColors: return new UnityEngine.ParticleSystem.MinMaxGradient(toHue(m.colorMin), toHue(m.colorMax));
        case UnityEngine.ParticleSystemGradientMode.Gradient: return new UnityEngine.ParticleSystem.MinMaxGradient(g(m.gradient));
        case UnityEngine.ParticleSystemGradientMode.TwoGradients: return new UnityEngine.ParticleSystem.MinMaxGradient(g(m.gradientMin), g(m.gradientMax));
        default: var r = new UnityEngine.ParticleSystem.MinMaxGradient(g(m.gradient)); r.mode = UnityEngine.ParticleSystemGradientMode.RandomColor; return r;
    }
};
System.Action<UnityEngine.GameObject> recolorAll = root =>
{
    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var main = ps.main; main.startColor = mapM(main.startColor);
        var col = ps.colorOverLifetime; if (col.enabled) col.color = mapM(col.color);
    }
};
System.Func<string, UnityEngine.Texture2D> importTex = path =>
{
    UnityEditor.AssetDatabase.ImportAsset(path);
    var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
    imp.textureType = UnityEditor.TextureImporterType.Default; imp.alphaIsTransparency = true; imp.mipmapEnabled = false;
    imp.wrapMode = UnityEngine.TextureWrapMode.Clamp; imp.maxTextureSize = 256;
    imp.SaveAndReimport();
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(path);
};
System.Func<UnityEngine.Material, UnityEngine.Texture2D, string, UnityEngine.Material> makeMat = (src, tex, path) =>
{
    UnityEditor.AssetDatabase.DeleteAsset(path);
    var mat = new UnityEngine.Material(src);
    foreach (var prop in new[] { "_BaseMap", "_MainTex" }) if (mat.HasProperty(prop)) mat.SetTexture(prop, tex);
    UnityEditor.AssetDatabase.CreateAsset(mat, path);
    return mat;
};
System.Func<string, string, UnityEngine.GameObject> copyOpen = (src, dst) =>
{
    UnityEditor.AssetDatabase.DeleteAsset(dst);
    UnityEditor.AssetDatabase.CopyAsset(src, dst);
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(dst);
    root.name = System.IO.Path.GetFileNameWithoutExtension(dst);
    return root;
};
System.Action<UnityEngine.GameObject, string> saveClose = (root, path) =>
{
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine("built " + path);
};

var orbTex = importTex(texDir + "nam_arcane_orb.png");
var wispTex = importTex(texDir + "nam_arcane_wisps.png");

// ================= Tích phép + nhả =================
var chargePath = vfxDir + "Arcane Charge - Nam Range.prefab";
{ var r = copyOpen(vfxDir + "Poison Charge - Nam.prefab", chargePath); recolorAll(r); saveClose(r, chargePath); }
var castPath = vfxDir + "Arcane Cast - Nam Range.prefab";
{ var r = copyOpen(vfxDir + "Poison Cast - Nam.prefab", castPath); recolorAll(r); saveClose(r, castPath); }

// ================= Đạn =================
var orbPath = arrowDir + "ArcaneOrb_NamEnemy.prefab";
{
    var r = copyOpen(arrowDir + "PoisonOrb_NamEnemy.prefab", orbPath);
    recolorAll(r);
    var core = r.transform.Find("Core");
    var coreR = core.GetComponent<UnityEngine.ParticleSystemRenderer>();
    var baseMat = coreR.sharedMaterial;
    coreR.sharedMaterial = makeMat(baseMat, orbTex, texDir + "M_nam_arcane_orb.mat");

    var wisps = UnityEngine.Object.Instantiate(core.gameObject, r.transform);
    wisps.name = "Wisps";
    wisps.transform.localScale = core.localScale * 1.5f;
    var wps = wisps.GetComponent<UnityEngine.ParticleSystem>();
    var rot = wps.rotationOverLifetime; rot.enabled = true; rot.z = new UnityEngine.ParticleSystem.MinMaxCurve(430f * UnityEngine.Mathf.Deg2Rad);
    var wr = wisps.GetComponent<UnityEngine.ParticleSystemRenderer>();
    wr.sharedMaterial = makeMat(baseMat, wispTex, texDir + "M_nam_arcane_wisps.mat");
    wr.sortingOrder = coreR.sortingOrder - 1;

    var flame = r.transform.Find("ToxicFlame"); if (flame != null) flame.name = "ArcaneFlame";
    saveClose(r, orbPath);
}

// ================= Trúng =================
var hitPath = vfxDir + "Arcane Hit - Nam Range.prefab";
{
    var r = copyOpen(vfxDir + "Poison Hit - Nam.prefab", hitPath);
    var cloud = r.transform.Find("PoisonCloud"); if (cloud != null) UnityEngine.Object.DestroyImmediate(cloud.gameObject);
    recolorAll(r);
    var drops = r.transform.Find("Droplets").GetComponent<UnityEngine.ParticleSystem>();
    var dm = drops.main; dm.gravityModifier = 0.35f; dm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.4f, 0.65f);

    var sparks = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(load(J + "Impacts/Variants/CFXR Sparks Impact (Purple).prefab"), r.scene);
    UnityEditor.PrefabUtility.UnpackPrefabInstance(sparks, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
    sparks.transform.SetParent(r.transform, false);
    sparks.name = "Sparks"; sparks.transform.localScale = UnityEngine.Vector3.one * 1.2f;
    foreach (var c in sparks.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(c);
    foreach (var l in sparks.GetComponentsInChildren<UnityEngine.Light>(true)) UnityEngine.Object.DestroyImmediate(l.gameObject);
    foreach (var a in sparks.GetComponentsInChildren<UnityEngine.AudioSource>(true)) UnityEngine.Object.DestroyImmediate(a);
    foreach (var ps in sparks.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var m = ps.main; m.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
        m.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy; m.playOnAwake = true; m.loop = false;
    }
    foreach (var rr in sparks.GetComponentsInChildren<UnityEngine.Renderer>(true)) { rr.sortingLayerName = "VFX"; rr.sortingOrder = 7; }
    saveClose(r, hitPath);
}

// ================= Prefab quái: StaffOrb làm bowVfxAnchor =================
var enemyPath = "Assets/_Game/Prefabs/Enemies/Nam_Range.prefab";
{
    var e = UnityEditor.PrefabUtility.LoadPrefabContents(enemyPath);
    var model = e.transform.Find("Model");
    var orb = model.Find("StaffOrb");
    if (orb == null) { orb = new UnityEngine.GameObject("StaffOrb").transform; orb.SetParent(model, false); }
    var f = orb.GetComponent<Spine.Unity.BoneFollower>();
    if (f == null) f = orb.gameObject.AddComponent<Spine.Unity.BoneFollower>();
    f.skeletonRenderer = model.GetComponent<Spine.Unity.SkeletonAnimation>();
    f.boneName = "qua_cau";
    f.followBoneRotation = false; f.followXYPosition = true; f.followZPosition = false; f.followSkeletonFlip = true; f.followLocalScale = false;
    var enSo = new UnityEditor.SerializedObject(e.GetComponent<HeroTower.Entities.EnemyEntity>());
    enSo.FindProperty("bowVfxAnchor").objectReferenceValue = orb;
    enSo.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(e, enemyPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(e);
    log.AppendLine("Nam_Range StaffOrb anchor");
}

// ================= SO =================
var data = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Enemies/RangeEnemy_Nam.asset");
data.attackVFXs.Clear();
data.attackVFXs.Add(new HeroTower.Entities.EnemyAttackVFXConfig { vfxPrefab = load(chargePath), delay = 0f, autoStopDelay = 0.3f, attachToBowAnchor = true, localScale = UnityEngine.Vector3.one });
data.attackVFXs.Add(new HeroTower.Entities.EnemyAttackVFXConfig { vfxPrefab = load(castPath), delay = 0.2f, autoStopDelay = 1.0f, attachToBowAnchor = true, localScale = UnityEngine.Vector3.one });
data.rangedAttack.projectilePrefab = load(orbPath).GetComponent<HeroTower.Player.ArrowProjectile>();
data.rangedAttack.worldTargetVfx.vfxPrefab = load(hitPath);
data.rangedAttack.worldTargetVfx.localScale = UnityEngine.Vector3.one;
UnityEditor.EditorUtility.SetDirty(data);
UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("SO updated");
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/f094bd06-0b03-4a28-9f75-0ca4b1e28658/scratchpad/range.txt", log.ToString());
return log.ToString();
