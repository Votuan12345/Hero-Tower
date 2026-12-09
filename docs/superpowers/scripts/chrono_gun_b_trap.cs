// LỖI THỜI (2026-12-09): usesProjectileFlightTiming / projectileFlightTiming đã bị thay bằng WeaponAttackStep.delivery — script này không biên dịch được nữa, đừng chạy lại.
// Chỉ cập nhật Weapon_Gun_1..3_Chrono: B = ban_sung2 (lấy từ step A, đổi anim), Trap = copy A. Không đụng A/C/prefab.
var log = "";
var skel = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>("Assets/_Game/Model_Spine/Character/Chrono Knight/hero_Chrono_knight_SkeletonData.asset").GetSkeletonData(true);
const string Gun2 = "anim_vk_moi/ban_sung2";
float firstShot = 0f;
foreach (var tl in skel.FindAnimation(Gun2).Timelines)
    if (tl is Spine.EventTimeline et) { foreach (var e in et.Events) if (e.Data.Name == "stard_gun") { firstShot = e.Time; break; } }
System.Func<HeroTower.Entities.WeaponAttackStep, HeroTower.Entities.WeaponAttackStep> clone = s =>
{
    var c = new HeroTower.Entities.WeaponAttackStep();
    UnityEditor.EditorJsonUtility.FromJsonOverwrite(UnityEditor.EditorJsonUtility.ToJson(s), c);
    return c;
};
for (int i = 1; i <= 3; i++)
{
    var path = "Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Gun_" + i + "_Chrono.asset";
    var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(path);
    var a = w.attackA.steps[0];
    var b = clone(a);
    b.animationName = Gun2;
    b.hasFinalShot = false;
    foreach (var au in b.audioEvents) au.delay = firstShot;
    b.fallbackDuration = skel.FindAnimation(Gun2).Duration;
    w.attackB = new HeroTower.Entities.WeaponAttackSequence { usesProjectileFlightTiming = w.attackA.usesProjectileFlightTiming };
    w.attackB.steps.Add(b);
    w.attackTrap = new HeroTower.Entities.WeaponAttackSequence { usesProjectileFlightTiming = w.attackA.usesProjectileFlightTiming };
    w.attackTrap.steps.Add(clone(a));
    UnityEditor.EditorUtility.SetDirty(w);
    log += w.name + " A=" + w.attackA.steps[0].animationName + " B=" + w.attackB.steps[0].animationName + " Trap=" + w.attackTrap.steps[0].animationName + " C=" + w.attackC.steps[0].animationName + "; ";
}
UnityEditor.AssetDatabase.SaveAssets();
return log;
