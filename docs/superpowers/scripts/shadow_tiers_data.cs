// Shadow Prince bậc 2/3 (bước 1: data). Chạy lại được: asset/prefab đã có thì giữ nguyên, chỉ cập nhật field.
// User chốt 2026-12-11: lưỡi hái 2+3 = luoi_hai2, sách 2+3 = quả cầu (quacau, giữ đòn sách), giáp 2+3 = wing (đi bộ).
// Spine xuất lại 2026-12-10: atlas thành 2 trang (lưỡi hái nằm trang 2), idle_co_sach đổi tên idle_sach_qua_cau.
const string D = "Assets/_Game/Data/Configs/Hero/ShadowPrince/";
const string DEF = "Assets/_Game/Data/Configs/Hero/Hero_Default/";
const string IP = "Assets/_Game/Prefabs/Character/Heroes/ShadowPrince/Weapon/";
const string SP = "Assets/_Game/Sprites/Weapon/Shadow/";
const string SPINE = "Assets/_Game/Model_Spine/Character/Shadow Prince/";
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

// item trên map: copy prefab bậc 1, đổi sprite Model, giữ cạnh lớn nhất bằng sprite bậc 1 (icon mới khác cỡ, vd. cánh rộng gấp đôi áo choàng)
System.Func<string, string, UnityEngine.Sprite, UnityEngine.GameObject> itemPrefab = (src, dst, sp) =>
{
    if (!copy(src, dst)) return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dst);
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(dst);
    try
    {
        UnityEngine.SpriteRenderer sr = null;
        foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "Model") { sr = t.GetComponent<UnityEngine.SpriteRenderer>(); break; }
        if (sr == null) throw new System.Exception("no Model SpriteRenderer in " + dst);
        var old = sr.sprite.bounds.size;
        sr.sprite = sp;
        var now = sp.bounds.size;
        sr.transform.localScale *= UnityEngine.Mathf.Max(old.x, old.y) / UnityEngine.Mathf.Max(now.x, now.y);
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, dst);
    }
    finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dst);
};

System.Action<string, string, int, UnityEngine.Sprite, UnityEngine.GameObject> setGear = (path, skin, tier, sp, item) =>
{
    var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(path));
    so.FindProperty("skinName").stringValue = skin;
    var tierProp = so.FindProperty("tier");
    if (tierProp != null && tier > 0) tierProp.intValue = tier;
    so.FindProperty("mapSprite").objectReferenceValue = sp;
    so.FindProperty("mapItemPrefab").objectReferenceValue = item;
    so.ApplyModifiedPropertiesWithoutUndo();
    log.Append(System.IO.Path.GetFileName(path) + "=" + skin + "; ");
};

// ---- Atlas 2 trang: thêm material trang 2 (URP như trang 1); Spine ghép material theo tên texture của trang
{
    var atlas = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SpineAtlasAsset>(SPINE + "hero_Shadow_prince_Atlas.asset");
    var page1 = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(SPINE + "hero_Shadow_prince_Material.mat");
    var page2 = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(SPINE + "hero_Shadow_prince_hero_Shadow_prince_2.mat");
    var tex2 = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(SPINE + "hero_Shadow_prince_2.png");
    if (atlas == null || page1 == null || page2 == null || tex2 == null) throw new System.Exception("atlas/material/texture missing");
    if (page2.shader != page1.shader)
    {
        page2.shader = page1.shader;
        page2.CopyPropertiesFromMaterial(page1);
        page2.mainTexture = tex2;
        UnityEditor.EditorUtility.SetDirty(page2);
        log.Append("page2 mat -> " + page1.shader.name + "; ");
    }
    if (System.Array.IndexOf(atlas.materials, page2) < 0)
    {
        atlas.materials = new[] { page1, page2 };
        UnityEditor.EditorUtility.SetDirty(atlas);
        log.Append("atlas materials = 2; ");
    }
    atlas.Clear();
    var skel = UnityEditor.AssetDatabase.LoadAssetAtPath<Spine.Unity.SkeletonDataAsset>(SPINE + "hero_Shadow_prince_SkeletonData.asset");
    skel.Clear();
    var data = skel.GetSkeletonData(false);
    foreach (var s in new[] { "weapon/luoi_hai", "weapon/luoi_hai2", "weapon/quacau", "clothes/wing" })
        if (data.FindSkin(s) == null) throw new System.Exception("Spine skin missing " + s);
    if (data.FindAnimation("anim_tam_xa/idle_sach_qua_cau") == null) throw new System.Exception("idle_sach_qua_cau missing");
}

// ---- Lưỡi hái 2/3
var scythe2Icon = sprite(SP + "Shadow_vk2.png");
var scythe2Item = itemPrefab(IP + "Scythe_ShadowPrince.prefab", IP + "Scythe2_ShadowPrince.prefab", scythe2Icon);
foreach (var t in new[] { 2, 3 })
{
    var w = D + "Weapon_Scythe_Shadow_" + t + ".asset";
    copy(D + "Weapon_Scythe_Shadow_1.asset", w);
    setGear(w, "weapon/luoi_hai2", t, scythe2Icon, scythe2Item);
}

// ---- Quả cầu 2/3 = đòn sách
var orbIcon = sprite(SP + "Shadow_quacau.png");
var orbItem = itemPrefab(IP + "Book_ShadowPrince.prefab", IP + "Orb_ShadowPrince.prefab", orbIcon);
foreach (var t in new[] { 2, 3 })
{
    var w = D + "Weapon_Orb_Shadow_" + t + ".asset";
    copy(D + "Weapon_Book_Shadow_1.asset", w);
    setGear(w, "weapon/quacau", t, orbIcon, orbItem);
}

// ---- Giáp 2/3 = cánh
var wingIcon = sprite(SP + "Shadow_canh.png");
var wingItem = itemPrefab(IP + "Armor_ShadowPrince.prefab", IP + "Armor2_ShadowPrince.prefab", wingIcon);
foreach (var t in new[] { 2, 3 })
{
    var a = D + "Skin_Armor_Shadow_" + t + ".asset";
    copy(D + "Skin_Armor_Shadow_1.asset", a);
    setGear(a, "clothes/wing", 0, wingIcon, wingItem);
}

// ---- Hero: bảng ghép source → hero + idle cầm sách đổi tên
var map = new System.Collections.Generic.Dictionary<string, string>
{
    { DEF + "Weapon_Data/Weapon_Sword_2.asset", D + "Weapon_Scythe_Shadow_2.asset" },
    { DEF + "Weapon_Data/Weapon_Sword_3.asset", D + "Weapon_Scythe_Shadow_3.asset" },
    { DEF + "Weapon_Data/Weapon_Bow_2.asset", D + "Weapon_Orb_Shadow_2.asset" },
    { DEF + "Weapon_Data/Weapon_Bow_3.asset", D + "Weapon_Orb_Shadow_3.asset" },
    { DEF + "Skin/Skin_2.asset", D + "Skin_Armor_Shadow_2.asset" },
    { DEF + "Skin/Skin_3.asset", D + "Skin_Armor_Shadow_3.asset" },
};
var hero = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(D + "Hero_ShadowPrince.asset"));
int mapped = 0;
foreach (var listName in new[] { "weapons", "skins" })
{
    var list = hero.FindProperty(listName);
    for (int i = 0; i < list.arraySize; i++)
    {
        var e = list.GetArrayElementAtIndex(i);
        var src = UnityEditor.AssetDatabase.GetAssetPath(e.FindPropertyRelative("source").objectReferenceValue);
        if (!map.TryGetValue(src, out var dst)) continue;
        e.FindPropertyRelative("hero").objectReferenceValue = UnityEditor.AssetDatabase.LoadMainAssetAtPath(dst);
        mapped++;
        log.Append(System.IO.Path.GetFileNameWithoutExtension(src) + "->" + System.IO.Path.GetFileNameWithoutExtension(dst) + "; ");
    }
}
if (mapped != 6) throw new System.Exception("mapped " + mapped + " of 6 (source asset paths changed?)");
var hit = hero.GetIterator(); int renamed = 0;
while (hit.Next(true))
    if (hit.propertyType == UnityEditor.SerializedPropertyType.String && hit.stringValue == "anim_tam_xa/idle_co_sach") { hit.stringValue = "anim_tam_xa/idle_sach_qua_cau"; renamed++; }
hero.ApplyModifiedPropertiesWithoutUndo();
log.Append("idle_co_sach->idle_sach_qua_cau " + renamed + "; ");

UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
