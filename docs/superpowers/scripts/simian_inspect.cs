// Đọc (chỉ đọc) prefab Hero_Default / Hero_ChronoKnight, Player/Model/SlotVFX và bảng đồ để dựng Divine Simian.
var log = new System.Text.StringBuilder();
System.Action<UnityEngine.Transform, string> dump = null;
dump = (t, ind) =>
{
    var comps = new System.Collections.Generic.List<string>();
    foreach (var c in t.GetComponents<UnityEngine.Component>())
    {
        if (c == null) { comps.Add("MISSING"); continue; }
        var n = c.GetType().Name;
        if (c is Spine.Unity.BoneFollower bf) n += "(" + bf.boneName + ")";
        comps.Add(n);
    }
    log.AppendLine(ind + t.name + (t.gameObject.activeSelf ? "" : " [off]") + " lp=" + t.localPosition + " ls=" + t.localScale + " lr=" + t.localEulerAngles + " {" + string.Join(",", comps) + "}");
    foreach (UnityEngine.Transform ch in t) dump(ch, ind + "  ");
};
foreach (var p in new[] { "Assets/_Game/Prefabs/Character/Heroes/Hero_Defalt/Hero_Default.prefab", "Assets/_Game/Prefabs/Character/Heroes/ChronoKnight/Hero_ChronoKnight.prefab" })
{
    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p);
    log.AppendLine("== " + p);
    dump(go.transform, "");
    var anim = go.GetComponent<HeroTower.Player.PlayerSpineAnimator>();
    var so = new UnityEditor.SerializedObject(anim);
    var it = so.GetIterator(); it.NextVisible(true);
    while (it.NextVisible(false))
        log.AppendLine("   anim." + it.name + "=" + (it.propertyType == UnityEditor.SerializedPropertyType.String ? it.stringValue : it.propertyType == UnityEditor.SerializedPropertyType.ObjectReference ? (it.objectReferenceValue ? it.objectReferenceValue.name : "null") : it.propertyType == UnityEditor.SerializedPropertyType.Float ? it.floatValue.ToString() : it.propertyType.ToString()));
    var sa = go.GetComponent<Spine.Unity.SkeletonAnimation>();
    log.AppendLine("   skin=" + sa.initialSkinName + " anim=" + sa.AnimationName + " mr.sortLayer=" + go.GetComponent<UnityEngine.MeshRenderer>().sortingLayerName + "/" + go.GetComponent<UnityEngine.MeshRenderer>().sortingOrder);
}
var player = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Game/Prefabs/Character/Player.prefab");
var model = player.transform.Find("Model");
log.AppendLine("== Player/Model");
foreach (UnityEngine.Transform ch in model) log.AppendLine("  " + ch.name + " lp=" + ch.localPosition + " ls=" + ch.localScale + " lr=" + ch.localEulerAngles);
log.AppendLine("Model lp=" + model.localPosition + " ls=" + model.localScale);
foreach (var hp in new[] { "Assets/_Game/Data/Configs/Hero/Hero_Default/Hero_Default.asset", "Assets/_Game/Data/Configs/Hero/ChronoKnight/Hero_ChronoKnight.asset" })
{
    var hero = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDataSO>(hp);
    log.AppendLine("== " + hp + " god=" + (hero.godWeapon ? hero.godWeapon.name : "-") + "/" + (hero.godSkin ? hero.godSkin.name : "-"));
    foreach (var w in hero.weapons) log.AppendLine("  W " + (w.source ? UnityEditor.AssetDatabase.GetAssetPath(w.source) : "null") + " -> " + (w.hero ? w.hero.name : "null"));
    foreach (var s in hero.skins) log.AppendLine("  S " + (s.source ? UnityEditor.AssetDatabase.GetAssetPath(s.source) : "null") + " -> " + (s.hero ? s.hero.name + " equip=" + s.hero.equipAnimation : "null"));
}
var db = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Hero.HeroDatabaseSO>("Assets/_Game/Data/Configs/Hero/HeroDatabase.asset");
var dbSo = new UnityEditor.SerializedObject(db);
foreach (UnityEditor.SerializedProperty e in dbSo.GetIterator()) { if (e.name == "heroes") { for (int i = 0; i < e.arraySize; i++) log.AppendLine("DB " + (e.GetArrayElementAtIndex(i).objectReferenceValue ? e.GetArrayElementAtIndex(i).objectReferenceValue.name : "null")); break; } }
var skel = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>("Assets/_Game/Model_Spine/Character/Divine Simian/hero_Divine_simian_SkeletonData.asset");
var sd = skel.GetSkeletonData(false);
log.AppendLine("Simian skel ok=" + (sd != null) + " defaultMix=" + skel.defaultMix + " scale=" + skel.scale);
if (sd != null) foreach (var b in new[] { "arrow", "bow", "hand_re", "charge_point", "gay_nhu_y", "gay_nhu_y2" }) log.AppendLine("  bone " + b + "=" + (sd.FindBone(b) != null));
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\276879827534\scratchpad\simian_inspect.txt", log.ToString());
return "ok";
