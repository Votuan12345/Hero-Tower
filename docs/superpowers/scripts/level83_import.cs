// Level 83 (lấy từ origin/SonGD): append vào 2 LevelDatabase, set mapPrefabReference, thêm Map_Level83_TJ vào group Map_Theme3. Idempotent.
UnityEditor.AssetDatabase.Refresh();
var log = new System.Text.StringBuilder();
const string levelPath = "Assets/_Game/Data/Configs/TapJoy/Levels/Level_83_TJ.asset";
const string graphPath = "Assets/_Game/Data/Configs/TapJoy/MapGraphs/MapGraph_Layout_83_TJ.asset";
const string prefabPath = "Assets/_Game/Prefabs/Maps/MapTapJoy/Map_Level83_TJ.prefab";

var level = UnityEditor.AssetDatabase.LoadMainAssetAtPath(levelPath);
var graph = UnityEditor.AssetDatabase.LoadMainAssetAtPath(graphPath);
var prefabGuid = UnityEditor.AssetDatabase.AssetPathToGUID(prefabPath);
if (level == null || graph == null || string.IsNullOrEmpty(prefabGuid)) return "missing asset";

foreach (var dbName in new[] { "LevelDatabase_Normal", "LevelDatabase_TapJoy" })
{
    var db = UnityEditor.AssetDatabase.LoadMainAssetAtPath("Assets/_Game/Data/Configs/" + dbName + ".asset");
    var so = new UnityEditor.SerializedObject(db);
    var list = so.FindProperty("levels");
    bool has = false;
    for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == level) has = true;
    if (has) { log.Append(dbName + " already; "); continue; }
    list.arraySize++;
    list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = level;
    so.ApplyModifiedPropertiesWithoutUndo();
    log.Append(dbName + " -> " + list.arraySize + "; ");
}

var gso = new UnityEditor.SerializedObject(graph);
var refGuid = gso.FindProperty("mapPrefabReference.m_AssetGUID");
if (refGuid.stringValue != prefabGuid)
{
    refGuid.stringValue = prefabGuid;
    gso.ApplyModifiedPropertiesWithoutUndo();
    log.Append("graph ref set; ");
}

var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
var group = settings.FindGroup("Map_Theme3");
if (group == null) return log + "no Map_Theme3 group";
var existing = settings.FindAssetEntry(prefabGuid);
if (existing == null || existing.parentGroup != group)
{
    var entry = settings.CreateOrMoveEntry(prefabGuid, group, false, false);
    entry.address = "Map_Level83_TJ";
    settings.SetDirty(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.ModificationEvent.EntryMoved, null, true, true);
    log.Append("addressable added; ");
}
UnityEditor.AssetDatabase.SaveAssets();
return log.ToString();
