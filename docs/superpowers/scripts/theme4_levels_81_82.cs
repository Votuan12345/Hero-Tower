// Level 81/82 (TJ naming, dùng chung Normal+TJ) → Theme4 (Nấm + Map4), sửa trực tiếp (mỗi config/graph/prefab chỉ 1 ref).
// - Quái → Nấm (EnemyThemeConversionMap), rương phục kích → rewardRoomGroups, rewardRoomAmbushEnemyDataOverride → Nấm.
// - enemyTheme=Nam, mapType=Map4.
// - Prefab: block theme 1–3 → ThemePalette_4 (ThemeConversionMapSO), chuyển sang Prefabs/Maps/Theme4 + group Map_Theme4 (giữ GUID, address).
// DRY = true chỉ ghi log. Chạy lại được (đã là Nấm/Theme4 thì không đổi gì).
const bool DRY = false;
var log = new System.Text.StringBuilder();
string step = "load";
try {
const string P = "Assets/_Game/Data/Configs/Create Map/";
const string PrefabDir = "Assets/_Game/Prefabs/Maps/Theme4";
var configPaths = new[] { "Assets/_Game/Data/Configs/TapJoy/Levels/Level_81_TJ.asset", "Assets/_Game/Data/Configs/TapJoy/Levels/Level_82_TJ.asset" };

var enemyMap = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyThemeConversionMapSO>(P + "ConverTheme/EnemyThemeConversionMap.asset");
var blockMap = UnityEditor.AssetDatabase.LoadAssetAtPath<ThemeConversionMapSO>(P + "ConverTheme/ThemeConversionMapSO.asset");
System.Func<int, HeroTower.Map.ThemeBlockPaletteSO> pal = i => UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Map.ThemeBlockPaletteSO>(P + "Theme/ThemePalette_" + i + ".asset");
var pal4 = pal(4);
var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
var group4 = settings.FindGroup("Map_Theme4");
var nam = HeroTower.Shared.EnemyTheme.Nam;

var enemyGroup = new System.Collections.Generic.Dictionary<HeroTower.Entities.EnemyDataSO, EnemyConversionGroup>();
foreach (var g in enemyMap.groups) foreach (var v in g.variants) if (v.data != null && !enemyGroup.ContainsKey(v.data)) enemyGroup[v.data] = g;
var roomGroup = new System.Collections.Generic.Dictionary<HeroTower.Entities.RewardRoomDataSO, RewardRoomConversionGroup>();
foreach (var g in enemyMap.rewardRoomGroups) foreach (var v in g.variants) if (v.data != null && !roomGroup.ContainsKey(v.data)) roomGroup[v.data] = g;
var blockGroup = new System.Collections.Generic.Dictionary<MapBlockDataSO, BlockConversionGroup>();
foreach (var g in blockMap.groups) foreach (var v in g.variants) if (v.block != null && !blockGroup.ContainsKey(v.block)) blockGroup[v.block] = g;
var spriteToBlock = new System.Collections.Generic.Dictionary<UnityEngine.Sprite, MapBlockDataSO>();
var spriteTheme = new System.Collections.Generic.Dictionary<UnityEngine.Sprite, int>();
for (int t = 4; t >= 1; t--)
    foreach (var b in pal(t).GetAll())
        if (b != null && b.sprite != null) { spriteToBlock[b.sprite] = b; spriteTheme[b.sprite] = t; }
foreach (var b in blockGroup.Keys) if (b.sprite != null && !spriteToBlock.ContainsKey(b.sprite)) spriteToBlock[b.sprite] = b;

System.Func<HeroTower.Entities.EnemyDataSO, HeroTower.Entities.EnemyDataSO> toNamEnemy = src =>
{
    if (src == null || !enemyGroup.TryGetValue(src, out var g)) return null;
    foreach (var v in g.variants) if (v.theme == nam && v.data != null) return v.data;
    return null;
};
System.Func<HeroTower.Entities.RewardRoomDataSO, HeroTower.Entities.RewardRoomDataSO> toNamRoom = src =>
{
    if (src == null || !roomGroup.TryGetValue(src, out var g)) return null;
    foreach (var v in g.variants) if (v.theme == nam && v.data != null) return v.data;
    return null;
};
System.Func<MapBlockDataSO, MapBlockDataSO> toTheme4 = src =>
{
    if (src == null || src.isSharedAcrossThemes || !blockGroup.TryGetValue(src, out var g)) return null;
    foreach (var v in g.variants) if (v.theme == pal4 && v.block != null) return v.block;
    return null;
};

foreach (var cfgPath in configPaths)
{
    step = cfgPath;
    var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<HeroTower.Level.LevelConfigSO>(cfgPath);
    log.AppendLine("== " + cfg.name + " (type " + cfg.levelType + ", theme " + cfg.enemyTheme + ", map " + cfg.mapType + ")");
    int enemies = 0, rooms = 0, overrides = 0;
    foreach (var sc in cfg.spawnConfigs)
    {
        if (sc?.entities == null) continue;
        foreach (var e in sc.entities)
        {
            if (e == null) continue;
            if (e.data is HeroTower.Entities.EnemyDataSO se)
            {
                var dst = toNamEnemy(se);
                if (dst == null) log.AppendLine("  !! " + sc.nodeId + ": no Nam mapping for " + se.name);
                else if (dst != se) { log.AppendLine("  " + sc.nodeId + ": " + se.name + " -> " + dst.name); if (!DRY) e.data = dst; enemies++; }
            }
            else if (e.data is HeroTower.Entities.RewardRoomDataSO room && room.HasAmbushEnemy)
            {
                var dst = toNamRoom(room);
                if (dst == null) log.AppendLine("  !! " + sc.nodeId + ": no Nam mapping for room " + room.name);
                else if (dst != room) { log.AppendLine("  " + sc.nodeId + ": room " + room.name + " -> " + dst.name); if (!DRY) e.data = dst; rooms++; }
            }
            var ov = e.rewardRoomAmbushEnemyDataOverride;
            if (ov != null)
            {
                var dst = toNamEnemy(ov);
                if (dst == null) log.AppendLine("  !! " + sc.nodeId + ": no Nam mapping for ambush override " + ov.name);
                else if (dst != ov) { log.AppendLine("  " + sc.nodeId + ": ambush override " + ov.name + " -> " + dst.name); if (!DRY) e.rewardRoomAmbushEnemyDataOverride = dst; overrides++; }
            }
        }
    }
    if (!DRY) { cfg.enemyTheme = nam; cfg.mapType = HeroTower.Shared.MapType.Map4; UnityEditor.EditorUtility.SetDirty(cfg); }
    log.AppendLine("  enemies " + enemies + ", rooms " + rooms + ", overrides " + overrides);

    step = cfg.name + " prefab";
    var graph = cfg.mapGraphSO;
    var prefabGuid = graph.MapPrefabReference.AssetGUID;
    var prefabPath = UnityEditor.AssetDatabase.GUIDToAssetPath(prefabGuid);
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(prefabPath);
    int conv = 0, keep4 = 0, shared = 0, unmapped = 0, noBlock = 0;
    var unmappedNames = new System.Collections.Generic.SortedDictionary<string, int>();
    var byTheme = new int[5];
    foreach (var sr in root.GetComponentsInChildren<UnityEngine.SpriteRenderer>(true))
    {
        var marker = sr.GetComponent<TerrainCellMarker>();
        var srcBlock = marker != null ? marker.blockData : null;
        if (srcBlock == null && sr.sprite != null) spriteToBlock.TryGetValue(sr.sprite, out srcBlock);
        if (srcBlock == null) { noBlock++; continue; }
        if (srcBlock.sprite != null && spriteTheme.TryGetValue(srcBlock.sprite, out var th)) byTheme[th]++;
        if (srcBlock.isSharedAcrossThemes) { shared++; continue; }
        var dst = toTheme4(srcBlock);
        if (dst == null || dst.sprite == null)
        {
            unmapped++;
            unmappedNames.TryGetValue(srcBlock.name, out var c); unmappedNames[srcBlock.name] = c + 1;
            continue;
        }
        if (dst == srcBlock && sr.sprite == dst.sprite) { keep4++; continue; }
        if (!DRY) { sr.sprite = dst.sprite; if (marker != null) marker.blockData = dst; }
        conv++;
    }
    if (!DRY && conv > 0) UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
    log.AppendLine("  prefab " + prefabPath + ": T1/T2/T3/T4 blocks " + byTheme[1] + "/" + byTheme[2] + "/" + byTheme[3] + "/" + byTheme[4]
        + " | convert " + conv + ", already T4 " + keep4 + ", shared " + shared + ", unmapped " + unmapped + ", no block " + noBlock);
    foreach (var kv in unmappedNames) log.AppendLine("    unmapped " + kv.Key + " x" + kv.Value);

    step = cfg.name + " move";
    var fileName = System.IO.Path.GetFileName(prefabPath);
    var newPath = PrefabDir + "/" + fileName;
    var entry = settings.FindAssetEntry(prefabGuid);
    log.AppendLine("  move " + prefabPath + " -> " + newPath + " | addressable " + (entry != null ? entry.parentGroup.Name + "/" + entry.address : "NONE") + " -> Map_Theme4");
    if (!DRY)
    {
        if (prefabPath != newPath)
        {
            var err = UnityEditor.AssetDatabase.MoveAsset(prefabPath, newPath);
            if (!string.IsNullOrEmpty(err)) log.AppendLine("  !! move failed: " + err);
        }
        var address = entry != null ? entry.address : System.IO.Path.GetFileNameWithoutExtension(fileName);
        var ne = settings.CreateOrMoveEntry(prefabGuid, group4, false, false);
        ne.address = address;
    }
}
if (!DRY)
{
    settings.SetDirty(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.ModificationEvent.EntryMoved, null, true);
    UnityEditor.AssetDatabase.SaveAssets();
}
log.AppendLine(DRY ? "DRY RUN — nothing saved" : "DONE");
} catch (System.Exception ex) { log.AppendLine("FAIL at " + step + ": " + ex); }
System.IO.File.WriteAllText("C:/Users/VoTuan/AppData/Local/Temp/claude/8678e78dc92d87aa/3a7a1adc-2e1b-4be5-89c1-0697e2e65220/scratchpad/theme4_81_82.log", log.ToString());
return log.ToString();
