// Trụ đá trơn 84x200 (cong1.1 / cong2.1 / cong3.1 / cong4.3) = 1 loại, mỗi theme 1 màu → không còn shared.
// 1) Bỏ isSharedAcrossThemes trên 5 block trụ, thêm nhóm "Pillar" vào ThemeConversionMapSO.
// 2) Addressable: cong2.1 → Sprite_Theme2, cong4.3 → Sprite_Theme4 (giữ address).
// 3) Sửa map dùng trụ sai theme: Map_Level4 → Theme1; các map Theme4 (_T4) → Theme4.
// Chạy lại được.
var log = new System.Text.StringBuilder();
string step = "load";
try {
const string B = "Assets/_Game/Data/Configs/Create Map/Block/";
const string T = "Assets/_Game/Data/Configs/Create Map/Theme/";
System.Func<string, MapBlockDataSO> blk = p => UnityEditor.AssetDatabase.LoadAssetAtPath<MapBlockDataSO>(B + p + ".asset");
var b1 = blk("Theme1/MapBlock_cong1.1");
var b2 = blk("Theme2/MapBlock_cong2.1");
var b2g = blk("Gate/MapBlock_cong2.1");
var b3 = blk("Theme3/MapBlock_cong3.1");
var b4 = blk("Gate/MapBlock_cong4.3");
var byTheme = new[] { null, b1, b2, b3, b4 };
foreach (var b in new[] { b1, b2, b2g, b3, b4 })
{
    if (b == null) throw new System.Exception("missing pillar block");
    b.isSharedAcrossThemes = false;
    UnityEditor.EditorUtility.SetDirty(b);
}

step = "group";
var conv = UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeConversionMapSO>("Assets/_Game/Data/Configs/Create Map/ConverTheme/ThemeConversionMapSO.asset");
System.Func<int, HeroTower.Map.ThemeBlockPaletteSO> pal = i => UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Map.ThemeBlockPaletteSO>(T + "ThemePalette_" + i + ".asset");
conv.groups.RemoveAll(g => g.label == "Pillar");
var grp = new BlockConversionGroup { label = "Pillar" };
grp.variants.Add(new ThemeBlockVariant { theme = pal(1), block = b1 });
grp.variants.Add(new ThemeBlockVariant { theme = pal(2), block = b2 });
grp.variants.Add(new ThemeBlockVariant { theme = pal(2), block = b2g });
grp.variants.Add(new ThemeBlockVariant { theme = pal(3), block = b3 });
grp.variants.Add(new ThemeBlockVariant { theme = pal(4), block = b4 });
foreach (var g in conv.groups)
    foreach (var v in g.variants)
        if (System.Array.IndexOf(new[] { b1, b2, b2g, b3, b4 }, v.block) >= 0) log.AppendLine("WARN pillar block also in group " + g.label);
conv.groups.Add(grp);
UnityEditor.EditorUtility.SetDirty(conv);
log.AppendLine("Pillar group added, shared flag cleared on 5 blocks");

step = "addressables";
var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
foreach (var (sp, grpName) in new[] { (b2.sprite, "Sprite_Theme2"), (b4.sprite, "Sprite_Theme4") })
{
    var guid = UnityEditor.AssetDatabase.AssetPathToGUID(UnityEditor.AssetDatabase.GetAssetPath(sp));
    var old = settings.FindAssetEntry(guid);
    var address = old != null ? old.address : sp.name;
    var from = old != null ? old.parentGroup.Name : "-";
    var e = settings.CreateOrMoveEntry(guid, settings.FindGroup(grpName), false, false);
    e.address = address;
    log.AppendLine(sp.name + ": " + from + " → " + grpName + " (address " + address + ")");
}
settings.SetDirty(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.ModificationEvent.EntryMoved, null, true);

step = "maps";
var pillarSprites = new System.Collections.Generic.Dictionary<UnityEngine.Sprite, int> { { b1.sprite, 1 }, { b2.sprite, 2 }, { b3.sprite, 3 }, { b4.sprite, 4 } };
var maps = new (string, int)[] {
    ("MapNormal/Map_Level4", 1),
    ("Theme4/Map_Level33_T4", 4), ("Theme4/Map_Level36_T4", 4), ("Theme4/Map_Level38_T4", 4), ("Theme4/Map_Level39_T4", 4),
    ("Theme4/Map_Level_40_P1_T4", 4), ("Theme4/Map_Level_40_P3_T4", 4) };
foreach (var (name, theme) in maps)
{
    step = name;
    var path = "Assets/_Game/Prefabs/Maps/" + name + ".prefab";
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    int n = 0;
    foreach (var sr in root.GetComponentsInChildren<UnityEngine.SpriteRenderer>(true))
    {
        if (sr.sprite == null || !pillarSprites.TryGetValue(sr.sprite, out var t) || t == theme) continue;
        sr.sprite = byTheme[theme].sprite;
        var marker = sr.GetComponent<TerrainCellMarker>();
        if (marker != null) marker.blockData = byTheme[theme];
        n++;
    }
    if (n > 0) UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine(name + ": " + n + " pillars → theme " + theme);
}
UnityEditor.AssetDatabase.SaveAssets();
} catch (System.Exception ex) { log.AppendLine("FAIL at " + step + ": " + ex); }
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/82dfe98d-d6c0-4e78-8518-bba2a9d45611/scratchpad/pillar.log", log.ToString());
return log.ToString();
