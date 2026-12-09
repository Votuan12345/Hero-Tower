// LỖI THỜI (2026-12-09): usesProjectileFlightTiming / projectileFlightTiming đã bị thay bằng WeaponAttackStep.delivery — script này không biên dịch được nữa, đừng chạy lại.
// Dựng hero Divine Simian (Khỉ): prefab + Weapon (tay không, gậy) + Skin (khong_giap / co_giap) + Hero + HeroDatabase + Addressables.
// Tầm xa để sau: cung chưa map (đi theo đồ hero mặc định). Chạy lại = dựng lại data/prefab (idempotent).
// VFX gậy: offset/scale đo từ hero_co_VFX (demo 2D) bằng simian_vfx_measure.cs; cha = Player/Model/SlotVFX.
// Flipbook Codex đã lật ngang sẵn so với frame Spine (bone 2D scale âm) → scale X của event để DƯƠNG.
var log = new System.Text.StringBuilder();
const string Dir = "Assets/_Game/Data/Configs/Hero/DivineSimian";
const string PrefabDir = "Assets/_Game/Prefabs/Character/Heroes/DivineSimian";
const string PrefabPath = PrefabDir + "/Hero_DivineSimian.prefab";
const string SpineDir = "Assets/_Game/Model_Spine/Character/Divine Simian/";
const string SkelPath = SpineDir + "hero_Divine_simian_SkeletonData.asset";
const string VfxDir = SpineDir + "Particle Systems/";
const string DefWeapon = "Assets/_Game/Data/Configs/Hero/Hero_Default/Weapon_Data/";
const string DefSkin = "Assets/_Game/Data/Configs/Hero/Hero_Default/Skin/";
const string Idle = "anim_skin_new/idle";
const string IdleSpin = "anim_skin_new/idle2_xoaygay";
const string Slam = "anim_skin_new/attack1";
const string Combo = "anim_skin_new/attack2";

if (!UnityEditor.AssetDatabase.IsValidFolder(Dir)) UnityEditor.AssetDatabase.CreateFolder("Assets/_Game/Data/Configs/Hero", "DivineSimian");
if (!UnityEditor.AssetDatabase.IsValidFolder(PrefabDir)) UnityEditor.AssetDatabase.CreateFolder("Assets/_Game/Prefabs/Character/Heroes", "DivineSimian");

var skel = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>(SkelPath);
var skelData = skel.GetSkeletonData(true);
foreach (var a in new[] { Idle, IdleSpin, Slam, Combo, "move", "hurt", "die", "dance_win", "dance_reward", "unshackle",
             "unarmed_attacks_1/unarmed_attacks_1_1_ForwardDash", "unarmed_attacks_2/unarmed_attacks_2_3" })
    if (skelData.FindAnimation(a) == null) log.AppendLine("WARN missing anim " + a);

// ---------- Prefab (từ Hero_Default: cùng khung BowVfxAnchor / ArrowWeapon / SmokeVFx bụi chân) ----------
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(PrefabPath) == null)
    UnityEditor.AssetDatabase.CopyAsset("Assets/_Game/Prefabs/Character/Heroes/Hero_Defalt/Hero_Default.prefab", PrefabPath);
var root = UnityEditor.PrefabUtility.LoadPrefabContents(PrefabPath);
root.name = "Hero_DivineSimian";
var sa = root.GetComponent<Spine.Unity.SkeletonAnimation>();
sa.skeletonDataAsset = skel;
sa.initialSkinName = "clothes/khong_giap";
sa.AnimationName = Idle;
sa.loop = true;
sa.Initialize(true);
foreach (var bf in root.GetComponentsInChildren<Spine.Unity.BoneFollower>(true))
{
    bf.skeletonRenderer = sa;
    if (skelData.FindBone(bf.boneName) == null) log.AppendLine("WARN bone missing: " + bf.name + " -> " + bf.boneName);
    bf.Initialize();
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
log.AppendLine("prefab ok");

// ---------- Helpers ----------
System.Func<string, string, UnityEngine.Object> copy = (src, name) =>
{
    var dst = Dir + "/" + name + ".asset";
    if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(dst) == null) UnityEditor.AssetDatabase.CopyAsset(src, dst);
    return UnityEditor.AssetDatabase.LoadMainAssetAtPath(dst);
};
System.Func<HeroTower.Entities.AttackHitEvent, float, HeroTower.Entities.AttackHitEvent> hitAt = (src, delay) =>
{
    var c = new HeroTower.Entities.AttackHitEvent();
    UnityEditor.EditorJsonUtility.FromJsonOverwrite(UnityEditor.EditorJsonUtility.ToJson(src), c);
    c.delay = delay;
    return c;
};
System.Func<string, HeroTower.Entities.WeaponAttackVFXEvent> vfx = n =>
    new HeroTower.Entities.WeaponAttackVFXEvent { vfxPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(VfxDir + n + ".prefab") };
System.Func<HeroTower.Entities.WeaponAttackVFXEvent, float, float, float, float, float, HeroTower.Entities.WeaponAttackVFXEvent> at = (e, delay, x, y, sx, sy) =>
{
    if (e.vfxPrefab == null) log.AppendLine("WARN vfx prefab missing");
    e.delay = delay;
    e.offset = new UnityEngine.Vector3(x, y, 0f);
    e.localScale = new UnityEngine.Vector3(sx, sy, UnityEngine.Mathf.Abs(sy));
    return e;
};
System.Func<string, HeroTower.Entities.WeaponAttackStep> step = animName => new HeroTower.Entities.WeaponAttackStep
{
    animationName = animName,
    fallbackDuration = skelData.FindAnimation(animName).Duration
};

// ---------- Weapons ----------
var srcUnarmed = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(DefWeapon + "Weapon_Unarmed.asset");
var unarmed = (HeroTower.Entities.WeaponDataSO)copy(DefWeapon + "Weapon_Unarmed.asset", "Weapon_Unarmed_Simian");
unarmed.skinName = "weapon/tay_khong";
unarmed.mapSprite = null;
unarmed.mapItemPrefab = null;
UnityEditor.EditorUtility.SetDirty(unarmed);

var srcSword1 = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(DefWeapon + "Weapon_Sword_1.asset");
var chronoSword = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset");
var slamHit = srcSword1.attackA.steps[0].hitEvents[0];          // đập nặng, quái bẹp
HeroTower.Entities.AttackHitEvent comboHit = null;               // nhát combo, quái bật
foreach (var s in chronoSword.attackChest.steps)
    if (s.animationName == "sword_attacks_2/sword_attacks_2_3" && s.hitEvents.Count > 0) comboHit = s.hitEvents[0];
if (comboHit == null) comboHit = slamHit;

var staff = (HeroTower.Entities.WeaponDataSO)copy(DefWeapon + "Weapon_Sword_1.asset", "Weapon_Staff_Simian");
staff.skinName = "weapon/gay_nhu_y";
staff.mapSprite = null;
staff.mapItemPrefab = null;
staff.equipAnimation = IdleSpin;

// A: nhảy đập xuống — vệt vàng + đá vỡ hiện 0.833, chạm đất 0.9 (tư thế VFX lấy ở 0.9).
var slam = step(Slam);
slam.hitEvents.Add(hitAt(slamHit, 0.9f));
slam.vfxEvents.Add(at(vfx("vfx_attack1"), 0.8333f, -1.935f, 3.019f, 0.340f, 0.340f));

// Chest / B / Boss (tạm): lùi + 2 đầu gậy — gió 0.467, đập 1.167 (tư thế 1.233), xé gió 1.9.
var combo = step(Combo);
combo.hitEvents.Add(hitAt(comboHit, 0.5f));
combo.hitEvents.Add(hitAt(comboHit, 1.2f));
combo.hitEvents.Add(hitAt(slamHit, 1.93f));
combo.vfxEvents.Add(at(vfx("vfx_attack2.1"), 0.4667f, -2.016f, 0.577f, 0.365f, 0.350f));
combo.vfxEvents.Add(at(vfx("vfx_attack1"), 1.1667f, -2.189f, 2.391f, 0.291f, 0.291f));
combo.vfxEvents.Add(at(vfx("vfx_attack2.3"), 1.9f, 0.392f, 3.534f, 0.389f, 0.389f));

System.Func<HeroTower.Entities.WeaponAttackStep, HeroTower.Entities.WeaponAttackSequence> seqOf = s =>
{
    var q = new HeroTower.Entities.WeaponAttackSequence { usesProjectileFlightTiming = true };
    var c = new HeroTower.Entities.WeaponAttackStep();
    UnityEditor.EditorJsonUtility.FromJsonOverwrite(UnityEditor.EditorJsonUtility.ToJson(s), c);
    q.steps.Add(c);
    return q;
};
staff.attackA = seqOf(slam);
staff.attackB = seqOf(combo);
staff.attackC = seqOf(combo);
staff.attackChest = seqOf(combo);
staff.attackTrap = new HeroTower.Entities.WeaponAttackSequence();
UnityEditor.EditorUtility.SetDirty(staff);

// Boss tay không: attack4 (đấm lửa). Thân lao ~11.8 unit skeleton lúc 0.733–0.833 và đứng luôn ở xa tới hết anim (1.667)
// → motion Teleport fade: mờ từ 1.45, ẩn tới hết đòn, về idle rồi hiện dần ở chỗ cũ. Khói lúc biến mất (chỗ xa) + chỗ hiện lại.
// 4.1 (cầu lửa) trong demo bay 0.667→0.8 rồi nổ tại chỗ → particle đứng yên nên đặt ngay điểm nổ, giữ nhịp demo (0.667) để lúc nổ khớp frame.
var srcUnarmedC = srcUnarmed.attackC.steps[srcUnarmed.attackC.steps.Count - 1];
var fistHit = srcUnarmedC.hitEvents[srcUnarmedC.hitEvents.Count - 1];
var smokePf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Particle/CFXR Smoke Poof Variant.prefab");
System.Func<float, float, HeroTower.Entities.WeaponAttackVFXEvent> smokeAt = (delay, x) => new HeroTower.Entities.WeaponAttackVFXEvent
{
    vfxPrefab = smokePf, delay = delay, offset = new UnityEngine.Vector3(x, 0.145f, 0f),
    localRotation = new UnityEngine.Vector3(0f, 90f, 0f), localScale = UnityEngine.Vector3.one * 0.5f, autoDisableAfter = 0.5f
};
var fist = step("anim_skin_new/attack4");
fist.hitEvents.Add(hitAt(fistHit, 0.8f));
fist.vfxEvents.Add(at(vfx("vfx_attack4.0"), 0.1667f, 0.529f, 1.189f, 0.350f, 0.350f));
fist.vfxEvents.Add(at(vfx("vfx_attack4.1"), 0.6667f, -5.415f, 1.054f, 0.352f, 0.349f));
fist.vfxEvents.Add(smokeAt(1.45f, 0.43f - 11.8316f / 2.857f));
fist.vfxEvents.Add(smokeAt(1.6f, 0.43f));
fist.motion = new HeroTower.Entities.WeaponAttackMotion
{
    enabled = true, mode = HeroTower.Entities.WeaponAttackMotionMode.Teleport, delay = 1.45f,
    localPosition = UnityEngine.Vector3.zero, hiddenDuration = 1f, fade = true, fadeDuration = 0.12f
};
unarmed.attackC = seqOf(fist);
// Chest trống sẽ rơi về C → giữ Chest = Boss cũ của hero mặc định (unarmed_attacks_2), không dùng attack4.
unarmed.attackChest = new HeroTower.Entities.WeaponAttackSequence();
UnityEditor.EditorUtility.CopySerializedManagedFieldsOnly(srcUnarmed.attackC, unarmed.attackChest);
UnityEditor.EditorUtility.SetDirty(unarmed);

var weaponPairs = new System.Collections.Generic.List<HeroTower.Hero.HeroWeaponPair>
{
    new HeroTower.Hero.HeroWeaponPair { source = srcUnarmed, hero = unarmed }
};
for (int i = 1; i <= 3; i++)
    weaponPairs.Add(new HeroTower.Hero.HeroWeaponPair { source = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(DefWeapon + "Weapon_Sword_" + i + ".asset"), hero = staff });
for (int i = 1; i <= 3; i++)
    weaponPairs.Add(new HeroTower.Hero.HeroWeaponPair { source = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(DefWeapon + "Weapon_Bow_" + i + ".asset"), hero = null });

// ---------- Skins ----------
var srcOriginal = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.SkinDataSO>(DefSkin + "Skin_Original.asset");
var normal = (HeroTower.Entities.SkinDataSO)copy(DefSkin + "Skin_Original.asset", "Skin_Original_Simian");
normal.skinName = "clothes/khong_giap";
normal.equipAnimation = "";
normal.mapSprite = null;
normal.mapItemPrefab = null;
UnityEditor.EditorUtility.SetDirty(normal);
var armor = (HeroTower.Entities.SkinDataSO)copy(DefSkin + "Skin_1.asset", "Skin_Armor_Simian");
armor.skinName = "clothes/co_giap";
armor.equipAnimation = "";
armor.mapSprite = null;
armor.mapItemPrefab = null;
UnityEditor.EditorUtility.SetDirty(armor);
var skinPairs = new System.Collections.Generic.List<HeroTower.Hero.HeroSkinPair> { new HeroTower.Hero.HeroSkinPair { source = srcOriginal, hero = normal } };
for (int i = 1; i <= 3; i++)
    skinPairs.Add(new HeroTower.Hero.HeroSkinPair { source = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.SkinDataSO>(DefSkin + "Skin_" + i + ".asset"), hero = armor });

// ---------- Hero ----------
var heroPath = Dir + "/Hero_DivineSimian.asset";
var hero = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDataSO>(heroPath);
if (hero == null)
{
    hero = UnityEngine.ScriptableObject.CreateInstance<HeroTower.Hero.HeroDataSO>();
    UnityEditor.AssetDatabase.CreateAsset(hero, heroPath);
}
hero.heroId = "Divine_simian";
hero.displayName = "Divine Simian";
hero.priceLabel = "5.99";
var prefabGuid = UnityEditor.AssetDatabase.AssetPathToGUID(PrefabPath);
hero.modelPrefab = new UnityEngine.AddressableAssets.AssetReferenceGameObject(prefabGuid);
hero.weapons = weaponPairs;
hero.skins = skinPairs;
hero.godWeapon = null;
hero.godSkin = null;
hero.locomotion = new System.Collections.Generic.List<HeroTower.Hero.HeroLocomotionEntry>
{
    new HeroTower.Hero.HeroLocomotionEntry { anyClothes = true, anyWeapon = true, idle = Idle, moves = new System.Collections.Generic.List<string> { "move" } },
    new HeroTower.Hero.HeroLocomotionEntry
    {
        anyClothes = true, anyWeapon = false, weapon = HeroTower.Shared.WeaponType.Sword,
        idle = Idle, moves = new System.Collections.Generic.List<string> { "move" },
        idleVariant = IdleSpin, idleVariantInterval = new UnityEngine.Vector2(4f, 8f)
    }
};
hero.homeSkins = new System.Collections.Generic.List<string> { "clothes/co_giap", "weapon/gay_nhu_y" };
hero.homeIdleAnimation = Idle;
hero.homeSpecialAnimation = IdleSpin;
hero.homeScale = 1f;
UnityEditor.EditorUtility.SetDirty(hero);

var db = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDatabaseSO>("Assets/_Game/Data/Configs/Hero/HeroDatabase.asset");
var dbSo = new UnityEditor.SerializedObject(db);
var list = dbSo.FindProperty("heroes");
bool found = false;
for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == hero) found = true;
if (!found) { list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = hero; }
dbSo.ApplyModifiedPropertiesWithoutUndo();

// ---------- Addressables ----------
var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
var group = settings.FindGroup("Hero_Models");
var entry = settings.CreateOrMoveEntry(prefabGuid, group);
entry.address = "Hero_DivineSimian";
UnityEditor.EditorUtility.SetDirty(settings);
UnityEditor.EditorUtility.SetDirty(group);

UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("weapons " + weaponPairs.Count + " skins " + skinPairs.Count + " db+" + (!found) + " addr=" + entry.address + " group=" + group.Name);
foreach (var w in new[] { unarmed, staff })
    foreach (var (n, q) in new[] { ("A", w.attackA), ("B", w.attackB), ("C", w.attackC), ("Chest", w.attackChest), ("Trap", w.attackTrap) })
    {
        var parts = new System.Collections.Generic.List<string>();
        if (q != null) foreach (var s in q.steps) parts.Add(s.animationName + "(hit " + s.hitEvents.Count + ", vfx " + s.vfxEvents.Count + ")");
        log.AppendLine("  " + w.name + " skin=" + w.skinName + " " + n + ": " + string.Join(" > ", parts));
    }
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\276879827534\scratchpad\simian_build.txt", log.ToString());
return "ok";
