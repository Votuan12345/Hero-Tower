// Gán Hero_Fly vào dòng locomotion clothes=Armor của Hero_ChronoKnight (sfx bay theo đồ mặc). Idempotent.
var hero = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Hero_ChronoKnight.asset");
var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>("Assets/_Game/AudioClip/Hero_Fly.ogg");
if (hero == null || clip == null) return "missing hero or clip";
var log = new System.Text.StringBuilder();
foreach (var e in hero.locomotion)
{
    if (e == null || e.anyClothes || e.clothes != HeroTower.Shared.ClothesType.Armor) continue;
    e.moveLoopSfx = clip;
    log.Append("armor row -> " + clip.name + "; ");
}
if (log.Length == 0) return "no Armor row";
UnityEditor.EditorUtility.SetDirty(hero);
UnityEditor.AssetDatabase.SaveAssetIfDirty(hero);
return log.ToString();
