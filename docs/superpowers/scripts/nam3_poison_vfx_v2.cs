// Nấm pháp sư (Nam_Level_3) VFX độc v2 — user chê v1 yếu + bắn từ không khí.
// - Điểm bắn: StaffOrb (BoneFollower qua_cau, luôn bật) → con OrbMuzzle = moveArrow. (v1 gắn BoneFollower lên chính moveArrow,
//   EnemyRangedAttack tắt moveArrow giữa các lượt → follower đứng yên, đạn tách ra ở vị trí cũ.)
// - Tích phép: Poison Charge - Nam (CFXR Magical Source đổi xanh) bám quả cầu 0.4→0.9s.
// - Nhả: Poison Cast - Nam (chớp + gai xanh, to hơn).
// - Đạn PoisonOrb_NamEnemy: aura quầng + gai hội tụ, quả cầu qua_cau xoay nhanh, glow cộng, đuôi lửa độc + than xanh (CFXR2 Fireball Green).
// - Trúng Poison Hit - Nam: chớp + gai to, văng giọt độc + lửa độc, mây đầu lâu.
// ⚠ Chạy lại sẽ ghi đè chỉnh tay trên các prefab trên.
var log = new System.Text.StringBuilder();
var J = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/";
var glowSrc = J + "Impacts/Variants/CFXR Impact Glowing HDR (Green, No Flare).prefab";
var hitASrc = J + "Impacts/Variants/CFXR Hit A (Green).prefab";
var cloudSrc = J + "Eerie/CFXR2 Poison Cloud + Skulls.prefab";
var sourceSrc = J + "Misc/CFXR Magical Source.prefab";
var auraSrc = J + "Misc/CFXR2 Power Aura (Loop).prefab";
var fireSrc = J + "Fire/Variants/CFXR2 Fireball (Green).prefab";
var vfxDir = "Assets/_Game/Prefabs/Particle/Combat/Nam/";
System.Func<string, UnityEngine.GameObject> load = p => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
var toxic = new UnityEngine.Color(0.45f, 1f, 0.2f, 1f);

System.Func<UnityEngine.Color, float, UnityEngine.Color> withA = (c, a) => new UnityEngine.Color(c.r, c.g, c.b, a);
System.Action<UnityEngine.ParticleSystem, UnityEngine.Color> setColor = (ps, c) =>
{
    var m = ps.main; m.startColor = c;
};
System.Func<string, UnityEngine.Transform, UnityEngine.GameObject> addUnpacked = (src, parent) =>
{
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(load(src), parent.gameObject.scene);
    UnityEditor.PrefabUtility.UnpackPrefabInstance(go, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
    go.transform.SetParent(parent, false);
    go.SetActive(true);
    foreach (var c in go.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(c);
    foreach (var l in go.GetComponentsInChildren<UnityEngine.Light>(true)) UnityEngine.Object.DestroyImmediate(l.gameObject);
    return go;
};
// Lấy 1 particle con (không kèm con của nó) từ prefab nguồn.
System.Func<string, string, UnityEngine.Transform, string, UnityEngine.ParticleSystem> takeChild = (src, childName, parent, newName) =>
{
    var tmp = addUnpacked(src, parent);
    var t = childName == null ? tmp.transform : tmp.transform.Find(childName);
    t.SetParent(parent, false);
    for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(t.GetChild(i).gameObject);
    if (t.gameObject != tmp) UnityEngine.Object.DestroyImmediate(tmp);
    t.name = newName;
    t.localPosition = UnityEngine.Vector3.zero; t.localScale = UnityEngine.Vector3.one; t.localRotation = UnityEngine.Quaternion.identity;
    return t.GetComponent<UnityEngine.ParticleSystem>();
};
System.Action<UnityEngine.ParticleSystem> makeLoopRate = ps => { };
System.Action<UnityEngine.ParticleSystem, float> loopRate = (ps, rate) =>
{
    var m = ps.main; m.loop = true; m.duration = 1f; m.playOnAwake = true;
    var e = ps.emission; e.enabled = true; e.rateOverTime = rate; e.rateOverDistance = 0f; e.SetBursts(new UnityEngine.ParticleSystem.Burst[0]);
};
System.Action<UnityEngine.ParticleSystem, float> oneBurst = (ps, count) =>
{
    var m = ps.main; m.loop = false; m.playOnAwake = true;
    var e = ps.emission; e.enabled = true; e.rateOverTime = 0f; e.rateOverDistance = 0f;
    e.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)count) });
};
System.Action<UnityEngine.GameObject, bool, UnityEngine.ParticleSystemSimulationSpace?> finish = (root, loopAll, space) =>
{
    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var main = ps.main;
        if (space.HasValue) main.simulationSpace = space.Value;
        main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
        main.playOnAwake = true;
        if (!loopAll) main.loop = false;
    }
    foreach (var r in root.GetComponentsInChildren<UnityEngine.Renderer>(true)) r.sortingLayerName = "VFX";
    foreach (var a in root.GetComponentsInChildren<UnityEngine.AudioSource>(true)) UnityEngine.Object.DestroyImmediate(a);
};
System.Action<string, bool, UnityEngine.ParticleSystemSimulationSpace?, System.Action<UnityEngine.Transform>> build = (path, loopAll, space, fill) =>
{
    var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    var root = new UnityEngine.GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
    fill(root.transform);
    finish(root, loopAll, space);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    log.AppendLine("built " + path);
};
System.Action<UnityEngine.Transform, int> order = (t, o) => t.GetComponent<UnityEngine.Renderer>().sortingOrder = o;

// ================= 1. Tích phép (bám quả cầu, Local) =================
var chargePath = vfxDir + "Poison Charge - Nam.prefab";
build(chargePath, true, UnityEngine.ParticleSystemSimulationSpace.Local, root =>
{
    var src = addUnpacked(sourceSrc, root); src.name = "Source";
    src.transform.localScale = UnityEngine.Vector3.one * 0.9f;
    var rays = src.GetComponent<UnityEngine.ParticleSystem>(); setColor(rays, withA(toxic, 0.75f));
    var glow = src.transform.Find("Glow").GetComponent<UnityEngine.ParticleSystem>(); setColor(glow, new UnityEngine.Color(0.35f, 1f, 0.2f, 0.6f));
    var gm = glow.main; gm.startSize = 2.6f;
    var small = src.transform.Find("Small glows").GetComponent<UnityEngine.ParticleSystem>(); setColor(small, new UnityEngine.Color(0.7f, 1f, 0.4f, 0.8f));
    var stars = takeChild(auraSrc, "Stars", root, "Stars"); setColor(stars, new UnityEngine.Color(0.6f, 1f, 0.35f, 0.9f));
    var sm = stars.main; sm.startSizeMultiplier = 0.22f;
    loopRate(stars, 30f);
});

// ================= 2. Nhả đạn =================
var castPath = vfxDir + "Poison Cast - Nam.prefab";
build(castPath, false, UnityEngine.ParticleSystemSimulationSpace.World, root =>
{
    var glow = addUnpacked(glowSrc, root); glow.name = "Flash"; glow.transform.localScale = UnityEngine.Vector3.one * 0.85f;
    var spikes = addUnpacked(hitASrc, root); spikes.name = "Spikes"; spikes.transform.localScale = UnityEngine.Vector3.one * 0.9f;
});

// ================= 3. Đạn PoisonOrb_NamEnemy (giữ root + ArrowProjectile, dựng lại con) =================
var orbPath = "Assets/_Game/Prefabs/Arrow/PoisonOrb_NamEnemy.prefab";
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(orbPath);
    var rt = root.transform;
    var ball = rt.Find("OrbShell/Ball");
    if (ball == null) ball = rt.Find("Core");
    ball.SetParent(rt, true); ball.name = "Core";
    for (int i = rt.childCount - 1; i >= 0; i--) if (rt.GetChild(i) != ball) UnityEngine.Object.DestroyImmediate(rt.GetChild(i).gameObject);
    ball.localPosition = UnityEngine.Vector3.zero; ball.localScale = UnityEngine.Vector3.one * 4.3f;
    var bps = ball.GetComponent<UnityEngine.ParticleSystem>();
    var rotL = bps.rotationOverLifetime; rotL.enabled = true; rotL.z = new UnityEngine.ParticleSystem.MinMaxCurve(-760f * UnityEngine.Mathf.Deg2Rad);
    var sol = bps.sizeOverLifetime; sol.enabled = true;
    var pulse = new UnityEngine.AnimationCurve();
    for (int k = 0; k <= 20; k++) { float x = k / 20f; pulse.AddKey(x, 1f + 0.08f * UnityEngine.Mathf.Sin(x * 5f * 2f * UnityEngine.Mathf.PI * 3f)); }
    sol.size = new UnityEngine.ParticleSystem.MinMaxCurve(1f, pulse);

    var aura = takeChild(auraSrc, "Circles", rt, "Aura");
    setColor(aura, new UnityEngine.Color(0.3f, 1f, 0.15f, 0.65f));
    var am = aura.main; am.startLifetime = 0.45f; am.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(2.4f, 2.9f);
    loopRate(aura, 9f);

    var spikes = takeChild(auraSrc, null, rt, "AuraSpikes");
    setColor(spikes, new UnityEngine.Color(0.5f, 1f, 0.3f, 0.85f));
    spikes.transform.localScale = UnityEngine.Vector3.one * 0.75f;
    loopRate(spikes, 45f);

    var cg = takeChild(glowSrc, "Glow", rt, "CoreGlow");
    setColor(cg, new UnityEngine.Color(0.45f, 1f, 0.3f, 0.45f));
    var cgm = cg.main; cgm.startLifetime = 0.3f; cgm.startSize = 2.3f;
    loopRate(cg, 14f);

    var fire = addUnpacked(fireSrc, rt); fire.name = "ToxicFlame";
    var flame = fire.GetComponent<UnityEngine.ParticleSystem>();
    var fm = flame.main; fm.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
    fm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.25f, 0.4f); fm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(1.1f, 1.6f);
    var fe = flame.emission; fe.rateOverTime = 20f; fe.rateOverDistance = 9f;
    var wc = fire.transform.Find("White Center").GetComponent<UnityEngine.ParticleSystem>();
    var wm = wc.main; wm.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World; wm.startSize = 1.0f;
    var we = wc.emission; we.rateOverTime = 10f; we.rateOverDistance = 5f;
    var ember = fire.transform.Find("Ember").GetComponent<UnityEngine.ParticleSystem>();
    var em = ember.main; em.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World; em.startSizeMultiplier = 0.22f;
    var trailEmber = fire.transform.Find("Trail Ember").GetComponent<UnityEngine.ParticleSystem>();
    var tee = trailEmber.emission; tee.rateOverDistance = 4f;
    var tem = trailEmber.main; tem.startSizeMultiplier = 0.3f; tem.gravityModifier = 0.6f;

    finish(root, true, null);
    order(aura.transform, 0); order(spikes.transform, 1);
    order(flame.transform, 2); order(wc.transform, 3); order(trailEmber.transform, 3); order(ember.transform, 6);
    order(ball, 4); order(cg.transform, 5);

    var ap = root.GetComponent<HeroTower.Player.ArrowProjectile>();
    var apSo = new UnityEditor.SerializedObject(ap);
    apSo.FindProperty("flySpeed").floatValue = 26f;
    apSo.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, orbPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine("rebuilt " + orbPath);
}

// ================= 4. Trúng (giữ GUID/fileID root) =================
build(vfxDir + "Poison Hit - Nam.prefab", false, UnityEngine.ParticleSystemSimulationSpace.World, root =>
{
    var core = addUnpacked(glowSrc, root); core.name = "Core"; core.transform.localScale = UnityEngine.Vector3.one * 1.3f;
    var spikes = addUnpacked(hitASrc, root); spikes.name = "Spikes"; spikes.transform.localScale = UnityEngine.Vector3.one * 1.4f;

    var flame = takeChild(fireSrc, null, root, "FlameBurst");
    oneBurst(flame, 12f);
    var fm = flame.main; fm.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(2f, 4.5f); fm.startSize = new UnityEngine.ParticleSystem.MinMaxCurve(1.2f, 2f);
    fm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.35f, 0.55f);
    var fsh = flame.shape; fsh.enabled = true; fsh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; fsh.radius = 0.3f; fsh.rotation = UnityEngine.Vector3.zero;

    var drops = takeChild(fireSrc, "Ember", root, "Droplets");
    oneBurst(drops, 26f);
    var dm = drops.main; dm.startSpeed = new UnityEngine.ParticleSystem.MinMaxCurve(6f, 11f); dm.gravityModifier = 1.8f;
    dm.startLifetime = new UnityEngine.ParticleSystem.MinMaxCurve(0.45f, 0.75f); dm.startSizeMultiplier = 0.35f;
    var dsh = drops.shape; dsh.enabled = true; dsh.shapeType = UnityEngine.ParticleSystemShapeType.Circle; dsh.radius = 0.2f; dsh.rotation = UnityEngine.Vector3.zero;

    var cloud = addUnpacked(cloudSrc, root); cloud.name = "PoisonCloud";
    cloud.transform.localScale = UnityEngine.Vector3.one * 0.7f;
    cloud.transform.localPosition = new UnityEngine.Vector3(0f, 0.3f, 0f);
    foreach (var ps in cloud.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var m = ps.main; m.startLifetimeMultiplier *= 0.8f; m.startDelay = 0.06f;
    }
    order(core.transform, 5); order(spikes.transform, 6);
});

// ================= 5. Prefab quái: OrbMuzzle =================
var enemyPath = "Assets/_Game/Prefabs/Enemies/Nam_Level_3.prefab";
{
    var e = UnityEditor.PrefabUtility.LoadPrefabContents(enemyPath);
    var orb = e.transform.Find("Model/StaffOrb");
    var muzzle = orb.Find("OrbMuzzle");
    if (muzzle == null) { muzzle = new UnityEngine.GameObject("OrbMuzzle").transform; muzzle.SetParent(orb, false); }
    muzzle.localPosition = UnityEngine.Vector3.zero;
    orb.gameObject.SetActive(true);
    var raSo = new UnityEditor.SerializedObject(e.GetComponent<HeroTower.Entities.EnemyRangedAttack>());
    raSo.FindProperty("moveArrow").objectReferenceValue = muzzle;
    raSo.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(e, enemyPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(e);
    log.AppendLine("moveArrow = StaffOrb/OrbMuzzle");
}

// ================= 6. SO =================
var data = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>("Assets/_Game/Data/Configs/Enemies/Enemy_Nam_3.asset");
data.attackVFXs.Clear();
data.attackVFXs.Add(new HeroTower.Entities.EnemyAttackVFXConfig { vfxPrefab = load(chargePath), delay = 0.4f, autoStopDelay = 0.5f, attachToBowAnchor = true, localScale = UnityEngine.Vector3.one });
data.attackVFXs.Add(new HeroTower.Entities.EnemyAttackVFXConfig { vfxPrefab = load(castPath), delay = 0.9f, autoStopDelay = 1.0f, attachToBowAnchor = true, localScale = UnityEngine.Vector3.one });
data.rangedAttack.projectilePrefab = load(orbPath).GetComponent<HeroTower.Player.ArrowProjectile>();
UnityEditor.EditorUtility.SetDirty(data);
UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("SO updated");
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/f094bd06-0b03-4a28-9f75-0ca4b1e28658/scratchpad/v2.txt", log.ToString());
return log.ToString();
