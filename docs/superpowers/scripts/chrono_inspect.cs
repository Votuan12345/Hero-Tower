// LỖI THỜI (2026-12-09): usesProjectileFlightTiming / projectileFlightTiming đã bị thay bằng WeaponAttackStep.delivery — script này không biên dịch được nữa, đừng chạy lại.
// Đọc data hero mặc định + prefab Hero_Default để dựng Chrono Knight (chỉ đọc).
var log = new System.Text.StringBuilder();
var hero = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDataSO>("Assets/_Game/Data/Configs/Hero/Hero_Default.asset");
System.Func<HeroTower.Entities.WeaponAttackSequence, string> seq = s =>
{
    if (s == null || s.steps == null) return "-";
    var parts = new System.Collections.Generic.List<string>();
    foreach (var st in s.steps)
        parts.Add(st.animationName + "(hit" + st.hitEvents.Count + ",vfx" + st.vfxEvents.Count + ",wvfx" + st.worldTargetVfxEvents.Count + ",rel" + st.releaseVfxEvents.Count + ",aud" + st.audioEvents.Count + ",final" + st.hasFinalShot + ",motion" + st.motion.enabled + ")");
    return string.Join(" | ", parts) + " flight=" + s.usesProjectileFlightTiming;
};
foreach (var p in hero.weapons)
{
    var w = p.source;
    log.AppendLine("W " + UnityEditor.AssetDatabase.GetAssetPath(w) + " type=" + w.weaponType + " tier=" + w.tier + " skin=" + w.skinName + " map=" + (w.mapSprite ? w.mapSprite.name : "-") + " equip=" + w.equipAnimation
        + " idleArrow=" + (w.idleArrowPrefab ? w.idleArrowPrefab.name : "-") + " fly=" + (w.flyArrowPrefab ? w.flyArrowPrefab.name : "-"));
    log.AppendLine("   A: " + seq(w.attackA));
    log.AppendLine("   B: " + seq(w.attackB));
    log.AppendLine("   C: " + seq(w.attackC));
    log.AppendLine("   Chest: " + seq(w.attackChest));
}
foreach (var p in hero.skins)
{
    var so = new UnityEditor.SerializedObject(p.source);
    var it = so.GetIterator(); it.NextVisible(true);
    var sb = new System.Text.StringBuilder();
    while (it.NextVisible(false)) sb.Append(it.name + "=" + (it.propertyType == UnityEditor.SerializedPropertyType.String ? it.stringValue : it.propertyType == UnityEditor.SerializedPropertyType.Enum ? it.enumNames[it.enumValueIndex] : it.propertyType == UnityEditor.SerializedPropertyType.ObjectReference ? (it.objectReferenceValue ? it.objectReferenceValue.name : "null") : it.propertyType.ToString()) + "; ");
    log.AppendLine("S " + UnityEditor.AssetDatabase.GetAssetPath(p.source) + " " + sb);
}
log.AppendLine("God W " + UnityEditor.AssetDatabase.GetAssetPath(hero.godWeapon) + " S " + UnityEditor.AssetDatabase.GetAssetPath(hero.godSkin));

System.Action<UnityEngine.Transform, int> dump = null;
dump = (t, d) =>
{
    var comps = string.Join(",", System.Linq.Enumerable.Select(t.GetComponents<UnityEngine.Component>(), c => c == null ? "null" : c.GetType().Name));
    var bf = t.GetComponent<Spine.Unity.BoneFollower>();
    log.AppendLine(new string(' ', d * 2) + t.name + (t.gameObject.activeSelf ? "" : " (off)") + " lp=" + t.localPosition + " ls=" + t.localScale + " [" + comps + "]" + (bf ? " bone=" + bf.boneName : ""));
    foreach (UnityEngine.Transform c in t) dump(c, d + 1);
};
var pf = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/_Game/Prefabs/Character/Heroes/Hero_Default.prefab");
dump(pf.transform, 0);
foreach (var comp in pf.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true))
{
    if (comp == null) continue;
    var n = comp.GetType().Name;
    if (n != "PlayerSpineAnimator" && n != "HeroModelView" && n != "SpineAimController" && n != "PlayerAppearanceController") continue;
    var so = new UnityEditor.SerializedObject(comp);
    var it = so.GetIterator(); it.NextVisible(true);
    while (it.NextVisible(false))
        log.AppendLine("  " + n + "." + it.name + " = " + (it.propertyType == UnityEditor.SerializedPropertyType.ObjectReference ? (it.objectReferenceValue ? it.objectReferenceValue.name : "null") : it.propertyType == UnityEditor.SerializedPropertyType.String ? it.stringValue : it.propertyType == UnityEditor.SerializedPropertyType.Float ? it.floatValue.ToString() : it.propertyType.ToString()));
}
UnityEditor.PrefabUtility.UnloadPrefabContents(pf);

var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
var e = settings.FindAssetEntry(UnityEditor.AssetDatabase.AssetPathToGUID("Assets/_Game/Prefabs/Character/Heroes/Hero_Test.prefab"));
log.AppendLine("Hero_Test addr: " + (e == null ? "none" : e.parentGroup.Name + " / " + e.address));
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\8678e78dc92d87aa\e93093bf-3503-4c12-9c9b-d599e29aaa2e\scratchpad\chrono_inspect.txt", log.ToString());
return "ok";
