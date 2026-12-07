// Chrono bay: khe chân–đất 1 unit; anim fly tự nâng chân ~1.42–1.59 unit (đo xương leg_*_original2/3) → flyAnimLift 1.45. Idempotent.
var hero = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Hero_ChronoKnight.asset");
if (hero == null) return "missing hero";
var log = new System.Text.StringBuilder();
foreach (var e in hero.locomotion)
{
    if (e == null || e.anyClothes || e.clothes != HeroTower.Shared.ClothesType.Armor) continue;
    e.flyHeight = 1f;
    e.flyAnimLift = 1.45f;
    e.takeOffLandDuration = 0.25f;
    log.Append("armor row: flyHeight=1 lift=1.45 dur=0.25; ");
}
if (log.Length == 0) return "no Armor row";
UnityEditor.EditorUtility.SetDirty(hero);
UnityEditor.AssetDatabase.SaveAssetIfDirty(hero);
return log.ToString();
