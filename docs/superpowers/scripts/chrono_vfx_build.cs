// Gắn VFX Chrono Knight (idempotent). Spec: specs/2026-12-01-chrono-knight-skin.md (mục VFX).
var log = new System.Text.StringBuilder();
const string PsDir = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/";
const string MatDir = PsDir + "Materials/";
const string DataDir = "Assets/_Game/Data/Configs/Hero/ChronoKnight/";
const string PrefabPath = "Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab";
System.Func<string, UnityEngine.GameObject> P = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(PsDir + n + ".prefab");
System.Func<string, UnityEngine.Material> M = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(MatDir + n + ".mat");

// 1) Tắt Particle System mặc định ở gốc các prefab (không material, phát 10 hạt/s).
foreach (var f in System.IO.Directory.GetFiles(PsDir, "*.prefab"))
{
    var path = f.Replace("\\", "/");
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    var ps = root.GetComponent<UnityEngine.ParticleSystem>();
    var r = root.GetComponent<UnityEngine.ParticleSystemRenderer>();
    bool changed = false;
    if (ps != null && (r == null || r.sharedMaterial == null))
    {
        var em = ps.emission;
        if (em.enabled || em.rateOverTimeMultiplier > 0f) { em.enabled = false; em.rateOverTimeMultiplier = 0f; changed = true; }
        if (r != null && r.enabled) { r.enabled = false; changed = true; }
    }
    if (changed) UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine("root off " + System.IO.Path.GetFileName(path) + " changed=" + changed);
}

// 2) eff_ban_sung3_InGame: bỏ phần nổ cố định ở x=4.2 (vet_no lo phần trúng trên quái).
var bs3Path = PsDir + "eff_ban_sung3_InGame.prefab";
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(bs3Path) == null)
    UnityEditor.AssetDatabase.CopyAsset(PsDir + "eff_ban_sung3.prefab", bs3Path);
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(bs3Path);
    foreach (var n in new[] { "Impact flash", "Impact sparks", "Electric vortex", "Ground fissure", "Ground ripple", "Crackling dome" })
    {
        var c = root.transform.Find(n);
        if (c != null) UnityEngine.Object.DestroyImmediate(c.gameObject);
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, bs3Path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}

// 3) Đạn: copy Ice_ProjectileFly (giữ ArrowProjectile), thay hình = particle Shot_Orb / Gun_Bolt.
System.Func<string, UnityEngine.Material, UnityEngine.Vector2, UnityEngine.Material, float, UnityEngine.GameObject> makeBullet = (name, mat, size, glowMat, glowSize) =>
{
    var path = PsDir + name + ".prefab";
    if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path) == null)
        UnityEditor.AssetDatabase.CopyAsset("Assets/_Game/Prefabs/Arrow/Ice_ProjectileFly.prefab", path);
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    root.name = name;
    for (int i = root.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
    System.Action<string, UnityEngine.Material, UnityEngine.Vector2, float, int> layer = (ln, lm, sz, alpha, order) =>
    {
        var go = new UnityEngine.GameObject(ln);
        go.transform.SetParent(root.transform, false);
        var ps = go.AddComponent<UnityEngine.ParticleSystem>();
        ps.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.5f; main.loop = true; main.startLifetime = 0.5f; main.startSpeed = 0f;
        main.startSize3D = true; main.startSizeX = sz.x; main.startSizeY = sz.y; main.startSizeZ = 1f;
        main.startColor = new UnityEngine.Color(1f, 1f, 1f, alpha);
        main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.Local;
        main.scalingMode = UnityEngine.ParticleSystemScalingMode.Hierarchy;
        main.playOnAwake = true; main.maxParticles = 2;
        var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new UnityEngine.ParticleSystem.Burst(0f, 1) });
        var sh = ps.shape; sh.enabled = false;
        var r = go.GetComponent<UnityEngine.ParticleSystemRenderer>();
        r.sharedMaterial = lm; r.renderMode = UnityEngine.ParticleSystemRenderMode.Billboard;
        r.alignment = UnityEngine.ParticleSystemRenderSpace.Local;
        r.sortingLayerName = "VFX"; r.sortingOrder = order;
    };
    layer("Glow", glowMat, new UnityEngine.Vector2(glowSize, glowSize), 0.6f, 5);
    layer("Core", mat, size, 1f, 6);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
};
var bullet = makeBullet("Chrono_Bullet", M("Shot_Orb_Add"), new UnityEngine.Vector2(1.2f, 0.72f), M("Soft_Glow_Add"), 0.9f);
var bulletFinal = makeBullet("Chrono_Bullet_Final", M("Gun_Bolt_Add"), new UnityEngine.Vector2(2.6f, 1.02f), M("Soft_Glow_Add"), 1.6f);
var bulletProj = bullet.GetComponent<HeroTower.Player.ArrowProjectile>();
var bulletFinalProj = bulletFinal.GetComponent<HeroTower.Player.ArrowProjectile>();
log.AppendLine("bullets " + (bulletProj != null) + " " + (bulletFinalProj != null));

// 4) Data vũ khí.
System.Func<UnityEngine.GameObject, bool, HeroTower.Entities.WeaponAttackVFXEvent> muzzleVfx = (prefab, attach) =>
    new HeroTower.Entities.WeaponAttackVFXEvent { vfxPrefab = prefab, attachToBowAnchor = attach, localScale = UnityEngine.Vector3.one };
var hitVfx = P("vet_no");
System.Action<HeroTower.Entities.WeaponAttackStep, UnityEngine.GameObject, UnityEngine.GameObject> setGunStep = (step, releaseVfx, finalVfx) =>
{
    step.vfxEvents.Clear();
    step.worldTargetVfxEvents.Clear();
    step.releaseVfxEvents.Clear();
    step.releaseVfxEvents.Add(muzzleVfx(releaseVfx, true));
    step.finalReleaseVfxEvents.Clear();
    if (finalVfx != null) step.finalReleaseVfxEvents.Add(muzzleVfx(finalVfx, true));
    step.flyArrowPrefabOverride = null;
    foreach (var h in step.hitEvents) h.hitVfxPrefab = hitVfx;
    if (step.finalShotHit != null) step.finalShotHit.hitVfxPrefab = hitVfx;
    step.finalShotArrowPrefab = step.hasFinalShot ? bulletFinalProj : null;
};
for (int i = 1; i <= 3; i++)
{
    var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(DataDir + "Weapon_Gun_" + i + "_Chrono.asset");
    w.flyArrowPrefab = bulletProj;
    w.attackA.flyArrowPrefabOverride = null; w.attackB.flyArrowPrefabOverride = null; w.attackC.flyArrowPrefabOverride = null; w.attackTrap.flyArrowPrefabOverride = null;
    setGunStep(w.attackA.steps[0], P("eff_attack1"), null);
    setGunStep(w.attackTrap.steps[0], P("eff_attack1"), null);
    setGunStep(w.attackB.steps[0], P("eff_attack2"), null);
    setGunStep(w.attackC.steps[0], P("eff_attack2"), P("eff_ban_sung3_InGame"));
    UnityEditor.EditorUtility.SetDirty(w);
}
for (int i = 1; i <= 3; i++)
{
    var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(DataDir + "Weapon_Sword_" + i + "_Chrono.asset");
    foreach (var seq in new[] { w.attackA, w.attackB, w.attackC, w.attackChest, w.attackTrap })
    {
        if (seq == null || seq.steps == null) continue;
        foreach (var st in seq.steps)
        {
            UnityEngine.GameObject fx = st.animationName == "sword_attacks_1" ? P("eff_combo_sword_attacks")
                : st.animationName == "sword_attacks_3" ? P("eff_sword_attacks_3") : null;
            if (fx == null) continue;
            st.vfxEvents.Clear();
            st.vfxEvents.Add(new HeroTower.Entities.WeaponAttackVFXEvent { vfxPrefab = fx, localScale = UnityEngine.Vector3.one });
        }
    }
    UnityEditor.EditorUtility.SetDirty(w);
}

// 5) Prefab hero: VFX tầm xa bám nòng súng + lửa cánh khi bay.
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(PrefabPath);
    var sa = root.GetComponent<Spine.Unity.SkeletonAnimation>();
    var tip = root.transform.Find("GunMuzzle/Tip");
    var view = root.GetComponent<HeroTower.Hero.HeroModelView>();
    var vso = new UnityEditor.SerializedObject(view);
    vso.FindProperty("bowVfxAnchor").objectReferenceValue = tip;
    vso.ApplyModifiedPropertiesWithoutUndo();

    var targets = new System.Collections.Generic.List<UnityEngine.GameObject>();
    foreach (var (n, bone) in new[] { ("WingVfx_Front", "swing"), ("WingVfx_Back", "swing2") })
    {
        var t = root.transform.Find(n);
        if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
        var go = new UnityEngine.GameObject(n);
        go.transform.SetParent(root.transform, false);
        var bf = go.AddComponent<Spine.Unity.BoneFollower>();
        bf.skeletonRenderer = sa; bf.boneName = bone; bf.followBoneRotation = false; bf.followSkeletonFlip = true;
        bf.Initialize();
        foreach (var fx in new[] { "phan_luc_canh", "phan_luc_canh2" })
        {
            var inst = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(P(fx), go.transform);
            inst.transform.localPosition = UnityEngine.Vector3.zero;
        }
        targets.Add(go);
    }
    var toggle = root.GetComponent<HeroTower.Hero.SpineAnimationActiveObjects>() ?? root.AddComponent<HeroTower.Hero.SpineAnimationActiveObjects>();
    var tso = new UnityEditor.SerializedObject(toggle);
    tso.FindProperty("skeletonAnimation").objectReferenceValue = sa;
    var anims = tso.FindProperty("animations"); anims.arraySize = 1; anims.GetArrayElementAtIndex(0).stringValue = "anim_vk_moi/fly";
    var tl = tso.FindProperty("targets"); tl.arraySize = targets.Count;
    for (int i = 0; i < targets.Count; i++) tl.GetArrayElementAtIndex(i).objectReferenceValue = targets[i];
    tso.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}
UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\chrono_vfx_build.txt", log.ToString());
return "ok";
