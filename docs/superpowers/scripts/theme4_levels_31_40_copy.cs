// TEST Theme4 (Nấm + Map4) cho Level 31–40 (Normal) bằng BẢN COPY — không sửa config/graph/prefab gốc.
// Mỗi level (kể cả 3 phase của 35/40): copy config + graph + prefab (unpack hết tầng variant → prefab độc lập) vào thư mục Theme4Test,
// đổi quái → Nấm, sprite ThemePalette_1 → ThemePalette_4, enemyTheme=Nam, mapType=Map4.
// Chỉ sửa file cũ: LevelDatabase_Normal (slot 31–40 → bản copy), MapTypeVisualConfig (+Map4 = copy Map1), Addressables group Map_Theme4 (+prefab copy).
// Rollback: docs/superpowers/Theme4Test_31_40.md
var log = new System.Text.StringBuilder();
string step = "load";
try {
const string P = "Assets/_Game/Data/Configs/Create Map/";
const string DataDir = "Assets/_Game/Data/Theme4Test";
const string PrefabDir = "Assets/_Game/Prefabs/Maps/Theme4";
if (!UnityEditor.AssetDatabase.IsValidFolder(DataDir)) UnityEditor.AssetDatabase.CreateFolder("Assets/_Game/Data", "Theme4Test");
if (!UnityEditor.AssetDatabase.IsValidFolder(DataDir + "/Levels")) UnityEditor.AssetDatabase.CreateFolder(DataDir, "Levels");
if (!UnityEditor.AssetDatabase.IsValidFolder(DataDir + "/MapGraphs")) UnityEditor.AssetDatabase.CreateFolder(DataDir, "MapGraphs");
if (!UnityEditor.AssetDatabase.IsValidFolder(PrefabDir)) UnityEditor.AssetDatabase.CreateFolder("Assets/_Game/Prefabs/Maps", "Theme4");

var enemyMap = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyThemeConversionMapSO>(P + "ConverTheme/EnemyThemeConversionMap.asset");
var blockMap = UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeConversionMapSO>(P + "ConverTheme/ThemeConversionMapSO.asset");
var pal1 = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Map.ThemeBlockPaletteSO>(P + "Theme/ThemePalette_1.asset");
var pal4 = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Map.ThemeBlockPaletteSO>(P + "Theme/ThemePalette_4.asset");
var db = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Level.LevelDatabaseSO>("Assets/_Game/Data/Configs/LevelDatabase_Normal.asset");
var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
var group = settings.FindGroup("Map_Theme4");
var nam = HeroTower.Shared.EnemyTheme.Nam;

var enemyGroup = new System.Collections.Generic.Dictionary<HeroTower.Entities.EnemyDataSO, EnemyConversionGroup>();
foreach (var g in enemyMap.groups) foreach (var v in g.variants) if (v.data != null && !enemyGroup.ContainsKey(v.data)) enemyGroup[v.data] = g;
var blockGroup = new System.Collections.Generic.Dictionary<MapBlockDataSO, BlockConversionGroup>();
foreach (var g in blockMap.groups) foreach (var v in g.variants) if (v.block != null && !blockGroup.ContainsKey(v.block)) blockGroup[v.block] = g;
var spriteToBlock = new System.Collections.Generic.Dictionary<UnityEngine.Sprite, MapBlockDataSO>();
foreach (var b in pal1.GetAll()) if (b != null && b.sprite != null && !spriteToBlock.ContainsKey(b.sprite)) spriteToBlock[b.sprite] = b;

System.Func<MapBlockDataSO, MapBlockDataSO> toTheme4 = src =>
{
    if (src == null || src.isSharedAcrossThemes || !blockGroup.TryGetValue(src, out var g)) return null;
    foreach (var v in g.variants) if (v.theme == pal4 && v.block != null) return v.block;
    return null;
};

System.Func<HeroTower.Map.MapGraphSO, string, HeroTower.Map.MapGraphSO> copyGraphAndPrefab = (srcGraph, tag) =>
{
    var srcGraphPath = UnityEditor.AssetDatabase.GetAssetPath(srcGraph);
    var srcPrefabPath = UnityEditor.AssetDatabase.GUIDToAssetPath(srcGraph.MapPrefabReference.AssetGUID);
    var srcPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(srcPrefabPath);

    var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    var inst = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(srcPrefab, scene);
    int unpacked = 0;
    while (UnityEditor.PrefabUtility.IsOutermostPrefabInstanceRoot(inst) && unpacked < 10)
    {
        UnityEditor.PrefabUtility.UnpackPrefabInstance(inst, UnityEditor.PrefabUnpackMode.OutermostRoot, UnityEditor.InteractionMode.AutomatedAction);
        unpacked++;
    }
    int bConv = 0, bKeep = 0;
    foreach (var sr in inst.GetComponentsInChildren<UnityEngine.SpriteRenderer>(true))
    {
        var marker = sr.GetComponent<TerrainCellMarker>();
        var srcBlock = marker != null ? marker.blockData : null;
        if (srcBlock == null && sr.sprite != null) spriteToBlock.TryGetValue(sr.sprite, out srcBlock);
        if (srcBlock == null) continue;
        var dstBlock = toTheme4(srcBlock);
        if (dstBlock == null || dstBlock.sprite == null) { bKeep++; continue; }
        sr.sprite = dstBlock.sprite;
        if (marker != null) marker.blockData = dstBlock;
        bConv++;
    }
    var prefabName = System.IO.Path.GetFileNameWithoutExtension(srcPrefabPath).Replace(" Variant", "") + "_T4";
    var newPrefabPath = PrefabDir + "/" + prefabName + ".prefab";
    inst.name = prefabName;
    var newPrefab = UnityEditor.PrefabUtility.SaveAsPrefabAsset(inst, newPrefabPath);
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
    var prefabGuid = UnityEditor.AssetDatabase.AssetPathToGUID(newPrefabPath);
    var entry = settings.CreateOrMoveEntry(prefabGuid, group, false, false);
    entry.address = prefabName;

    var newGraphPath = DataDir + "/MapGraphs/" + System.IO.Path.GetFileNameWithoutExtension(srcGraphPath) + "_T4.asset";
    UnityEditor.AssetDatabase.CopyAsset(srcGraphPath, newGraphPath);
    var newGraph = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Map.MapGraphSO>(newGraphPath);
    var sg = new UnityEditor.SerializedObject(newGraph);
    sg.FindProperty("mapPrefabReference").FindPropertyRelative("m_AssetGUID").stringValue = prefabGuid;
    sg.FindProperty("mapPrefabEditor").objectReferenceValue = newPrefab.GetComponent<HeroTower.Map.MapController>();
    sg.ApplyModifiedPropertiesWithoutUndo();
    log.AppendLine("  " + tag + " prefab " + prefabName + " (from " + System.IO.Path.GetFileName(srcPrefabPath) + ", unpacked " + unpacked + ") blocks " + bConv + " kept " + bKeep + " | graph " + System.IO.Path.GetFileName(newGraphPath));
    return newGraph;
};

System.Func<HeroTower.Level.LevelConfigSO, HeroTower.Level.LevelConfigSO> copyConfig = src =>
{
    var srcPath = UnityEditor.AssetDatabase.GetAssetPath(src);
    var newPath = DataDir + "/Levels/" + System.IO.Path.GetFileNameWithoutExtension(srcPath) + "_T4.asset";
    UnityEditor.AssetDatabase.CopyAsset(srcPath, newPath);
    var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Level.LevelConfigSO>(newPath);
    cfg.mapGraphSO = copyGraphAndPrefab(src.mapGraphSO, cfg.name);
    int conv = 0;
    foreach (var sc in cfg.spawnConfigs)
    {
        if (sc?.entities == null) continue;
        foreach (var e in sc.entities)
        {
            if (!(e?.data is HeroTower.Entities.EnemyDataSO se)) continue;
            HeroTower.Entities.EnemyDataSO dst = null;
            if (enemyGroup.TryGetValue(se, out var g)) foreach (var v in g.variants) if (v.theme == nam && v.data != null) { dst = v.data; break; }
            if (dst == null) { log.AppendLine("  !! " + cfg.name + " node " + sc.nodeId + ": no Nam mapping for " + se.name); continue; }
            e.data = dst; conv++;
        }
    }
    cfg.enemyTheme = nam;
    cfg.mapType = HeroTower.Shared.MapType.Map4;
    log.AppendLine("  " + cfg.name + ": enemies " + conv);
    UnityEditor.EditorUtility.SetDirty(cfg);
    return cfg;
};

var sdb = new UnityEditor.SerializedObject(db);
var levels = sdb.FindProperty("levels");
for (int i = 31; i <= 40; i++)
{
    step = "level " + i;
    var root = db.GetConfig(i - 1);
    if (root.name.EndsWith("_T4")) { log.AppendLine("L" + i + " already T4, skip"); continue; }
    log.AppendLine("L" + i + " (" + root.name + ")");
    var newRoot = copyConfig(root);
    for (int k = 0; k < newRoot.nextPhases.Count; k++)
        newRoot.nextPhases[k] = copyConfig(newRoot.nextPhases[k]);
    UnityEditor.EditorUtility.SetDirty(newRoot);
    levels.GetArrayElementAtIndex(i - 1).objectReferenceValue = newRoot;
}
sdb.ApplyModifiedPropertiesWithoutUndo();
settings.SetDirty(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.ModificationEvent.EntryMoved, null, true);

step = "visual";
var vis = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Level.MapTypeVisualConfigSO>("Assets/_Game/Data/Configs/MapTypeVisualConfig.asset");
var svis = new UnityEditor.SerializedObject(vis);
var entries = svis.FindProperty("entries");
bool has4 = false; int idx1 = -1;
for (int k = 0; k < entries.arraySize; k++)
{
    var t = entries.GetArrayElementAtIndex(k).FindPropertyRelative("mapType").enumValueIndex;
    if (t == (int)HeroTower.Shared.MapType.Map4) has4 = true;
    if (t == (int)HeroTower.Shared.MapType.Map1) idx1 = k;
}
if (!has4 && idx1 >= 0)
{
    entries.GetArrayElementAtIndex(idx1).DuplicateCommand();
    entries.GetArrayElementAtIndex(idx1 + 1).FindPropertyRelative("mapType").enumValueIndex = (int)HeroTower.Shared.MapType.Map4;
    entries.MoveArrayElement(idx1 + 1, entries.arraySize - 1);
    svis.ApplyModifiedPropertiesWithoutUndo();
    log.AppendLine("VisualConfig: added Map4 = copy of Map1");
}
UnityEditor.AssetDatabase.SaveAssets();
} catch (System.Exception ex) { log.AppendLine("FAIL at " + step + ": " + ex); }
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/82dfe98d-d6c0-4e78-8518-bba2a9d45611/scratchpad/theme4_copy.log", log.ToString());
return log.ToString();
