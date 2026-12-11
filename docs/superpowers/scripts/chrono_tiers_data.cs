// Chrono bậc 2/3 (spec 2026-12-11-chrono-knight-tiers.md, bước 1). Chạy lại được: asset đã có thì chỉ cập nhật field.
const string D = "Assets/_Game/Data/Configs/Hero/ChronoKnight/";
const string DEF = "Assets/_Game/Data/Configs/Hero/Hero_Default/";
const string IP = "Assets/_Game/Prefabs/Character/Heroes/ChronoKnight/Weapon/";
const string SP = "Assets/_Game/Sprites/Weapon/ChronoKnight/";
const string HeroPrefab = "Assets/_Game/Prefabs/Character/Heroes/ChronoKnight/Hero_ChronoKnight.prefab";
var log = new System.Text.StringBuilder();

System.Func<string, string, bool> copy = (src, dst) =>
{
    if (System.IO.File.Exists(dst)) return false;
    if (!UnityEditor.AssetDatabase.CopyAsset(src, dst)) throw new System.Exception("copy fail " + src);
    log.Append("new " + System.IO.Path.GetFileName(dst) + "; ");
    return true;
};

System.Func<string, string, UnityEngine.GameObject> itemPrefab = (src, sprite) =>
{
    var dst = IP + System.IO.Path.GetFileNameWithoutExtension(src) + "_" + System.IO.Path.GetFileNameWithoutExtension(sprite) + ".prefab";
    copy(IP + src, dst);
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(dst);
    try
    {
        UnityEngine.SpriteRenderer sr = null;
        foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "Model") { sr = t.GetComponent<UnityEngine.SpriteRenderer>(); break; }
        if (sr == null) throw new System.Exception("no Model SpriteRenderer in " + dst);
        sr.sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(SP + sprite);
        if (sr.sprite == null) throw new System.Exception("sprite missing " + sprite);
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, dst);
    }
    finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(dst);
};

System.Action<string, string, int, string, UnityEngine.GameObject> setGear = (path, skin, tier, sprite, item) =>
{
    var so = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(path));
    so.FindProperty("skinName").stringValue = skin;
    var tierProp = so.FindProperty("tier");
    if (tierProp != null && tier > 0) tierProp.intValue = tier;
    so.FindProperty("mapSprite").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(SP + sprite);
    so.FindProperty("mapItemPrefab").objectReferenceValue = item;
    so.ApplyModifiedPropertiesWithoutUndo();
    log.Append(System.IO.Path.GetFileName(path) + "=" + skin + "; ");
};

// Kiếm
copy(D + "Weapon_Sword_Chrono.asset", D + "Weapon_Sword_Chrono_2.asset");
copy(D + "Weapon_Sword_Chrono.asset", D + "Weapon_Sword_Chrono_3.asset");
setGear(D + "Weapon_Sword_Chrono_2.asset", "weapon/sword_kiem1", 2, "Chrono_knight_vk2.png", itemPrefab("Sword_ChronoKnight.prefab", "Chrono_knight_vk2.png"));
setGear(D + "Weapon_Sword_Chrono_3.asset", "weapon/sword_axe", 3, "Chrono_knight_vk3.png", itemPrefab("Sword_ChronoKnight.prefab", "Chrono_knight_vk3.png"));

// Nỏ = đòn cung Ice của hero mặc định
copy(DEF + "Weapon_Data/Weapon_Bow_1.asset", D + "Weapon_Crossbow_Chrono.asset");
setGear(D + "Weapon_Crossbow_Chrono.asset", "weapon/cung_no", 2, "ic_bow.png", itemPrefab("Bow_ChronoKnight.prefab", "ic_bow.png"));

// Cánh
var armor1Item = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(IP + "Armor_ChronoKnight.prefab");
setGear(D + "Skin_Armor_Chrono.asset", "clothes/skin_1_swing", 0, "Chrono_knight_wing.png", armor1Item);
copy(D + "Skin_Armor_Chrono.asset", D + "Skin_Armor_Chrono_2.asset");
copy(D + "Skin_Armor_Chrono.asset", D + "Skin_Armor_Chrono_3.asset");
setGear(D + "Skin_Armor_Chrono_2.asset", "clothes/skin_2_swing", 0, "Chrono_knight_wing2.png", itemPrefab("Armor_ChronoKnight.prefab", "Chrono_knight_wing2.png"));
setGear(D + "Skin_Armor_Chrono_3.asset", "clothes/skin_3_swing", 0, "Chrono_knight_wing3.png", itemPrefab("Armor_ChronoKnight.prefab", "Chrono_knight_wing3.png"));

// Bảng ghép source → hero
var map = new System.Collections.Generic.Dictionary<string, string>
{
    { DEF + "Weapon_Data/Weapon_Sword_2.asset", D + "Weapon_Sword_Chrono_2.asset" },
    { DEF + "Weapon_Data/Weapon_Sword_3.asset", D + "Weapon_Sword_Chrono_3.asset" },
    { DEF + "Weapon_Data/Weapon_Bow_2.asset", D + "Weapon_Crossbow_Chrono.asset" },
    { DEF + "Weapon_Data/Weapon_Bow_3.asset", D + "Weapon_Crossbow_Chrono.asset" },
    { DEF + "Skin/Skin_2.asset", D + "Skin_Armor_Chrono_2.asset" },
    { DEF + "Skin/Skin_3.asset", D + "Skin_Armor_Chrono_3.asset" },
};
var hero = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadMainAssetAtPath(D + "Hero_ChronoKnight.asset"));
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
hero.ApplyModifiedPropertiesWithoutUndo();

// initialSkinName bị Unity xoá trống sau khi Spine đổi tên skin_swing
var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
if (stage != null && stage.assetPath == HeroPrefab && stage.scene.isDirty) log.Append("SKIP hero prefab (đang mở, chưa lưu); ");
else
{
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(HeroPrefab);
    try
    {
        var sa = root.GetComponentInChildren<Spine.Unity.SkeletonAnimation>(true);
        if (string.IsNullOrEmpty(sa.initialSkinName)) { sa.initialSkinName = "clothes/skin_giap"; UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, HeroPrefab); log.Append("initialSkinName=skin_giap; "); }
    }
    finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
}

UnityEditor.AssetDatabase.SaveAssets();
System.IO.File.WriteAllText(@"C:\Users\VoTuan\AppData\Local\Temp\claude\s\405071078441\scratchpad\chrono_tiers_data.txt", log.ToString());
return log.ToString();
