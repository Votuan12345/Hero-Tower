// Bộ quái Nấm (theme 5): tạo 9 EnemyDataSO (copy từ bản Goblin tương ứng), chỉnh prefab, thêm Addressable.
// Chạy: unity command eval_file <file>. SO đã có thì bỏ qua (không ghi đè số user đã chỉnh). Prefab chỉnh idempotent.
var log = new System.Text.StringBuilder();
var en = "Assets/_Game/Data/Configs/Enemies/";
var bo = "Assets/_Game/Data/Configs/Boss/";
var pe = "Assets/_Game/Prefabs/Enemies/";
var pb = "Assets/_Game/Prefabs/Boss/";
var vfx = "Assets/_Game/Prefabs/Particle/Combat/Nam/";
var arrow = "Assets/_Game/Prefabs/Arrow/";
System.Func<string, UnityEngine.GameObject> go = p => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
System.Func<string, HeroTower.Player.ArrowProjectile> proj = p => go(p).GetComponent<HeroTower.Player.ArrowProjectile>();

// ---------- Prefab ----------
System.Func<UnityEngine.Transform, string, UnityEngine.Vector3, UnityEngine.Transform> ensureChild = (parent, name, pos) =>
{
    var t = parent.Find(name);
    if (t == null) { t = new UnityEngine.GameObject(name).transform; t.SetParent(parent, false); }
    t.localPosition = pos; t.localRotation = UnityEngine.Quaternion.identity; t.localScale = UnityEngine.Vector3.one;
    return t;
};
System.Action<string, string, System.Action<UnityEngine.GameObject>> editPrefab = (path, fightAnim, extra) =>
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    root.transform.localPosition = UnityEngine.Vector3.zero;
    if (fightAnim != null)
    {
        var anim = root.GetComponentInChildren<HeroTower.Entities.EnemySpineAnimator>(true);
        var so = new UnityEditor.SerializedObject(anim);
        so.FindProperty("fightAnimation").stringValue = fightAnim;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    extra?.Invoke(root);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine("prefab " + path);
};
System.Action<UnityEngine.GameObject, UnityEngine.Vector3, UnityEngine.Vector3?> setupRanged = (root, flyPos, idlePos) =>
{
    var model = root.transform.Find("Model");
    var ra = root.GetComponent<HeroTower.Entities.EnemyRangedAttack>() ?? root.AddComponent<HeroTower.Entities.EnemyRangedAttack>();
    var fly = ensureChild(model, "ArrowFlySpawn", idlePos.HasValue ? UnityEngine.Vector3.zero : flyPos);
    UnityEngine.GameObject idle = null;
    if (idlePos.HasValue)
    {
        idle = ensureChild(model, "ArrowIdle", idlePos.Value).gameObject;
        idle.SetActive(false);
    }
    var so = new UnityEditor.SerializedObject(ra);
    so.FindProperty("idleArrow").objectReferenceValue = idle;
    so.FindProperty("moveArrow").objectReferenceValue = fly;
    so.FindProperty("flyArrowPos").vector3Value = UnityEngine.Vector3.zero;
    so.FindProperty("aimController").objectReferenceValue = null;
    so.ApplyModifiedPropertiesWithoutUndo();
};

editPrefab(pe + "Nam_Level_1.prefab", null, null);
editPrefab(pe + "Nam_Level_2.prefab", null, r => setupRanged(r, new UnityEngine.Vector3(-1.9f, 2.0f, 0f), null));
editPrefab(pe + "Nam_Level_3.prefab", "fight_khong_effect", r => setupRanged(r, new UnityEngine.Vector3(0.45f, 6.63f, 0f), null));
editPrefab(pe + "Nam_Range.prefab", null, r => setupRanged(r, UnityEngine.Vector3.zero, new UnityEngine.Vector3(-0.61f, 6.4f, 0f)));
editPrefab(pe + "Nam_Bomber.prefab", null, null);
editPrefab(pe + "Enemy_Nam_Weakened Boss.prefab", null, null);
editPrefab(pb + "Boss_Nam.prefab", null, null);
editPrefab(pb + "MiniBoss_Nam_Level_2.prefab", null, null);
editPrefab(pb + "MiniBoss_Nam_Level_3.prefab", "fight_khong_effect", r => setupRanged(r, new UnityEngine.Vector3(0.45f, 6.63f, 0f), null));

// ---------- Addressables ----------
var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
var template = settings.FindGroup("Goblin_Level_2");
System.Func<string, UnityEditor.AddressableAssets.Settings.AddressableAssetGroup> group = name =>
    settings.FindGroup(name) ?? settings.CreateGroup(name, false, false, true, template.Schemas);
System.Action<string, string> addr = (prefabPath, groupName) =>
{
    var guid = UnityEditor.AssetDatabase.AssetPathToGUID(prefabPath);
    var e = settings.CreateOrMoveEntry(guid, group(groupName), false, false);
    e.address = System.IO.Path.GetFileNameWithoutExtension(prefabPath);
    log.AppendLine("addr " + e.address + " -> " + groupName);
};
addr(pe + "Nam_Level_1.prefab", "Enemy_Shared");
addr(pe + "Nam_Level_2.prefab", "Nam_Level_2");
addr(pe + "Nam_Bomber.prefab", "Nam_Level_2");
addr(pb + "MiniBoss_Nam_Level_2.prefab", "Nam_Level_2");
addr(pe + "Nam_Level_3.prefab", "Nam_Level_3");
addr(pb + "MiniBoss_Nam_Level_3.prefab", "Nam_Level_3");
addr(pe + "Nam_Range.prefab", "Nam_Range");
addr(pb + "Boss_Nam.prefab", "Boss_Nam");
addr(pe + "Enemy_Nam_Weakened Boss.prefab", "Boss_Nam");
settings.SetDirty(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);

// ---------- SO ----------
System.Func<UnityEngine.GameObject, float> powerY = p =>
{
    var pd = p.GetComponentInChildren<HeroTower.Map.PowerDisplay>(true);
    return pd != null ? pd.transform.localPosition.y : 7f;
};
System.Func<string, string, string, string, HeroTower.Entities.EnemyDataSO> makeSO = (src, dst, id, prefabPath) =>
{
    var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>(dst);
    if (existing != null) { log.AppendLine("skip SO (exists) " + dst); return null; }
    UnityEditor.AssetDatabase.CopyAsset(src, dst);
    var so = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.EnemyDataSO>(dst);
    var p = go(prefabPath);
    so.entityId = id;
    so.displayName = "Nam";
    so.editorPrefab = p;
    so.addressablePrefab = new UnityEngine.AddressableAssets.AssetReferenceGameObject(UnityEditor.AssetDatabase.AssetPathToGUID(prefabPath));
    so.powerTextOffsetY = powerY(p);
    log.AppendLine("SO " + dst);
    return so;
};
System.Action<HeroTower.Entities.EnemyDataSO, float> oneHit = (so, delay) =>
{
    var h = so.attackHitEvents.Count > 0 ? so.attackHitEvents[0] : new HeroTower.Entities.AttackHitEvent();
    h.delay = delay;
    so.attackHitEvents = new System.Collections.Generic.List<HeroTower.Entities.AttackHitEvent> { h };
};
System.Action<HeroTower.Entities.EnemyDataSO, string, float, UnityEngine.Vector3?, UnityEngine.Vector3?, float> oneVfx = (so, prefab, delay, offset, scale, autoStop) =>
{
    var v = so.attackVFXs.Count > 0 ? so.attackVFXs[0] : new HeroTower.Entities.EnemyAttackVFXConfig();
    v.vfxPrefab = go(prefab);
    v.delay = delay;
    if (offset.HasValue) { v.offset = offset.Value; v.rotation = UnityEngine.Vector3.zero; }
    if (scale.HasValue) v.localScale = scale.Value;
    v.autoStopDelay = autoStop;
    v.attachToBowAnchor = false;
    so.attackVFXs = new System.Collections.Generic.List<HeroTower.Entities.EnemyAttackVFXConfig> { v };
};
System.Action<HeroTower.Entities.EnemyDataSO, string, float, string, UnityEngine.Vector3> ranged = (so, projectile, release, hitVfx, hitScale) =>
{
    so.attackStyle = HeroTower.Entities.EnemyAttackStyle.Ranged;
    so.rangedAttack = new HeroTower.Entities.EnemyRangedAttackConfig
    {
        attackMode = HeroTower.Entities.RangeAttackMode.Projectile,
        projectilePrefab = proj(projectile),
        trajectoryType = HeroTower.Shared.ProjectileTrajectoryType.Straight,
        fallbackReleaseDelay = release,
        worldTargetVfx = new HeroTower.Entities.RangeEnemyWorldVFXAttack { vfxPrefab = go(hitVfx), localScale = hitScale }
    };
};

var s = makeSO(en + "Enemy_Goblin_1.asset", en + "Enemy_Nam_1.asset", "Nam_1", pe + "Nam_Level_1.prefab");
if (s != null) { oneHit(s, 0.5f); oneVfx(s, vfx + "SwordSlashThin - Nam.prefab", 0.42f, null, null, 0f); UnityEditor.EditorUtility.SetDirty(s); }

s = makeSO(en + "Enemy_Goblin_2.asset", en + "Enemy_Nam_2.asset", "Nam_2", pe + "Nam_Level_2.prefab");
if (s != null)
{
    oneHit(s, 0.85f);
    oneVfx(s, vfx + "Muzzle - Nam Gun.prefab", 0.85f, new UnityEngine.Vector3(-1.9f, 2.0f, 0f), new UnityEngine.Vector3(0.6f, 0.6f, 0.6f), 0.5f);
    ranged(s, arrow + "Bullet_NamEnemy.prefab", 0.85f, vfx + "Bullet Hit - Nam.prefab", UnityEngine.Vector3.one);
    UnityEditor.EditorUtility.SetDirty(s);
}

s = makeSO(en + "Enemy_Goblin_3.asset", en + "Enemy_Nam_3.asset", "Nam_3", pe + "Nam_Level_3.prefab");
if (s != null)
{
    oneHit(s, 0.9f);
    oneVfx(s, vfx + "LightGlow - Nam Poison.prefab", 0.4f, new UnityEngine.Vector3(0.45f, 6.63f, 0f), new UnityEngine.Vector3(2f, 2f, 2f), 1.1f);
    ranged(s, arrow + "PoisonBall_NamEnemy.prefab", 0.9f, vfx + "Poison Hit - Nam.prefab", new UnityEngine.Vector3(0.6f, 0.6f, 0.6f));
    UnityEditor.EditorUtility.SetDirty(s);
}

s = makeSO(en + "RangeEnemy_Goblin.asset", en + "RangeEnemy_Nam.asset", "RangeEnemy_Nam", pe + "Nam_Range.prefab");
if (s != null)
{
    oneVfx(s, vfx + "LightGlow - Nam Staff.prefab", 0.1f, new UnityEngine.Vector3(-0.61f, 6.4f, 0f), null, 0.53f);
    s.rangedAttack.projectilePrefab = proj(arrow + "FireBall_NamEnemy.prefab");
    s.rangedAttack.worldTargetVfx.vfxPrefab = go(vfx + "FireBall Hit - Nam.prefab");
    UnityEditor.EditorUtility.SetDirty(s);
}

s = makeSO(en + "Enemy_Goblin_Bomber.asset", en + "Enemy_Nam_Bomber.asset", "Nam_Bomber", pe + "Nam_Bomber.prefab");
if (s != null) { oneHit(s, 0.9f); oneVfx(s, vfx + "SwordSlashThin - Nam.prefab", 0.82f, null, null, 0f); UnityEditor.EditorUtility.SetDirty(s); }

s = makeSO(en + "Enemy_Goblin_Weakened Boss.asset", en + "Enemy_Nam_Weakened Boss.asset", "Nam_Weakened Boss", pe + "Enemy_Nam_Weakened Boss.prefab");
if (s != null) { oneHit(s, 1.2f); oneVfx(s, vfx + "CFXR4 Sword Slash - Nam Boss.prefab", 1.1f, null, null, 0f); UnityEditor.EditorUtility.SetDirty(s); }

s = makeSO(bo + "Boss_Goblin.asset", bo + "Boss_Nam.asset", "Boss_Nam", pb + "Boss_Nam.prefab");
if (s != null) { oneHit(s, 1.2f); oneVfx(s, vfx + "CFXR4 Sword Slash - Nam Boss.prefab", 1.1f, null, null, 0f); UnityEditor.EditorUtility.SetDirty(s); }

s = makeSO(bo + "MiniBoss_Goblin_2.asset", bo + "MiniBoss_Nam_2.asset", "MiniBoss_Nam_2", pb + "MiniBoss_Nam_Level_2.prefab");
if (s != null) { oneHit(s, 0.9f); oneVfx(s, vfx + "SwordSlashThin - Nam.prefab", 0.82f, null, null, 0f); UnityEditor.EditorUtility.SetDirty(s); }

s = makeSO(bo + "MiniBoss_Goblin_3.asset", bo + "MiniBoss_Nam_3.asset", "MiniBoss_Nam_3", pb + "MiniBoss_Nam_Level_3.prefab");
if (s != null)
{
    oneHit(s, 0.9f);
    oneVfx(s, vfx + "LightGlow - Nam Staff.prefab", 0.4f, new UnityEngine.Vector3(0.45f, 6.63f, 0f), new UnityEngine.Vector3(2f, 2f, 2f), 1.1f);
    ranged(s, arrow + "FireBall_NamEnemy.prefab", 0.9f, vfx + "FireBall Hit - Nam.prefab", new UnityEngine.Vector3(2f, 2f, 2f));
    UnityEditor.EditorUtility.SetDirty(s);
}

UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
