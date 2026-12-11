// Khỉ bậc 2/3 (bước 0 + 1). Chạy lại được: asset đã có thì chỉ cập nhật field, prefab ghi đè tại chỗ (giữ GUID).
// Bước 0: giáp co_giap → giap1 (Spine xuất lại đổi tên), mây di chuyển = idle (cloud_ride sửa tay đã mất, vốn là bản copy idle).
const string D = "Assets/_Game/Data/Configs/Hero/DivineSimian/";
const string DEF = "Assets/_Game/Data/Configs/Hero/Hero_Default/";
const string IP = "Assets/_Game/Prefabs/Character/Heroes/DivineSimian/Weapon/";
const string CP = "Assets/_Game/Prefabs/Character/Heroes/DivineSimian/Cloud/";
const string SP = "Assets/_Game/Sprites/Weapon/DivineSimian/";
const string SPINE = "Assets/_Game/Model_Spine/Character/Divine Simian/";
var log = new System.Text.StringBuilder();

System.Func<string, string, bool> copy = (src, dst) =>
{
    if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(dst) != null) return false;
    if (!UnityEditor.AssetDatabase.CopyAsset(src, dst)) throw new System.Exception("copy fail " + src);
    log.Append("new " + System.IO.Path.GetFileName(dst) + "; ");
    return true;
};
System.Func<string, UnityEngine.Sprite> sprite = p =>
{
    var s = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(p);
    if (s == null) throw new System.Exception("sprite missing " + p);
    return s;
};

// copy prefab rồi đổi sprite của object tên `child`; scale = giữ bề rộng bằng sprite bậc 1 (mây bậc 2/3 vẽ to hơn)
System.Func<string, string, string, UnityEngine.Sprite, bool, UnityEngine.GameObject> spritePrefab = (src, dst, child, sp, keepWidth) =>
{
    // prefab đã có thì giữ nguyên (user có thể đã chỉnh tay)
    if (!copy(src, dst)) return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dst);
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(dst);
    try
    {
        UnityEngine.SpriteRenderer sr = null;
        foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == child) { sr = t.GetComponent<UnityEngine.SpriteRenderer>(); break; }
        if (sr == null) throw new System.Exception("no " + child + " SpriteRenderer in " + dst);
        var srcRoot = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(src);
        UnityEngine.SpriteRenderer srcSr = null;
        foreach (var t in srcRoot.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == child) { srcSr = t.GetComponent<UnityEngine.SpriteRenderer>(); break; }
        sr.sprite = sp;
        if (keepWidth)
            sr.transform.localScale = srcSr.transform.localScale * (srcSr.sprite.bounds.size.x / sp.bounds.size.x);
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, dst);
    }
    finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dst);
};

System.Action<string, string, int, UnityEngine.Sprite, UnityEngine.GameObject> setGear = (path, skin, tier, sp, item) =>
{
    var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(path));
    if (skin != null) so.FindProperty("skinName").stringValue = skin;
    var tierProp = so.FindProperty("tier");
    if (tierProp != null && tier > 0) tierProp.intValue = tier;
    so.FindProperty("mapSprite").objectReferenceValue = sp;
    so.FindProperty("mapItemPrefab").objectReferenceValue = item;
    so.ApplyModifiedPropertiesWithoutUndo();
    log.Append(System.IO.Path.GetFileName(path) + "=" + (skin ?? "-") + "; ");
};

// ---- Bước 0
{
    var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(D + "Skin_Armor_Simian.asset"));
    so.FindProperty("skinName").stringValue = "clothes/giap1";
    so.ApplyModifiedPropertiesWithoutUndo();
}

// ---- Gậy 2/3 (+ phân thân Boss cầm đúng gậy bậc đó)
foreach (var t in new[] { 2, 3 })
{
    var w = D + "Weapon_Staff_Simian_" + t + ".asset";
    copy(D + "Weapon_Staff_Simian.asset", w);
    var icon = sprite(SP + t + "hand_sword_1.png");
    setGear(w, "weapon/gay_nhu_y" + t, t, icon, spritePrefab(IP + "Sword1_DivineSimian.prefab", IP + "Sword" + t + "_DivineSimian.prefab", "Model", icon, false));

    var clone = D + "Simian_CloneAttack_" + t + ".asset";
    copy(D + "Simian_CloneAttack.asset", clone);
    var weaponAsset = UnityEditor.AssetDatabase.LoadMainAssetAtPath(w);
    var cso = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(clone));
    var clones = cso.FindProperty("clones");
    var staff1 = UnityEditor.AssetDatabase.LoadMainAssetAtPath(D + "Weapon_Staff_Simian.asset");
    for (int i = 0; i < clones.arraySize; i++)
    {
        var aw = clones.GetArrayElementAtIndex(i).FindPropertyRelative("attackWeapon");
        if (aw.objectReferenceValue == staff1 || aw.objectReferenceValue == weaponAsset) aw.objectReferenceValue = weaponAsset;
    }
    cso.ApplyModifiedPropertiesWithoutUndo();
    var wso = new UnityEditor.SerializedObject(weaponAsset);
    var it = wso.GetIterator(); int n = 0;
    var clone1 = UnityEditor.AssetDatabase.LoadMainAssetAtPath(D + "Simian_CloneAttack.asset");
    var cloneT = UnityEditor.AssetDatabase.LoadMainAssetAtPath(clone);
    while (it.Next(true))
        if (it.propertyType == UnityEditor.SerializedPropertyType.ObjectReference && it.name == "cloneAttack" && it.objectReferenceValue == clone1) { it.objectReferenceValue = cloneT; n++; }
    wso.ApplyModifiedPropertiesWithoutUndo();
    log.Append("clone" + t + " refs " + n + "; ");
}

// ---- Giáp 2/3
setGear(D + "Skin_Armor_Simian.asset", "clothes/giap1", 0, sprite(SP + "Divine_simian_khan.png"), UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(IP + "Armor1_DivineSimian.prefab"));
foreach (var t in new[] { 2, 3 })
{
    var a = D + "Skin_Armor_Simian_" + t + ".asset";
    copy(D + "Skin_Armor_Simian.asset", a);
    var icon = sprite(SP + "Divine_simian_khan" + t + ".png");
    setGear(a, "clothes/giap" + t, 0, icon, spritePrefab(IP + "Armor1_DivineSimian.prefab", IP + "Armor" + t + "_DivineSimian.prefab", "Model", icon, false));
}

// ---- Mây 2/3: prefab cưỡi + vật phẩm trên map đổi sprite, giữ bề rộng như mây bậc 1
foreach (var t in new[] { 2, 3 })
{
    var c = D + "Weapon_Cloud_Simian_" + t + ".asset";
    copy(D + "Weapon_Cloud_Simian.asset", c);
    var sp = sprite(SPINE + "Divine_simian_cloud" + t + ".png");
    var mount = spritePrefab(CP + "Simian_Cloud1.prefab", CP + "Simian_Cloud" + t + ".prefab", "Visual", sp, true);
    setGear(c, null, t, sp, spritePrefab(IP + "Bow1_DivineSimian.prefab", IP + "Bow" + t + "_DivineSimian.prefab", "Model", sp, true));
    var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(c));
    so.FindProperty("mountPrefab").objectReferenceValue = mount;
    so.ApplyModifiedPropertiesWithoutUndo();
    // sen: Khỉ đứng trong lòng sen → sen vẽ sau hero (chỉ đặt lần đầu, sau đó user tự chỉnh)
    if (t == 2)
    {
        var root = UnityEditor.PrefabUtility.LoadPrefabContents(CP + "Simian_Cloud2.prefab");
        try
        {
            var mso = new UnityEditor.SerializedObject(root.GetComponent<HeroTower.Hero.WeaponMountView>());
            if (mso.FindProperty("sortingOffset").intValue == 1) { mso.FindProperty("sortingOffset").intValue = -1; mso.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, CP + "Simian_Cloud2.prefab"); }
        }
        finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
    }
}

// ---- Hero: bảng ghép + mây di chuyển = idle
var map = new System.Collections.Generic.Dictionary<string, string>
{
    { DEF + "Weapon_Data/Weapon_Sword_2.asset", D + "Weapon_Staff_Simian_2.asset" },
    { DEF + "Weapon_Data/Weapon_Sword_3.asset", D + "Weapon_Staff_Simian_3.asset" },
    { DEF + "Weapon_Data/Weapon_Bow_2.asset", D + "Weapon_Cloud_Simian_2.asset" },
    { DEF + "Weapon_Data/Weapon_Bow_3.asset", D + "Weapon_Cloud_Simian_3.asset" },
    { DEF + "Skin/Skin_2.asset", D + "Skin_Armor_Simian_2.asset" },
    { DEF + "Skin/Skin_3.asset", D + "Skin_Armor_Simian_3.asset" },
};
var hero = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(D + "Hero_DivineSimian.asset"));
foreach (var listName in new[] { "weapons", "skins" })
{
    var list = hero.FindProperty(listName);
    for (int i = 0; i < list.arraySize; i++)
    {
        var e = list.GetArrayElementAtIndex(i);
        var src = UnityEditor.AssetDatabase.GetAssetPath(e.FindPropertyRelative("source").objectReferenceValue);
        if (!map.TryGetValue(src, out var dst)) continue;
        e.FindPropertyRelative("hero").objectReferenceValue = UnityEditor.AssetDatabase.LoadMainAssetAtPath(dst);
        log.Append(System.IO.Path.GetFileNameWithoutExtension(src) + "->" + System.IO.Path.GetFileNameWithoutExtension(dst) + "; ");
    }
}
var hit = hero.GetIterator(); int fixedMoves = 0;
while (hit.Next(true))
    if (hit.propertyType == UnityEditor.SerializedPropertyType.String && hit.stringValue == "anim_skin_new/cloud_ride") { hit.stringValue = "anim_skin_new/idle"; fixedMoves++; }
hero.ApplyModifiedPropertiesWithoutUndo();
log.Append("cloud_ride->idle " + fixedMoves + "; ");

UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\405071078441\scratchpad\simian_tiers_data.txt", log.ToString());
return log.ToString();
