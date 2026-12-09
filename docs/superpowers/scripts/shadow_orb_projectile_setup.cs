// Đòn cầu sách Shadow = CastProjectile (spec 2026-12-09-shadow-book-ranged-delivery-design.md, Bước 1). Chạy lại an toàn.
// Chỉ ghi data. Hình đạn Shadow_OrbProjectile do shadow_orb_projectile_arcane.cs dựng.
// Step anim_tam_xa/attack2.1 ở B/C/Chest: delivery CastProjectile, releaseDelay = delay cũ của world event OrbBolt (0.45),
//    đạn = Shadow_OrbProjectile, hit[0] GroupPerEnemy, bỏ world event OrbBolt. Không đụng các field khác.
const string VfxDir = "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Vfx/";
const string BookPath = "Assets/_Game/Data/Configs/Hero/ShadowPrince/Weapon_Book_Shadow.asset";
var log = new System.Text.StringBuilder();

var projPath = VfxDir + "Shadow_OrbProjectile.prefab";
var projectile = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Player.ArrowProjectile>(projPath);
if (projectile == null) return "Thiếu Shadow_OrbProjectile: tạo prefab rỗng có ArrowProjectile rồi chạy shadow_orb_projectile_arcane.cs";

var book = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>(BookPath);
foreach (var (name, seq) in new[] { ("B", book.attackB), ("C", book.attackC), ("Chest", book.attackChest) })
foreach (var step in seq.steps)
{
    if (step.animationName != "anim_tam_xa/attack2.1") continue;
    var bolt = step.worldTargetVfxEvents.Find(w => w.vfxPrefab != null && w.vfxPrefab.name == "Shadow_OrbBolt");
    if (bolt != null) step.releaseDelay = bolt.delay;
    else if (step.delivery != HeroTower.Entities.BowStepDelivery.CastProjectile) step.releaseDelay = 0.45f;
    step.worldTargetVfxEvents.RemoveAll(w => w.vfxPrefab != null && w.vfxPrefab.name == "Shadow_OrbBolt");
    step.delivery = HeroTower.Entities.BowStepDelivery.CastProjectile;
    step.flyArrowPrefabOverride = projectile;
    step.overrideArrowTransform = true;
    step.idleArrowTransformOverride = new HeroTower.Entities.ArrowIconTranform();
    step.flyArrowTransformOverride = new HeroTower.Entities.ArrowIconTranform();
    if (step.hitEvents.Count > 0) step.hitEvents[0].shotMode = HeroTower.Entities.BowShotMode.GroupPerEnemy;
    log.AppendLine($"{name} {step.animationName}: Cast release={step.releaseDelay} hits={step.hitEvents.Count} world={step.worldTargetVfxEvents.Count} vfx={step.vfxEvents.Count}");
}
UnityEditor.EditorUtility.SetDirty(book);
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
