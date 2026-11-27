// ⚠ Sau khi chạy lại script này phải chạy tiếp bossnam_hit_split.cs (tách chớp trúng ra Boss Root Hit - Nam).
// Boss Nấm (boss_nam_map5) — VFX giai đoạn 1 theo demo user: nhảy lên (0.3s), đáp đất (1.167s, event quai_nho), quất rễ (1.567s).
// Ghép từ particle CFXR (bản gốc làm cho 3D top-down nên dựng lại shape/hướng cho góc nhìn ngang).
// Toạ độ = local của SlotVFX (con của Model scale 1.3): đất y = 0, boss quay mặt -X, rễ duỗi tới x ≈ -20.5 ở y ≈ 1–3.
// Gắn vào Boss_Nam + Enemy_Nam_Weakened Boss: attackVFXs = [Jump 0.3, Slam 1.167, Root 1.567], hit 1.17 → 1.6 (rễ chạm hero).
// Prefab: EnemySpineAnimator.impactEventName = "quai_nho" (rung camera BossSmash lúc đáp).
// ⚠ Chạy lại sẽ ghi đè chỉnh tay trên 3 prefab Boss* - Nam.
var log = new System.Text.StringBuilder();
var J = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/";
var raySrc = J + "Misc/CFXR Magical Source.prefab";
var fireSrc = J + "Fire/CFXR2 Fireball.prefab";
var glowSrc = J + "Impacts/Variants/CFXR Impact Glowing HDR (Orange).prefab";
var greenGlowSrc = J + "Impacts/Variants/CFXR Impact Glowing HDR (Green, No Flare).prefab";
var hitASrc = J + "Impacts/Variants/CFXR Hit A (Green).prefab";
var smokeSrc = "Assets/_Game/Prefabs/Particle/CFXR Smoke Poof Variant.prefab";
var debrisSrc = J + "Impacts/Variants/CFXR2 Debris Hit (Unlit, Wide).prefab";
var wallSrc = J + "Fire/Variants/CFXR2 Firewall C (Green).prefab";
var vfxDir = "Assets/_Game/Prefabs/Particle/Combat/Nam/";
System.Func<string, UnityEngine.GameObject> load = p => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
System.Func<UnityEngine.Color, float, UnityEngine.Color> withA = (c, a) => new UnityEngine.Color(c.r, c.g, c.b, a);
System.Func<float, float, UnityEngine.ParticleSystem.MinMaxCurve> R = (a, b) => new UnityEngine.ParticleSystem.MinMaxCurve(a, b);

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
// Lấy 1 particle (không kèm con), reset transform.
System.Func<string, string, UnityEngine.Transform, string, UnityEngine.ParticleSystem> take = (src, childName, parent, newName) =>
{
    var tmp = addUnpacked(src, parent);
    var t = childName == null ? tmp.transform : tmp.transform.Find(childName);
    t.SetParent(parent, false);
    for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(t.GetChild(i).gameObject);
    if (t.gameObject != tmp) UnityEngine.Object.DestroyImmediate(tmp);
    t.name = newName;
    t.localPosition = UnityEngine.Vector3.zero; t.localScale = UnityEngine.Vector3.one; t.localRotation = UnityEngine.Quaternion.identity;
    var ps = t.GetComponent<UnityEngine.ParticleSystem>();
    var vel = ps.velocityOverLifetime; vel.enabled = false;
    return ps;
};
System.Action<UnityEngine.ParticleSystem, float, float> burst = (ps, delay, count) =>
{
    var m = ps.main; m.loop = false; m.duration = 1f; m.startDelay = delay;
    var e = ps.emission; e.enabled = true; e.rateOverTime = 0f; e.rateOverDistance = 0f;
    e.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, (short)count) });
};
System.Action<UnityEngine.ParticleSystem, float, float, float> stream = (ps, delay, duration, rate) =>
{
    var m = ps.main; m.loop = false; m.duration = duration; m.startDelay = delay;
    var e = ps.emission; e.enabled = true; e.rateOverTime = rate; e.rateOverDistance = 0f; e.SetBursts(new UnityEngine.ParticleSystem.Burst[0]);
};
// Hình nón bắn lên (+Y). angle 0 = thẳng đứng.
System.Action<UnityEngine.ParticleSystem, float, float> coneUp = (ps, angle, radius) =>
{
    var s = ps.shape; s.enabled = true; s.shapeType = UnityEngine.ParticleSystemShapeType.Cone;
    s.angle = angle; s.radius = radius; s.rotation = new UnityEngine.Vector3(-90f, 0f, 0f); s.scale = UnityEngine.Vector3.one; s.position = UnityEngine.Vector3.zero;
};
System.Action<UnityEngine.ParticleSystem, UnityEngine.Vector3, UnityEngine.Vector3> box = (ps, center, size) =>
{
    var s = ps.shape; s.enabled = true; s.shapeType = UnityEngine.ParticleSystemShapeType.Box;
    s.position = center; s.scale = size; s.rotation = UnityEngine.Vector3.zero;
};
System.Action<UnityEngine.ParticleSystem, float, float, float, float, float, float, UnityEngine.Color, float> look = (ps, s0, s1, l0, l1, v0, v1, col, grav) =>
{
    var m = ps.main;
    m.startSize = R(s0, s1); m.startLifetime = R(l0, l1); m.startSpeed = R(v0, v1); m.startColor = col; m.gravityModifier = grav;
};
System.Action<UnityEngine.ParticleSystem, UnityEngine.ParticleSystem.MinMaxCurve, UnityEngine.ParticleSystem.MinMaxCurve> vel2 = (ps, x, y) =>
{
    var v = ps.velocityOverLifetime; v.enabled = true; v.space = UnityEngine.ParticleSystemSimulationSpace.Local;
    v.x = x; v.y = y; v.z = new UnityEngine.ParticleSystem.MinMaxCurve(0f, 0f);
};
System.Action<UnityEngine.GameObject> finish = root =>
{
    foreach (var ps in root.GetComponentsInChildren<UnityEngine.ParticleSystem>(true))
    {
        var m = ps.main; m.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy; m.playOnAwake = true; m.loop = false;
        if (m.simulationSpace != UnityEngine.ParticleSystemSimulationSpace.Local) m.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World;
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
System.Action<UnityEngine.Component, int> order = (c, o) => c.GetComponent<UnityEngine.Renderer>().sortingOrder = o;

var gold = new UnityEngine.Color(1f, 0.78f, 0.3f, 1f);
var orange = new UnityEngine.Color(1f, 0.55f, 0.15f, 1f);
var dirt = new UnityEngine.Color(0.66f, 0.52f, 0.38f, 0.9f);
var rock = new UnityEngine.Color(0.5f, 0.36f, 0.24f, 1f);
var toxic = new UnityEngine.Color(0.55f, 1f, 0.2f, 1f);

// ================= 1. NHẢY LÊN (attackVFX delay 0.3) =================
var jumpPath = vfxDir + "Boss Jump - Nam.prefab";
build(jumpPath, root =>
{
    var dust = take(smokeSrc, null, root, "Dust");
    burst(dust, 0f, 10); box(dust, new UnityEngine.Vector3(0f, 0.3f, 0f), new UnityEngine.Vector3(5f, 0.2f, 0.1f));
    look(dust, 2f, 3.2f, 0.6f, 0.9f, 0f, 0f, dirt, -0.1f);
    vel2(dust, R(-5f, 5f), R(0.5f, 2f)); order(dust, 1);

    var streaks = take(raySrc, null, root, "RisingStreaks");
    stream(streaks, 0.05f, 0.55f, 40f); box(streaks, new UnityEngine.Vector3(0f, 1.5f, 0f), new UnityEngine.Vector3(5f, 3f, 0.1f));
    look(streaks, 0.35f, 0.6f, 0.2f, 0.32f, 0f, 0f, withA(gold, 0.85f), 0f);
    vel2(streaks, R(-0.5f, 0.5f), R(24f, 36f)); order(streaks, 2);

    var pebbles = take(debrisSrc, null, root, "Pebbles");
    burst(pebbles, 0f, 8); coneUp(pebbles, 40f, 1.5f);
    look(pebbles, 0.25f, 0.45f, 0.7f, 1f, 7f, 11f, rock, 2.5f); order(pebbles, 3);
});

// ================= 2. ĐÁP ĐẤT (attackVFX delay 1.167) =================
var slamPath = vfxDir + "Boss Slam - Nam.prefab";
build(slamPath, root =>
{
    var flash = take(glowSrc, "Glow", root, "Flash");
    burst(flash, 0f, 1); flash.transform.localPosition = new UnityEngine.Vector3(0f, 1f, 0f);
    look(flash, 9f, 9f, 0.22f, 0.22f, 0f, 0f, new UnityEngine.Color(1f, 0.85f, 0.45f, 0.9f), 0f); order(flash, 6);

    var ring = take(glowSrc, "Ring", root, "Shockwave");
    burst(ring, 0f, 1); ring.transform.localPosition = new UnityEngine.Vector3(0f, 0.3f, 0f);
    ring.transform.localRotation = UnityEngine.Quaternion.Euler(72f, 0f, 0f);
    look(ring, 13f, 13f, 0.45f, 0.45f, 0f, 0f, gold, 0f); order(ring, 2);

    var rays = take(raySrc, null, root, "LightRays");
    burst(rays, 0f, 24); coneUp(rays, 58f, 1.8f);
    look(rays, 0.55f, 0.95f, 0.22f, 0.38f, 20f, 34f, gold, 0f); order(rays, 5);

    var sparks = take(fireSrc, "Ember", root, "Sparks");
    burst(sparks, 0f, 32); coneUp(sparks, 65f, 1.5f);
    look(sparks, 0.25f, 0.45f, 0.5f, 0.9f, 12f, 22f, orange, 2.5f); order(sparks, 6);

    var dust = take(smokeSrc, null, root, "Dust");
    burst(dust, 0.02f, 16); box(dust, new UnityEngine.Vector3(0f, 0.4f, 0f), new UnityEngine.Vector3(7f, 0.3f, 0.1f));
    look(dust, 2.6f, 4f, 0.7f, 1.1f, 0f, 0f, dirt, -0.1f);
    vel2(dust, R(-7f, 7f), R(0.5f, 2.5f)); order(dust, 1);

    var debris = take(debrisSrc, null, root, "Debris");
    burst(debris, 0f, 20); coneUp(debris, 60f, 2f);
    look(debris, 0.35f, 0.75f, 0.9f, 1.3f, 10f, 18f, rock, 3f); order(debris, 4);
});

// ================= 3. QUẤT RỄ (attackVFX delay 1.567) — rễ duỗi về -X =================
var rootPath = vfxDir + "Boss Root Lash - Nam.prefab";
build(rootPath, root =>
{
    var wall = addUnpacked(wallSrc, root); wall.name = "ToxicFlames";
    wall.transform.localPosition = new UnityEngine.Vector3(-10f, 1.3f, 0f);
    var wps = wall.GetComponent<UnityEngine.ParticleSystem>();
    stream(wps, 0f, 0.35f, 170f);
    var ws = wps.shape; ws.radius = 9.5f;
    var wm = wps.main; wm.startLifetime = R(0.35f, 0.55f); wm.startSizeMultiplier = 1.3f;
    var we = wall.transform.Find("Ember").GetComponent<UnityEngine.ParticleSystem>();
    stream(we, 0f, 0.35f, 120f);
    var wes = we.shape; wes.scale = new UnityEngine.Vector3(19f, 1.2f, 1f);
    order(wps, 2); order(we, 3);

    var streaks = take(raySrc, null, root, "EnergyStreaks");
    stream(streaks, 0f, 0.3f, 150f); box(streaks, new UnityEngine.Vector3(-9f, 2f, 0f), new UnityEngine.Vector3(17f, 1.6f, 0.1f));
    look(streaks, 0.35f, 0.6f, 0.15f, 0.28f, 0f, 0f, withA(toxic, 0.9f), 0f);
    vel2(streaks, R(-38f, -24f), R(-0.5f, 0.5f)); order(streaks, 4);

    var hit = addUnpacked(greenGlowSrc, root); hit.name = "HeroHit";
    hit.transform.localPosition = new UnityEngine.Vector3(-6.2f, 1.6f, 0f); hit.transform.localScale = UnityEngine.Vector3.one * 1.1f;
    foreach (var ps in hit.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) { var m = ps.main; m.startDelay = 0.03f; }
    var spikes = addUnpacked(hitASrc, root); spikes.name = "HeroHitSpikes";
    spikes.transform.localPosition = new UnityEngine.Vector3(-6.2f, 1.6f, 0f); spikes.transform.localScale = UnityEngine.Vector3.one * 1.2f;
    foreach (var ps in spikes.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) { var m = ps.main; m.startDelay = 0.03f; }
    foreach (var r in hit.GetComponentsInChildren<UnityEngine.Renderer>(true)) r.sortingOrder = 6;
    foreach (var r in spikes.GetComponentsInChildren<UnityEngine.Renderer>(true)) r.sortingOrder = 7;
});

// ================= 4. Prefab: rung camera lúc đáp =================
foreach (var prefabPath in new[] { "Assets/_Game/Prefabs/Boss/Boss_Nam.prefab", "Assets/_Game/Prefabs/Enemies/Enemy_Nam_Weakened Boss.prefab" })
{
    var e = UnityEditor.PrefabUtility.LoadPrefabContents(prefabPath);
    var anim = e.GetComponentInChildren<HeroTower.Entities.EnemySpineAnimator>(true);
    var so = new UnityEditor.SerializedObject(anim);
    so.FindProperty("impactEventName").stringValue = "quai_nho";
    so.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(e, prefabPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(e);
    log.AppendLine("impactEventName quai_nho → " + prefabPath);
}

// ================= 5. SO =================
foreach (var soPath in new[] { "Assets/_Game/Data/Configs/Boss/Boss_Nam.asset", "Assets/_Game/Data/Configs/Enemies/Enemy_Nam_Weakened Boss.asset" })
{
    var data = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>(soPath);
    log.AppendLine(soPath + " old vfx=" + data.attackVFXs.Count + " oldHit=" + data.attackHitEvents[0].delay);
    data.attackVFXs.Clear();
    data.attackVFXs.Add(new HeroTower.Entities.EnemyAttackVFXConfig { vfxPrefab = load(jumpPath), delay = 0.3f, autoStopDelay = 1.5f, localScale = UnityEngine.Vector3.one });
    data.attackVFXs.Add(new HeroTower.Entities.EnemyAttackVFXConfig { vfxPrefab = load(slamPath), delay = 1.167f, autoStopDelay = 2f, localScale = UnityEngine.Vector3.one });
    data.attackVFXs.Add(new HeroTower.Entities.EnemyAttackVFXConfig { vfxPrefab = load(rootPath), delay = 1.567f, autoStopDelay = 1.2f, localScale = UnityEngine.Vector3.one });
    data.attackHitEvents[0].delay = 1.6f;
    UnityEditor.EditorUtility.SetDirty(data);
}
UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/faa43cde-d71d-4333-bee3-09f4760d54e6/scratchpad/boss.txt", log.ToString());
return log.ToString();
