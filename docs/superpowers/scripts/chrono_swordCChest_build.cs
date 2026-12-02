// Chuỗi Boss (attackC) + rương (attackChest) kiếm Chrono (user chốt 2026-12-02): dùng y VFX hero cũ nhưng bản Chrono.
// Offset/góc/scale/delay + hit lấy từ Weapon_Sword_1 (anim 2 hero giống hệt). Shafts/Flash giữ bản DarkBlue như đòn A. Idempotent.
const string Ch = "Assets/_Game/Model_Spine/Character/Chrono Knight/Particle System/Sword/";
System.Func<string, UnityEngine.GameObject> L = p => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
var slashB = L(Ch + "SwordSlashB_Chrono.prefab");
var slashA = L(Ch + "Chop3_Slash_Chrono.prefab");
var ground = L(Ch + "Chop4_Ground_Chrono.prefab");
var shafts = L("Assets/_Game/Prefabs/Particle/Combat/Shafts Streched DarkBlue Variant.prefab");
var flash = L("Assets/_Game/Prefabs/Particle/Combat/Player/Sword/FlashDarkBlue Variant.prefab");
if (!slashB || !slashA || !ground || !shafts || !flash) return "missing prefab";
var map = new System.Collections.Generic.Dictionary<string, UnityEngine.GameObject>
{
    { "Sword Slash B - DarkBlue Variant", slashB }, { "Sword Slash B - Blue", slashB },
    { "Sword Slash A -DarkBlue Variant", slashA }, { "Crater_DarkBlue Variant", ground },
    { "Shafts Streched Blue", shafts }, { "Shafts Streched DarkBlue Variant", shafts },
    { "FlashBlue", flash }, { "FlashDarkBlue Variant", flash },
};
var defW = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/Hero_Default/Weapon_Data/Weapon_Sword_1.asset");
var w = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Entities.WeaponDataSO>("Assets/_Game/Data/Configs/Hero/ChronoKnight/Weapon_Sword_Chrono.asset");
var log = new System.Text.StringBuilder();
void Copy(HeroTower.Entities.WeaponAttackVFXEvent d, HeroTower.Entities.WeaponAttackVFXEvent c)
{
    var name = d.vfxPrefab ? d.vfxPrefab.name : "";
    c.vfxPrefab = map.TryGetValue(name, out var p) ? p : d.vfxPrefab;
    c.delay = d.delay; c.offset = d.offset; c.localRotation = d.localRotation; c.localScale = d.localScale;
    if (c.vfxPrefab == ground) { c.offset = new UnityEngine.Vector3(-2.2f, 0f, 0f); c.localRotation = UnityEngine.Vector3.zero; c.localScale = UnityEngine.Vector3.one; }
    log.Append(name + "->" + (c.vfxPrefab ? c.vfxPrefab.name : "null") + "; ");
}
foreach (var (dn, ds, cs) in new[] { ("C", defW.attackC, w.attackC), ("Chest", defW.attackChest, w.attackChest) })
{
    if (ds.steps.Count != cs.steps.Count) return dn + " step count differs";
    for (int i = 0; i < ds.steps.Count; i++)
    {
        var d = ds.steps[i]; var c = cs.steps[i];
        if (d.animationName != c.animationName) return dn + " anim differs at " + i;
        if (d.vfxEvents.Count != c.vfxEvents.Count) return dn + " vfx count differs at " + i;
        for (int j = 0; j < d.vfxEvents.Count; j++) Copy(d.vfxEvents[j], c.vfxEvents[j]);
        var dm = d.motion?.vfxEvents; var cm = c.motion?.vfxEvents;
        if (dm != null && cm != null)
        {
            if (dm.Count != cm.Count) return dn + " motion vfx count differs at " + i;
            for (int j = 0; j < dm.Count; j++) Copy(dm[j], cm[j]);
        }
        if (d.hitEvents.Count != c.hitEvents.Count) return dn + " hit count differs at " + i;
        for (int j = 0; j < d.hitEvents.Count; j++) c.hitEvents[j].delay = d.hitEvents[j].delay;
        log.AppendLine();
    }
}
UnityEditor.EditorUtility.SetDirty(w);
UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(@"C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/e8fab47f-f88f-4932-98a7-1b2aa0544695/scratchpad/cchest_log.txt", log.ToString());
return "ok";
