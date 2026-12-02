// Chrono chỉ có 1 kiếm, 1 súng, 1 giáp (không chia nấc): đổi tên asset nấc 1 và trỏ cả 3 nấc item vào nó.
// Asset nấc 2/3 cũ để nguyên, không còn được tham chiếu (user tự quyết xoá). Idempotent.
const string Dir = "Assets/_Game/Data/Configs/Hero/ChronoKnight/";
var log = "";
foreach (var (from, to) in new[] { ("Weapon_Sword_1_Chrono", "Weapon_Sword_Chrono"), ("Weapon_Gun_1_Chrono", "Weapon_Gun_Chrono"), ("Skin_Armor_1_Chrono", "Skin_Armor_Chrono") })
{
    if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(Dir + from + ".asset") != null)
    { var err = UnityEditor.AssetDatabase.RenameAsset(Dir + from + ".asset", to); log += from + "->" + to + (string.IsNullOrEmpty(err) ? " ok; " : " ERR " + err + "; "); }
}
var sword = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(Dir + "Weapon_Sword_Chrono.asset");
var gun = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(Dir + "Weapon_Gun_Chrono.asset");
var armor = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.SkinDataSO>(Dir + "Skin_Armor_Chrono.asset");
var hero = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDataSO>(Dir + "Hero_ChronoKnight.asset");
foreach (var p in hero.weapons)
{
    if (p.source == null) continue;
    if (p.source.weaponType == HeroTower.Shared.WeaponType.Sword) p.hero = sword;
    else if (p.source.weaponType == HeroTower.Shared.WeaponType.Bow) p.hero = gun;
    log += p.source.name + "=>" + (p.hero ? p.hero.name : "null") + "; ";
}
foreach (var p in hero.skins)
{
    if (p.source == null) continue;
    if (p.source.clothesType == HeroTower.Shared.ClothesType.Armor) p.hero = armor;
    log += p.source.name + "=>" + (p.hero ? p.hero.name : "null") + "; ";
}
UnityEditor.EditorUtility.SetDirty(hero);
UnityEditor.AssetDatabase.SaveAssets();
return log;
