// LỖI THỜI (2026-12-09): usesProjectileFlightTiming / projectileFlightTiming đã bị thay bằng WeaponAttackStep.delivery — script này không biên dịch được nữa, đừng chạy lại.
// Dựng hero Shadow Prince: prefab + VFX world (lốc, cầu, bí ngô) + Weapon (lưỡi hái, sách, tay không) + Skin + Hero + DB + Shop + Addressables.
// Chạy lại = dựng lại (idempotent), ghi đè data đòn. Spec: docs/superpowers/specs/2026-12-08-shadow-prince-hero-design.md
// Scale ban đầu: particle Codex tính theo đơn vị skeleton (px*0.01) → world ×0.7 (= Player/Model); dưới SlotVFX (lossy 2) → ×0.35.
var log = new System.Text.StringBuilder();
const string Dir = "Assets/_Game/Data/Configs/Hero/ShadowPrince";
const string PrefabDir = "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince";
const string VfxOut = PrefabDir + "/Vfx";
const string PrefabPath = PrefabDir + "/Hero_ShadowPrince.prefab";
const string SpineDir = "Assets/_Game/Model_Spine/Character/Shadow Prince/";
const string Psys = SpineDir + "Particle Systems/";
const string DefWeapon = "Assets/_Game/Data/Configs/Hero/Hero_Default/Weapon_Data/";
const string DefSkin = "Assets/_Game/Data/Configs/Hero/Hero_Default/Skin/";
const string Etfx = "Assets/Epic Toon FX/Prefabs/Combat/";
const string MeleeA = "anim_tam_gan/attacks_1";
const string MeleeB = "anim_tam_gan/attacks_2";
const string MeleeChest = "anim_tam_gan/attacks_3";
const string BookIdle = "anim_tam_xa/idle_co_sach";
const float WorldScale = 0.7f;
const float SlotScale = 0.35f;
const float DashX = -2f;          // Tween: x âm = tiến về phía mặt (PlayerSpineAnimator lật theo Model scale X)

foreach (var (parent, name) in new[] { ("Assets/_Game/Data/Configs/Hero", "ShadowPrince"), ("Assets/_Game/Prefabs/Character/Heroes", "ShadowPrince"), (PrefabDir, "Vfx") })
    if (!UnityEditor.AssetDatabase.IsValidFolder(parent + "/" + name)) UnityEditor.AssetDatabase.CreateFolder(parent, name);

var skel = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>(SpineDir + "hero_Shadow_prince_SkeletonData.asset");
var skelData = skel.GetSkeletonData(true);
string[] allAnims = { "idle", "move", "hurt", "die", "dance_win", "dance_reward", "unshackle", MeleeA, MeleeB, MeleeChest, BookIdle,
    "anim_tam_xa/attack1.1", "anim_tam_xa/attack1.2", "anim_tam_xa/attack2.1", "anim_tam_xa/attack2.2",
    "unarmed_attacks_1/unarmed_attacks_1_1_ForwardDash", "unarmed_attacks_2/unarmed_attacks_2_3" };
foreach (var a in allAnims)
    if (skelData.FindAnimation(a) == null) log.AppendLine("WARN missing anim " + a);

// ---------- Probe: slot vũ khí có hình trong các anim nền không ----------
foreach (var (weaponSkin, slots) in new[] { ("weapon/luoi_hai", new[] { "luoi_hai", "hand" }), ("weapon/quyen_sach", new[] { "book2.1", "book2", "guangqiu", "001" }) })
{
    var sk = new Spine.Skeleton(skelData);
    var combined = new Spine.Skin("probe");
    combined.AddSkin(skelData.FindSkin("clothes/co_ao_choang"));
    combined.AddSkin(skelData.FindSkin(weaponSkin));
    sk.SetSkin(combined);
    foreach (var a in new[] { "idle", "move", "hurt", "die", "dance_win", "dance_reward", "unshackle", BookIdle, MeleeA, "anim_tam_xa/attack1.1" })
    {
        var anim = skelData.FindAnimation(a);
        if (anim == null) continue;
        var parts = new System.Collections.Generic.List<string>();
        foreach (var t in new[] { 0f, anim.Duration * 0.5f })
        {
            sk.SetToSetupPose();
            anim.Apply(sk, 0f, t, false, null, 1f, Spine.MixBlend.Setup, Spine.MixDirection.In);
            foreach (var sn in slots)
            {
                var slot = sk.FindSlot(sn);
                var col = slot != null ? slot.A : 0f;
                parts.Add(sn + "@" + t.ToString("0.00") + "=" + (slot?.Attachment?.Name ?? "-") + (slot != null && col < 0.05f ? "(a0)" : ""));
            }
        }
        log.AppendLine("PROBE " + weaponSkin + " " + a + ": " + string.Join(" ", parts));
    }
}

// ---------- Prefab hero ----------
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(PrefabPath) == null)
    UnityEditor.AssetDatabase.CopyAsset("Assets/_Game/Prefabs/Character/Heroes/Hero_Defalt/Hero_Default.prefab", PrefabPath);
var root = UnityEditor.PrefabUtility.LoadPrefabContents(PrefabPath);
root.name = "Hero_ShadowPrince";
var sa = root.GetComponent<Spine.Unity.SkeletonAnimation>();
sa.skeletonDataAsset = skel;
sa.initialSkinName = "clothes/khong_ao_choang";
sa.AnimationName = "idle";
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

// ---------- VFX world ----------
System.Action<UnityEngine.GameObject> vfxSorting = go =>
{
    foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(true)) { r.sortingLayerName = "VFX"; r.sortingOrder = 50; }
};
System.Func<string, string, UnityEngine.GameObject> etfxCopy = (src, name) =>
{
    var path = VfxOut + "/" + name + ".prefab";
    var srcGo = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(src);
    if (srcGo == null) { log.AppendLine("WARN missing " + src); return null; }
    var go = (UnityEngine.GameObject)UnityEngine.Object.Instantiate(srcGo);
    go.name = name;
    foreach (var mb in go.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(mb);
    foreach (var c in go.GetComponentsInChildren<UnityEngine.Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
    foreach (var rb in go.GetComponentsInChildren<UnityEngine.Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(rb);
    foreach (var l in go.GetComponentsInChildren<UnityEngine.Light>(true)) UnityEngine.Object.DestroyImmediate(l);
    vfxSorting(go);
    var saved = UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, path);
    UnityEngine.Object.DestroyImmediate(go);
    return saved;
};
var orbPf = etfxCopy(Etfx + "Missiles/Shadow/ShadowMissile.prefab", "Shadow_Orb");
var orbBoomPf = etfxCopy(Etfx + "Explosions/ShadowExplosion/ShadowExplosion.prefab", "Shadow_OrbBoom");

var tornadoPf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Psys + "vfx_attack2.prefab");
var spinPf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Psys + "vfx_attack3.prefab");
var boomPf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Psys + "eff_vet_no.prefab");
if (tornadoPf == null || spinPf == null || boomPf == null) log.AppendLine("WARN codex particle missing");

// Bí ngô: Spine vfx_attack_bingo (rơi bằng tween) + nổ particle eff_vet_no.
const string PumpkinPath = VfxOut + "/Shadow_PumpkinDrop.prefab";
{
    var go = new UnityEngine.GameObject("Shadow_PumpkinDrop");
    var child = new UnityEngine.GameObject("Pumpkin");
    child.transform.SetParent(go.transform, false);
    child.transform.localScale = UnityEngine.Vector3.one * WorldScale;
    var pSa = child.AddComponent<Spine.Unity.SkeletonAnimation>();
    pSa.skeletonDataAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>(SpineDir + "vfx_attack_bingo_SkeletonData.asset");
    pSa.AnimationName = "";
    pSa.Initialize(true);
    child.GetComponent<UnityEngine.MeshRenderer>().sortingLayerName = "VFX";
    child.GetComponent<UnityEngine.MeshRenderer>().sortingOrder = 50;
    var view = go.AddComponent<HeroTower.Hero.PumpkinDropView>();
    var so = new UnityEditor.SerializedObject(view);
    so.FindProperty("pumpkin").objectReferenceValue = pSa;
    so.FindProperty("explosionPrefab").objectReferenceValue = boomPf;
    so.FindProperty("explosionScale").vector3Value = UnityEngine.Vector3.one * WorldScale;
    so.ApplyModifiedPropertiesWithoutUndo();
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(go, PumpkinPath);
    UnityEngine.Object.DestroyImmediate(go);
}
var pumpkinPf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(PumpkinPath);
var pumpkinImpact = pumpkinPf.GetComponent<HeroTower.Hero.PumpkinDropView>().ImpactTime;
log.AppendLine("pumpkin impact " + pumpkinImpact.ToString("0.000"));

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
System.Func<string, HeroTower.Entities.WeaponAttackStep> step = animName => new HeroTower.Entities.WeaponAttackStep
{
    animationName = animName,
    fallbackDuration = skelData.FindAnimation(animName).Duration
};
System.Func<UnityEngine.GameObject, float, float, float, bool, float, HeroTower.Entities.WeaponAttackWorldVFXEvent> world = (pf, delay, y, scale, travel, travelDur) =>
    new HeroTower.Entities.WeaponAttackWorldVFXEvent
    {
        vfxPrefab = pf, delay = delay, worldOffset = new UnityEngine.Vector3(0f, y, 0f), localScale = UnityEngine.Vector3.one * scale,
        travelFromCaster = travel, travelDuration = travelDur, autoDestroyAfter = travel ? travelDur + 1.2f : 2f
    };
System.Func<float, float, HeroTower.Entities.WeaponAttackMotion> tween = (x, dur) => new HeroTower.Entities.WeaponAttackMotion
{
    enabled = true, mode = HeroTower.Entities.WeaponAttackMotionMode.Tween, delay = 0.1f,
    localPosition = new UnityEngine.Vector3(x, 0f, 0f), duration = dur, ease = DG.Tweening.Ease.OutQuad
};
System.Func<float, HeroTower.Entities.WeaponAttackMotion> back = dur => new HeroTower.Entities.WeaponAttackMotion
{
    enabled = true, mode = HeroTower.Entities.WeaponAttackMotionMode.ReturnToOrigin, delay = 0.1f, duration = dur, ease = DG.Tweening.Ease.OutQuad
};
System.Func<bool, HeroTower.Entities.WeaponAttackStep[], HeroTower.Entities.WeaponAttackSequence> seq = (flight, steps) =>
{
    var q = new HeroTower.Entities.WeaponAttackSequence { usesProjectileFlightTiming = flight };
    foreach (var s in steps)
    {
        var c = new HeroTower.Entities.WeaponAttackStep();
        UnityEditor.EditorJsonUtility.FromJsonOverwrite(UnityEditor.EditorJsonUtility.ToJson(s), c);
        q.steps.Add(c);
    }
    return q;
};
System.Func<string, UnityEngine.Sprite> sprite = n => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>("Assets/_Game/Sprites/Weapon/Shadow/" + n + ".png");

// ---------- Hit feel nguồn ----------
var srcUnarmed = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(DefWeapon + "Weapon_Unarmed.asset");
var srcSword1 = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(DefWeapon + "Weapon_Sword_1.asset");
var srcBow1 = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(DefWeapon + "Weapon_Bow_1.asset");
var slamHit = srcSword1.attackA.steps[0].hitEvents[0];
var lastC = srcSword1.attackC.steps[srcSword1.attackC.steps.Count - 1];
var bossHit = lastC.hitEvents[lastC.hitEvents.Count - 1];
HeroTower.Entities.AttackHitEvent comboHit = null;
var chronoSword = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset");
if (chronoSword != null)
    foreach (var s in chronoSword.attackChest.steps)
        if (s.animationName == "sword_attacks_2/sword_attacks_2_3" && s.hitEvents.Count > 0) comboHit = s.hitEvents[0];
if (comboHit == null) comboHit = slamHit;
HeroTower.Entities.AttackHitEvent bowHit = null;
foreach (var s in srcBow1.attackA.steps) if (s.hitEvents.Count > 0) { bowHit = s.hitEvents[0]; break; }
if (bowHit == null) bowHit = new HeroTower.Entities.AttackHitEvent();
// Hit sách chạy theo delay (không có arrow_release) → mỗi hit phải đếm đúng 1 tín hiệu, không kế thừa volley 3 mũi / VFX trúng của mũi tên.
bowHit = hitAt(bowHit, bowHit.delay);
bowHit.shotMode = HeroTower.Entities.BowShotMode.Single;
bowHit.multiShotCount = 1;
bowHit.hitVfxPrefab = null;
var bossBookHit = hitAt(bossHit, 0f);
bossBookHit.shotMode = HeroTower.Entities.BowShotMode.Single;
bossBookHit.multiShotCount = 1;
bossBookHit.hitVfxPrefab = null;

// ---------- Tay không ----------
var unarmed = (HeroTower.Entities.WeaponDataSO)copy(DefWeapon + "Weapon_Unarmed.asset", "Weapon_Unarmed_Shadow");
unarmed.skinName = "weapon/tay_khong";
unarmed.mapSprite = null;
unarmed.mapItemPrefab = null;
UnityEditor.EditorUtility.SetDirty(unarmed);

// ---------- Lưỡi hái ----------
var scythe = (HeroTower.Entities.WeaponDataSO)copy(DefWeapon + "Weapon_Sword_1.asset", "Weapon_Scythe_Shadow");
scythe.skinName = "weapon/luoi_hai";
scythe.mapSprite = sprite("Shadow_vk1");
scythe.mapItemPrefab = null;
scythe.equipAnimation = "";

// A: nhảy tới đập — đập lúc start_vfx_attack 0.967.
var jump = step(MeleeA);
jump.hitEvents.Add(hitAt(slamHit, 1.0f));
// B: giơ cao đập 0.833 → lốc xoáy chạy từ hero tới quái 0.4s.
var tornado = step(MeleeB);
tornado.hitEvents.Add(hitAt(slamHit, 1.25f));
tornado.worldTargetVfxEvents.Add(world(tornadoPf, 0.85f, 2.4f, WorldScale, true, 0.4f));
// Chest: xoay đỡ trên không (vòng sáng từ 0.067) rồi đâm, kết 1.267.
var spin = step(MeleeChest);
spin.hitEvents.Add(hitAt(comboHit, 1.3f));
spin.vfxEvents.Add(new HeroTower.Entities.WeaponAttackVFXEvent
{
    vfxPrefab = spinPf, delay = 0.0667f, offset = new UnityEngine.Vector3(0f, 2.1f, 0f), localScale = UnityEngine.Vector3.one * SlotScale
});

scythe.attackA = seq(true, new[] { jump });
scythe.attackB = seq(true, new[] { tornado });
scythe.attackTrap = seq(true, new[] { tornado });
scythe.attackChest = seq(true, new[] { spin });
// Boss: nhảy đập → xoay đâm → lốc xoáy (Boss chết ở hit lốc).
var bossTornado = step(MeleeB);
bossTornado.hitEvents.Add(hitAt(bossHit, 1.25f));
bossTornado.worldTargetVfxEvents.Add(world(tornadoPf, 0.85f, 2.4f, WorldScale, true, 0.4f));
var bossJump = step(MeleeA);
bossJump.hitEvents.Add(hitAt(comboHit, 1.0f));
scythe.attackC = seq(true, new[] { bossJump, spin, bossTornado });
UnityEditor.EditorUtility.SetDirty(scythe);

// ---------- Sách (Bow) ----------
var book = (HeroTower.Entities.WeaponDataSO)copy(DefWeapon + "Weapon_Bow_1.asset", "Weapon_Book_Shadow");
book.skinName = "weapon/quyen_sach";
book.mapSprite = sprite("Shadow_book");
book.mapItemPrefab = null;
book.equipAnimation = "";
book.idleArrowPrefab = null;

// Bí ngô: x.1 giơ tay + lướt tới, bí ngô hiện 0.4 → chạm sau pumpkinImpact; x.2 lướt về.
var pumpCast = step("anim_tam_xa/attack1.1");
pumpCast.disableAim = true;
pumpCast.motion = tween(DashX, 0.2f);
var pumpHit = hitAt(bowHit, 0.4f + pumpkinImpact);
pumpHit.playTargetHurt = true;
pumpCast.hitEvents.Add(pumpHit);
pumpCast.worldTargetVfxEvents.Add(world(pumpkinPf, 0.4f, 0f, 1f, false, 0.4f));
pumpCast.worldTargetVfxEvents[0].autoDestroyAfter = 0f;
var pumpBack = step("anim_tam_xa/attack1.2");
pumpBack.disableAim = true;
pumpBack.motion = back(0.25f);

// Cầu tím: 2.1 lướt tới + ném 0.45, bay 0.35 → hit 0.8 + nổ; 2.2 lướt về.
var orbCast = step("anim_tam_xa/attack2.1");
orbCast.disableAim = true;
orbCast.motion = tween(DashX, 0.2f);
var orbHit = hitAt(bowHit, 0.8f);
orbHit.hitVfxPrefab = orbBoomPf;
orbCast.hitEvents.Add(orbHit);
orbCast.worldTargetVfxEvents.Add(world(orbPf, 0.45f, 1f, 1f, true, 0.35f));
var orbBack = step("anim_tam_xa/attack2.2");
orbBack.disableAim = true;
orbBack.motion = back(0.25f);

book.attackA = seq(false, new[] { pumpCast, pumpBack });
book.attackTrap = seq(false, new[] { pumpCast, pumpBack });
book.attackB = seq(false, new[] { orbCast, orbBack });
book.attackChest = seq(false, new[] { orbCast, orbBack });
var bossPump = step("anim_tam_xa/attack1.1");
bossPump.disableAim = true;
bossPump.motion = tween(DashX, 0.2f);
bossPump.hitEvents.Add(hitAt(bossBookHit, 0.4f + pumpkinImpact));
bossPump.worldTargetVfxEvents.Add(world(pumpkinPf, 0.4f, 0f, 1f, false, 0.4f));
bossPump.worldTargetVfxEvents[0].autoDestroyAfter = 0f;
book.attackC = seq(false, new[] { orbCast, orbBack, bossPump, pumpBack });
foreach (var q in new[] { book.attackA, book.attackB, book.attackC, book.attackChest, book.attackTrap })
{
    q.flyArrowPrefabOverride = null;
    foreach (var s in q.steps) s.flyArrowPrefabOverride = null;
}
UnityEditor.EditorUtility.SetDirty(book);

// ---------- Pairs ----------
var weaponPairs = new System.Collections.Generic.List<HeroTower.Hero.HeroWeaponPair> { new HeroTower.Hero.HeroWeaponPair { source = srcUnarmed, hero = unarmed } };
for (int i = 1; i <= 3; i++)
    weaponPairs.Add(new HeroTower.Hero.HeroWeaponPair { source = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(DefWeapon + "Weapon_Sword_" + i + ".asset"), hero = scythe });
for (int i = 1; i <= 3; i++)
    weaponPairs.Add(new HeroTower.Hero.HeroWeaponPair { source = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(DefWeapon + "Weapon_Bow_" + i + ".asset"), hero = book });

// ---------- Skins ----------
var srcOriginal = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.SkinDataSO>(DefSkin + "Skin_Original.asset");
var normal = (HeroTower.Entities.SkinDataSO)copy(DefSkin + "Skin_Original.asset", "Skin_Original_Shadow");
normal.skinName = "clothes/khong_ao_choang";
normal.equipAnimation = "";
normal.mapSprite = null;
normal.mapItemPrefab = null;
UnityEditor.EditorUtility.SetDirty(normal);
var armor = (HeroTower.Entities.SkinDataSO)copy(DefSkin + "Skin_1.asset", "Skin_Armor_Shadow");
armor.skinName = "clothes/co_ao_choang";
armor.equipAnimation = "";
armor.mapSprite = sprite("Shadow_ao_choang");
armor.mapItemPrefab = null;
UnityEditor.EditorUtility.SetDirty(armor);
var skinPairs = new System.Collections.Generic.List<HeroTower.Hero.HeroSkinPair> { new HeroTower.Hero.HeroSkinPair { source = srcOriginal, hero = normal } };
for (int i = 1; i <= 3; i++)
    skinPairs.Add(new HeroTower.Hero.HeroSkinPair { source = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.SkinDataSO>(DefSkin + "Skin_" + i + ".asset"), hero = armor });

// ---------- Hero ----------
var heroPath = Dir + "/Hero_ShadowPrince.asset";
var hero = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDataSO>(heroPath);
if (hero == null)
{
    hero = UnityEngine.ScriptableObject.CreateInstance<HeroTower.Hero.HeroDataSO>();
    UnityEditor.AssetDatabase.CreateAsset(hero, heroPath);
}
hero.heroId = "Shadow_prince";
hero.displayName = "Shadow Prince";
hero.priceLabel = "4.99";
hero.icon = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>("Assets/_Game/Sprites/Icon Skin/Shadow_prince.png");
if (hero.icon == null) log.AppendLine("WARN icon sprite missing");
var prefabGuid = UnityEditor.AssetDatabase.AssetPathToGUID(PrefabPath);
hero.modelPrefab = new UnityEngine.AddressableAssets.AssetReferenceGameObject(prefabGuid);
hero.weapons = weaponPairs;
hero.skins = skinPairs;
hero.godWeapon = null;
hero.godSkin = null;
hero.locomotion = new System.Collections.Generic.List<HeroTower.Hero.HeroLocomotionEntry>
{
    new HeroTower.Hero.HeroLocomotionEntry { anyClothes = true, anyWeapon = true, idle = "idle", moves = new System.Collections.Generic.List<string> { "move" } },
    new HeroTower.Hero.HeroLocomotionEntry
    {
        anyClothes = true, anyWeapon = false, weapon = HeroTower.Shared.WeaponType.Bow,
        idle = BookIdle, moves = new System.Collections.Generic.List<string> { "move" }
    }
};
hero.homeSkins = new System.Collections.Generic.List<string> { "clothes/co_ao_choang", "weapon/luoi_hai" };
hero.homeIdleAnimation = "idle";
hero.homeSpecialAnimation = "";
hero.homeScale = 1f;
UnityEditor.EditorUtility.SetDirty(hero);

var db = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDatabaseSO>("Assets/_Game/Data/Configs/Hero/HeroDatabase.asset");
var dbSo = new UnityEditor.SerializedObject(db);
var list = dbSo.FindProperty("heroes");
bool found = false;
for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == hero) found = true;
if (!found) { list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = hero; }
dbSo.ApplyModifiedPropertiesWithoutUndo();

// ---------- Shop: IAP, productId trống = chưa bán ----------
var shop = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Shop.HeroShopConfigSO>("Assets/_Game/Data/Configs/Shop/HeroShopConfig.asset");
if (shop != null && !shop.TryGetByHeroId("Shadow_prince", out _))
{
    shop.entries.Add(new HeroTower.Shop.HeroShopEntry { heroId = "Shadow_prince", kind = HeroTower.Shop.PetPriceKind.Iap, productId = "", fallbackPrice = "$4.99" });
    UnityEditor.EditorUtility.SetDirty(shop);
}

// ---------- Addressables ----------
var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
var group = settings.FindGroup("Hero_Models");
var entry = settings.CreateOrMoveEntry(prefabGuid, group);
entry.address = "Hero_ShadowPrince";
UnityEditor.EditorUtility.SetDirty(settings);
UnityEditor.EditorUtility.SetDirty(group);

UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("weapons " + weaponPairs.Count + " skins " + skinPairs.Count + " db+" + (!found) + " addr=" + entry.address + " group=" + group.Name);
foreach (var w in new[] { unarmed, scythe, book })
    foreach (var (n, q) in new[] { ("A", w.attackA), ("B", w.attackB), ("C", w.attackC), ("Chest", w.attackChest), ("Trap", w.attackTrap) })
    {
        var parts = new System.Collections.Generic.List<string>();
        if (q != null) foreach (var s in q.steps) parts.Add(s.animationName + "(hit " + s.hitEvents.Count + ", vfx " + s.vfxEvents.Count + ", world " + s.worldTargetVfxEvents.Count + ")");
        log.AppendLine("  " + w.name + " skin=" + w.skinName + " " + n + ": " + string.Join(" > ", parts));
    }
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\869922709609\scratchpad\shadow_build.txt", log.ToString());
return "ok";
