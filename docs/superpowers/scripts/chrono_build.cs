// LỖI THỜI (2026-12-09): usesProjectileFlightTiming / projectileFlightTiming đã bị thay bằng WeaponAttackStep.delivery — script này không biên dịch được nữa, đừng chạy lại.
// Dựng hero Chrono Knight: prefab + Weapon/Skin/Hero data + HeroDatabase + Addressables + mix fly. Idempotent.
// Spec: docs/superpowers/specs/2026-12-01-chrono-knight-skin.md
var log = new System.Text.StringBuilder();
const string Dir = "Assets/_Game/Data/Configs/Hero/ChronoKnight";
const string PrefabPath = "Assets/_Game/Prefabs/Character/Heroes/Hero_ChronoKnight.prefab";
const string SkelPath = "Assets/_Game/Model_Spine/Character/Chrono Knight/hero_Chrono_knight_SkeletonData.asset";
const string WeaponDir = "Assets/_Game/Data/Configs/Items/Weapon_Data/";
const string SkinDir = "Assets/_Game/Data/Configs/Items/Skin/";
const string Gun1 = "anim_vk_moi/ban_sung1";
const string Gun2 = "anim_vk_moi/ban_sung2";
const string Gun3 = "anim_vk_moi/ban_sung3";
const string Fly = "anim_vk_moi/fly";
const string WingOpen = "anim_vk_moi/xoe_canh";
if (!UnityEditor.AssetDatabase.IsValidFolder(Dir))
    UnityEditor.AssetDatabase.CreateFolder("Assets/_Game/Data/Configs/Hero", "ChronoKnight");

var skel = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>(SkelPath);
var skelData = skel.GetSkeletonData(true);

// ---------- Prefab ----------
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(PrefabPath) == null)
    UnityEditor.AssetDatabase.CopyAsset("Assets/_Game/Prefabs/Character/Heroes/Hero_Default.prefab", PrefabPath);
var root = UnityEditor.PrefabUtility.LoadPrefabContents(PrefabPath);
root.name = "Hero_ChronoKnight";
var sa = root.GetComponent<Spine.Unity.SkeletonAnimation>();
sa.skeletonDataAsset = skel;
sa.initialSkinName = "clothes/skin_giap";
sa.AnimationName = "idle";
sa.Initialize(true);
var muzzle = root.transform.Find("GunMuzzle");
if (muzzle == null)
{
    muzzle = new UnityEngine.GameObject("GunMuzzle").transform;
    muzzle.SetParent(root.transform, false);
}
var muzzleFollower = muzzle.GetComponent<Spine.Unity.BoneFollower>() ?? muzzle.gameObject.AddComponent<Spine.Unity.BoneFollower>();
muzzleFollower.skeletonRenderer = sa;
muzzleFollower.boneName = "bone5";
muzzleFollower.followBoneRotation = true;
muzzleFollower.followSkeletonFlip = true;
foreach (var bf in root.GetComponentsInChildren<Spine.Unity.BoneFollower>(true))
{
    bf.skeletonRenderer = sa;
    if (skelData.FindBone(bf.boneName) == null) log.AppendLine("WARN bone missing: " + bf.name + " -> " + bf.boneName);
    bf.Initialize();
}
var anim = root.GetComponent<HeroTower.Player.PlayerSpineAnimator>();
var animSo = new UnityEditor.SerializedObject(anim);
animSo.FindProperty("releaseEventName").stringValue = "stard_gun";
animSo.FindProperty("arrowLaunchPoint").objectReferenceValue = muzzle;
animSo.ApplyModifiedPropertiesWithoutUndo();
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
System.Func<HeroTower.Entities.WeaponAttackStep, HeroTower.Entities.WeaponAttackStep> cloneStep = s =>
{
    var c = new HeroTower.Entities.WeaponAttackStep();
    UnityEditor.EditorJsonUtility.FromJsonOverwrite(UnityEditor.EditorJsonUtility.ToJson(s), c);
    return c;
};
System.Func<string, float> firstShot = animName =>
{
    var a = skelData.FindAnimation(animName);
    foreach (var tl in a.Timelines)
        if (tl is Spine.EventTimeline et)
            foreach (var e in et.Events) if (e.Data.Name == "stard_gun") return e.Time;
    return 0f;
};
System.Func<HeroTower.Entities.WeaponAttackStep, string, HeroTower.Entities.WeaponAttackStep> gunStep = (src, animName) =>
{
    var s = cloneStep(src);
    s.animationName = animName;
    s.vfxEvents.Clear();
    s.worldTargetVfxEvents.Clear();
    s.motion.enabled = false;
    s.overrideArrowTransform = false;
    var t = firstShot(animName);
    foreach (var au in s.audioEvents) au.delay = t;
    s.fallbackDuration = skelData.FindAnimation(animName).Duration;
    return s;
};

// ---------- Weapons ----------
var weaponPairs = new System.Collections.Generic.List<HeroTower.Hero.HeroWeaponPair>();
var unarmed = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(WeaponDir + "Weapon_Unarmed.asset");
weaponPairs.Add(new HeroTower.Hero.HeroWeaponPair { source = unarmed, hero = unarmed });
for (int i = 1; i <= 3; i++)
{
    var src = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(WeaponDir + "Weapon_Sword_" + i + ".asset");
    var w = (HeroTower.Entities.WeaponDataSO)copy(WeaponDir + "Weapon_Sword_" + i + ".asset", "Weapon_Sword_" + i + "_Chrono");
    w.skinName = "weapon/sword_kiem";
    UnityEditor.EditorUtility.SetDirty(w);
    weaponPairs.Add(new HeroTower.Hero.HeroWeaponPair { source = src, hero = w });
}
for (int i = 1; i <= 3; i++)
{
    var src = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(WeaponDir + "Weapon_Bow_" + i + ".asset");
    var w = (HeroTower.Entities.WeaponDataSO)copy(WeaponDir + "Weapon_Bow_" + i + ".asset", "Weapon_Gun_" + i + "_Chrono");
    w.skinName = "weapon/gun";
    w.idleArrowPrefab = null;
    var singleShot = src.attackB.steps[0];
    var bossShot = src.attackA.steps[0];
    w.attackA = new HeroTower.Entities.WeaponAttackSequence { usesProjectileFlightTiming = true };
    w.attackA.steps.Add(gunStep(singleShot, Gun1));
    w.attackA.steps[0].hasFinalShot = false;
    w.attackB = new HeroTower.Entities.WeaponAttackSequence { usesProjectileFlightTiming = true };
    w.attackB.steps.Add(gunStep(singleShot, Gun2));
    w.attackB.steps[0].hasFinalShot = false;
    w.attackTrap = new HeroTower.Entities.WeaponAttackSequence { usesProjectileFlightTiming = true };
    w.attackTrap.steps.Add(cloneStep(w.attackA.steps[0]));
    w.attackC = new HeroTower.Entities.WeaponAttackSequence { usesProjectileFlightTiming = true };
    w.attackC.steps.Add(gunStep(bossShot, Gun3));
    w.attackChest = new HeroTower.Entities.WeaponAttackSequence { usesProjectileFlightTiming = true };
    UnityEditor.EditorUtility.SetDirty(w);
    weaponPairs.Add(new HeroTower.Hero.HeroWeaponPair { source = src, hero = w });
}

// ---------- Skins ----------
var skinPairs = new System.Collections.Generic.List<HeroTower.Hero.HeroSkinPair>();
var srcOriginal = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.SkinDataSO>(SkinDir + "Skin_Original.asset");
var normal = (HeroTower.Entities.SkinDataSO)copy(SkinDir + "Skin_Original.asset", "Skin_Original_Chrono");
normal.skinName = "clothes/skin_giap";
normal.equipAnimation = "";
UnityEditor.EditorUtility.SetDirty(normal);
skinPairs.Add(new HeroTower.Hero.HeroSkinPair { source = srcOriginal, hero = normal });
for (int i = 1; i <= 3; i++)
{
    var src = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.SkinDataSO>(SkinDir + "Skin_" + i + ".asset");
    var s = (HeroTower.Entities.SkinDataSO)copy(SkinDir + "Skin_" + i + ".asset", "Skin_Armor_" + i + "_Chrono");
    s.skinName = "clothes/skin_swing";
    s.equipAnimation = WingOpen;
    UnityEditor.EditorUtility.SetDirty(s);
    skinPairs.Add(new HeroTower.Hero.HeroSkinPair { source = src, hero = s });
}

// ---------- Hero ----------
var heroPath = Dir + "/Hero_ChronoKnight.asset";
var hero = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDataSO>(heroPath);
if (hero == null)
{
    hero = UnityEngine.ScriptableObject.CreateInstance<HeroTower.Hero.HeroDataSO>();
    UnityEditor.AssetDatabase.CreateAsset(hero, heroPath);
}
hero.heroId = "Chrono_knight";
hero.displayName = "Chrono Knight";
hero.priceLabel = "3.99";
var prefabGuid = UnityEditor.AssetDatabase.AssetPathToGUID(PrefabPath);
hero.modelPrefab = new UnityEngine.AddressableAssets.AssetReferenceGameObject(prefabGuid);
hero.weapons = weaponPairs;
hero.skins = skinPairs;
hero.godWeapon = null;
hero.godSkin = null;
hero.locomotion = new System.Collections.Generic.List<HeroTower.Hero.HeroLocomotionEntry>
{
    new HeroTower.Hero.HeroLocomotionEntry
    {
        anyClothes = false, clothes = HeroTower.Shared.ClothesType.Armor, anyWeapon = true,
        idle = "idle", moves = new System.Collections.Generic.List<string> { Fly }
    }
};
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
entry.address = "Hero_ChronoKnight";
UnityEditor.EditorUtility.SetDirty(settings);
UnityEditor.EditorUtility.SetDirty(group);

// ---------- Mix fly -> * (hạ cánh mượt) ----------
var from = new System.Collections.Generic.List<string>(skel.fromAnimation ?? new string[0]);
var to = new System.Collections.Generic.List<string>(skel.toAnimation ?? new string[0]);
var dur = new System.Collections.Generic.List<float>(skel.duration ?? new float[0]);
foreach (var a in skelData.Animations)
{
    if (a.Name == Fly) continue;
    int idx = -1;
    for (int i = 0; i < from.Count; i++) if (from[i] == Fly && to[i] == a.Name) idx = i;
    if (idx < 0) { from.Add(Fly); to.Add(a.Name); dur.Add(0.3f); } else dur[idx] = 0.3f;
}
skel.fromAnimation = from.ToArray();
skel.toAnimation = to.ToArray();
skel.duration = dur.ToArray();
UnityEditor.EditorUtility.SetDirty(skel);

UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("weapons " + weaponPairs.Count + " skins " + skinPairs.Count + " db+" + (!found) + " mixes " + from.Count);
foreach (var p in weaponPairs) log.AppendLine("  " + p.source.name + " -> " + p.hero.name + " skin=" + p.hero.skinName + " A=" + (p.hero.attackA.HasSteps ? p.hero.attackA.steps[0].animationName : "-") + " B=" + (p.hero.attackB.HasSteps ? p.hero.attackB.steps[0].animationName : "-") + " Trap=" + (p.hero.attackTrap.HasSteps ? p.hero.attackTrap.steps[0].animationName : "-") + " C=" + (p.hero.attackC.HasSteps ? p.hero.attackC.steps[0].animationName : "-"));
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\chrono_build.txt", log.ToString());
return "ok";
