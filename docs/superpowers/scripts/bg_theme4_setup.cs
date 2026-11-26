// Background Theme4: import Bg_Theme4.png như Bg_Theme1, tạo BackgroundTheme4.prefab (copy BackgroundTheme1, đổi sprite),
// Addressable group Map_Theme4 (address BackgroundTheme4), MapTypeVisualConfig Map4 → prefab mới + màu đáy #9DB27A. Chạy lại được.
var log = new System.Text.StringBuilder();
string step = "import";
try {
const string Bg = "Assets/_Game/Sprites/Map/Bg/";
const string Pf = "Assets/_Game/Prefabs/Maps/MapBlocks/";
var src = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(Bg + "Bg_Theme1.png");
var dst = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(Bg + "Bg_Theme4.png");
var s = new UnityEditor.TextureImporterSettings();
src.ReadTextureSettings(s);
dst.SetTextureSettings(s);
dst.SetPlatformTextureSettings(src.GetDefaultPlatformTextureSettings());
foreach (var p in new[] { "Android", "iPhone", "Standalone" })
{
    var ps = src.GetPlatformTextureSettings(p);
    ps.name = p;
    dst.SetPlatformTextureSettings(ps);
}
dst.SaveAndReimport();
var sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(Bg + "Bg_Theme4.png");

step = "prefab";
var prefabPath = Pf + "BackgroundTheme4.prefab";
if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(prefabPath) == null)
    UnityEditor.AssetDatabase.CopyAsset(Pf + "BackgroundTheme1.prefab", prefabPath);
var root = UnityEditor.PrefabUtility.LoadPrefabContents(prefabPath);
root.name = "BackgroundTheme4";
root.GetComponent<UnityEngine.SpriteRenderer>().sprite = sprite;
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
var prefabGuid = UnityEditor.AssetDatabase.AssetPathToGUID(prefabPath);

step = "addressable";
var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
var entry = settings.CreateOrMoveEntry(prefabGuid, settings.FindGroup("Map_Theme4"), false, false);
entry.address = "BackgroundTheme4";
settings.SetDirty(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.ModificationEvent.EntryMoved, entry, true);

step = "visual";
var vis = UnityEditor.AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Data/Configs/MapTypeVisualConfig.asset");
var so = new UnityEditor.SerializedObject(vis);
var entries = so.FindProperty("entries");
bool found = false;
for (int i = 0; i < entries.arraySize; i++)
{
    var e = entries.GetArrayElementAtIndex(i);
    if (e.FindPropertyRelative("mapType").enumValueIndex != (int)HeroTower.Shared.MapType.Map4) continue;
    e.FindPropertyRelative("backgroundColor").colorValue = new UnityEngine.Color32(0x9D, 0xB2, 0x7A, 0xFF);
    e.FindPropertyRelative("addressablePrefab").FindPropertyRelative("m_AssetGUID").stringValue = prefabGuid;
    found = true;
}
if (!found) throw new System.Exception("no Map4 entry in MapTypeVisualConfig");
so.ApplyModifiedPropertiesWithoutUndo();
UnityEditor.AssetDatabase.SaveAssets();
log.AppendLine("BackgroundTheme4 " + prefabGuid + " sprite " + (sprite ? sprite.rect.ToString() : "null") + " → Map4 (color #9DB27A)");
} catch (System.Exception ex) { log.AppendLine("FAIL at " + step + ": " + ex); }
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/82dfe98d-d6c0-4e78-8518-bba2a9d45611/scratchpad/bg4.log", log.ToString());
return log.ToString();
