// LỖI THỜI (2026-12-09): usesProjectileFlightTiming / projectileFlightTiming đã bị thay bằng WeaponAttackStep.delivery — script này không biên dịch được nữa, đừng chạy lại.
// Điền lại attackChest của Weapon_Scythe_Shadow (attacks_3: xoay đỡ + đâm), giống shadow_build.cs. Chỉ đụng attackChest.
var log = new System.Text.StringBuilder();
const string Path = "Assets/_Game/Data/Configs/Hero/ShadowPrince/Weapon_Scythe_Shadow.asset";
const string Anim = "anim_tam_gan/attacks_3";
var scythe = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(Path);
var skel = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>("Assets/_Game/Model_Spine/Character/Shadow Prince/hero_Shadow_prince_SkeletonData.asset");
var spinPf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Model_Spine/Character/Shadow Prince/Particle Systems/vfx_attack3.prefab");
var sword1 = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/Hero_Default/Weapon_Data/Weapon_Sword_1.asset");
var chrono = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset");

HeroTower.Entities.AttackHitEvent src = null;
if (chrono != null)
    foreach (var s in chrono.attackChest.steps)
        if (s.animationName == "sword_attacks_2/sword_attacks_2_3" && s.hitEvents.Count > 0) src = s.hitEvents[0];
if (src == null) src = sword1.attackA.steps[0].hitEvents[0];
var hit = new HeroTower.Entities.AttackHitEvent();
UnityEditor.EditorJsonUtility.FromJsonOverwrite(UnityEditor.EditorJsonUtility.ToJson(src), hit);
hit.delay = 1.3f;

var spin = new HeroTower.Entities.WeaponAttackStep
{
    animationName = Anim,
    fallbackDuration = skel.GetSkeletonData(true).FindAnimation(Anim).Duration
};
spin.hitEvents.Add(hit);
spin.vfxEvents.Add(new HeroTower.Entities.WeaponAttackVFXEvent
{
    vfxPrefab = spinPf, delay = 0.0667f, offset = new UnityEngine.Vector3(0f, 2.1f, 0f), localScale = UnityEngine.Vector3.one * 0.35f
});

UnityEditor.Undo.RecordObject(scythe, "Restore Scythe Chest");
scythe.attackChest = new HeroTower.Entities.WeaponAttackSequence { usesProjectileFlightTiming = true };
scythe.attackChest.steps.Add(spin);
UnityEditor.EditorUtility.SetDirty(scythe);
UnityEditor.AssetDatabase.SaveAssetIfDirty(scythe);

log.AppendLine($"chest steps={scythe.attackChest.steps.Count} anim={spin.animationName} dur={spin.fallbackDuration:0.000} hit={hit.delay} feel={hit.feelType} vfx={(spinPf != null ? spinPf.name : "NULL")} src={(src != null ? "ok" : "null")}");
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/s/869922709609/scratchpad/chest_restore.txt", log.ToString());
return log.ToString();
