#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEditor;
using UnityEngine;

public class ThemeSpriteUsageAuditWindow : EditorWindow
{
    [Serializable]
    private class MapTypePaletteBinding
    {
        public MapType mapType;
        public ThemeBlockPaletteSO palette;
    }

    private enum IssueKind
    {
        CrossThemeSprite,
        SharedPaletteSprite,
        UnknownSprite,
        MissingMapGraph,
        MissingPrefab,
        MissingPaletteBinding,
        InvalidPalette
    }

    private readonly struct PaletteSpriteOwner
    {
        public readonly MapType MapType;
        public readonly ThemeBlockPaletteSO Palette;
        public readonly MapBlockDataSO Block;

        public PaletteSpriteOwner(MapType mapType, ThemeBlockPaletteSO palette, MapBlockDataSO block)
        {
            MapType = mapType;
            Palette = palette;
            Block = block;
        }
    }

    private class AuditIssue
    {
        public IssueKind kind;
        public int levelId;
        public MapType expectedMapType;
        public LevelConfigSO level;
        public MapGraphSO mapGraph;
        public string prefabPath;
        public string objectPath;
        public Sprite sprite;
        public List<PaletteSpriteOwner> owners = new();
        public string message;
    }

    [SerializeField] private LevelDatabaseSO levelDatabase;
    [SerializeField] private List<MapTypePaletteBinding> paletteBindings = new();
    [SerializeField] private bool includeInactive = true;
    [SerializeField] private bool reportUnknownSprites = true;
    [SerializeField] private bool reportSharedPaletteSprites = true;
    [SerializeField] private bool scanEachPrefabOnce = false;

    private readonly List<AuditIssue> _issues = new();
    private Vector2 _scroll;
    private Vector2 _bindingScroll;

    [MenuItem("HeroTower/Map Tools/Theme Sprite Usage Audit")]
    private static void Open()
    {
        GetWindow<ThemeSpriteUsageAuditWindow>("Theme Sprite Audit");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Theme Sprite Usage Audit", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Checks map prefabs from LevelDatabaseSO against MapType -> ThemeBlockPaletteSO bindings. "
            + "Use it to find sprites from another map theme that would pull unwanted addressable dependencies.",
            MessageType.Info);

        DrawInputs();
        DrawActions();
        DrawResults();
    }

    private void DrawInputs()
    {
        levelDatabase = (LevelDatabaseSO)EditorGUILayout.ObjectField(
            "Level Database",
            levelDatabase,
            typeof(LevelDatabaseSO),
            false);

        includeInactive = EditorGUILayout.Toggle("Include Inactive", includeInactive);
        reportUnknownSprites = EditorGUILayout.Toggle("Report Unknown Sprites", reportUnknownSprites);
        reportSharedPaletteSprites = EditorGUILayout.Toggle("Report Shared Palette Sprites", reportSharedPaletteSprites);
        scanEachPrefabOnce = EditorGUILayout.Toggle("Scan Each Prefab Once", scanEachPrefabOnce);

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("MapType -> ThemeBlockPaletteSO", EditorStyles.boldLabel);

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            _bindingScroll = EditorGUILayout.BeginScrollView(_bindingScroll, GUILayout.MinHeight(90), GUILayout.MaxHeight(180));

            for (var i = 0; i < paletteBindings.Count; i++)
            {
                var binding = paletteBindings[i];
                using (new EditorGUILayout.HorizontalScope())
                {
                    binding.mapType = (MapType)EditorGUILayout.EnumPopup(binding.mapType, GUILayout.Width(110));
                    binding.palette = (ThemeBlockPaletteSO)EditorGUILayout.ObjectField(
                        binding.palette,
                        typeof(ThemeBlockPaletteSO),
                        false);

                    if (GUILayout.Button("X", GUILayout.Width(24)))
                    {
                        paletteBindings.RemoveAt(i);
                        i--;
                    }
                }
            }

            EditorGUILayout.EndScrollView();

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Add Binding"))
                    paletteBindings.Add(new MapTypePaletteBinding());

                if (GUILayout.Button("Add Selected Palettes"))
                    AddSelectedPalettes();
            }
        }
    }

    private void DrawActions()
    {
        EditorGUILayout.Space(8);

        using (new EditorGUILayout.HorizontalScope())
        {
            GUI.enabled = levelDatabase != null;
            if (GUILayout.Button("Run Audit", GUILayout.Height(28)))
                RunAudit();
            GUI.enabled = true;

            if (GUILayout.Button("Clear", GUILayout.Height(28)))
                _issues.Clear();

            GUI.enabled = _issues.Count > 0;
            if (GUILayout.Button("Copy TSV", GUILayout.Height(28)))
                CopyResultsToClipboard();
            GUI.enabled = true;
        }
    }

    private void DrawResults()
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField($"Results: {_issues.Count}", EditorStyles.boldLabel);

        if (_issues.Count == 0)
            return;

        DrawSummary();

        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        foreach (var issue in _issues)
            DrawIssue(issue);

        EditorGUILayout.EndScrollView();
    }

    private void DrawSummary()
    {
        var grouped = _issues
            .GroupBy(x => x.kind)
            .Select(g => $"{g.Key}: {g.Count()}");

        EditorGUILayout.HelpBox(string.Join(" | ", grouped), MessageType.None);
    }

    private void DrawIssue(AuditIssue issue)
    {
        var messageType = issue.kind switch
        {
            IssueKind.CrossThemeSprite => MessageType.Error,
            IssueKind.MissingMapGraph => MessageType.Error,
            IssueKind.MissingPrefab => MessageType.Error,
            IssueKind.MissingPaletteBinding => MessageType.Warning,
            IssueKind.InvalidPalette => MessageType.Warning,
            IssueKind.SharedPaletteSprite => MessageType.Warning,
            _ => MessageType.Info
        };

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.HelpBox(issue.message, messageType);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (issue.level != null && GUILayout.Button("Level", GUILayout.Width(70)))
                    Selection.activeObject = issue.level;

                if (issue.mapGraph != null && GUILayout.Button("MapGraph", GUILayout.Width(82)))
                    Selection.activeObject = issue.mapGraph;

                if (issue.sprite != null && GUILayout.Button("Sprite", GUILayout.Width(70)))
                    Selection.activeObject = issue.sprite;

                if (!string.IsNullOrEmpty(issue.prefabPath) && GUILayout.Button("Prefab", GUILayout.Width(70)))
                    Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(issue.prefabPath);
            }
        }
    }

    private void AddSelectedPalettes()
    {
        foreach (var palette in Selection.objects.OfType<ThemeBlockPaletteSO>())
        {
            if (paletteBindings.Any(x => x.palette == palette))
                continue;

            paletteBindings.Add(new MapTypePaletteBinding
            {
                mapType = default,
                palette = palette
            });
        }
    }

    private void RunAudit()
    {
        _issues.Clear();

        if (levelDatabase == null)
        {
            Debug.LogWarning("[ThemeSpriteUsageAudit] Missing LevelDatabaseSO.");
            return;
        }

        var bindingByMapType = BuildBindingLookup();
        var spriteOwners = BuildSpriteOwnerLookup();
        var scannedPrefabPaths = new HashSet<string>();
        var allLevels = levelDatabase.GetAll();

        for (var i = 0; i < allLevels.Count; i++)
        {
            var level = allLevels[i];
            if (level == null)
                continue;

            if (!bindingByMapType.TryGetValue(level.mapType, out var expectedPalette) || expectedPalette == null)
            {
                AddSimpleIssue(
                    IssueKind.MissingPaletteBinding,
                    level,
                    null,
                    null,
                    $"Level {level.levelId + 1} ({level.name}) mapType={level.mapType} has no palette binding.");
                continue;
            }

            var mapGraph = level.mapGraphSO;
            if (mapGraph == null)
            {
                AddSimpleIssue(
                    IssueKind.MissingMapGraph,
                    level,
                    null,
                    null,
                    $"Level {level.levelId + 1} ({level.name}) has no MapGraphSO.");
                continue;
            }

            var prefabPath = ResolveMapPrefabPath(mapGraph);
            if (string.IsNullOrEmpty(prefabPath))
            {
                AddSimpleIssue(
                    IssueKind.MissingPrefab,
                    level,
                    mapGraph,
                    null,
                    $"Level {level.levelId + 1} ({level.name}) MapGraph '{mapGraph.name}' has no resolvable prefab asset.");
                continue;
            }

            if (scanEachPrefabOnce && !scannedPrefabPaths.Add(prefabPath))
                continue;

            AuditPrefab(level, mapGraph, prefabPath, expectedPalette, spriteOwners);
        }

        Debug.Log($"[ThemeSpriteUsageAudit] Completed. Issues: {_issues.Count}");
    }

    private Dictionary<MapType, ThemeBlockPaletteSO> BuildBindingLookup()
    {
        var result = new Dictionary<MapType, ThemeBlockPaletteSO>();

        foreach (var binding in paletteBindings)
        {
            if (binding == null)
                continue;

            if (binding.palette == null)
            {
                _issues.Add(new AuditIssue
                {
                    kind = IssueKind.InvalidPalette,
                    expectedMapType = binding.mapType,
                    message = $"Palette binding for {binding.mapType} is null."
                });
                continue;
            }

            result[binding.mapType] = binding.palette;
        }

        return result;
    }

    private Dictionary<Sprite, List<PaletteSpriteOwner>> BuildSpriteOwnerLookup()
    {
        var result = new Dictionary<Sprite, List<PaletteSpriteOwner>>();

        foreach (var binding in paletteBindings)
        {
            if (binding?.palette == null)
                continue;

            foreach (var block in binding.palette.GetAll())
            {
                if (block == null || block.sprite == null)
                    continue;

                if (!result.TryGetValue(block.sprite, out var owners))
                {
                    owners = new List<PaletteSpriteOwner>();
                    result.Add(block.sprite, owners);
                }

                if (owners.Any(x => x.Palette == binding.palette && x.Block == block))
                    continue;

                owners.Add(new PaletteSpriteOwner(binding.mapType, binding.palette, block));
            }
        }

        return result;
    }

    private void AuditPrefab(
        LevelConfigSO level,
        MapGraphSO mapGraph,
        string prefabPath,
        ThemeBlockPaletteSO expectedPalette,
        IReadOnlyDictionary<Sprite, List<PaletteSpriteOwner>> spriteOwners)
    {
        GameObject prefabRoot = null;

        try
        {
            prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            var renderers = prefabRoot.GetComponentsInChildren<SpriteRenderer>(includeInactive);

            foreach (var renderer in renderers)
            {
                if (renderer == null || renderer.sprite == null)
                    continue;

                AuditSpriteRenderer(level, mapGraph, prefabPath, prefabRoot, renderer, expectedPalette, spriteOwners);
            }
        }
        catch (Exception ex)
        {
            AddSimpleIssue(
                IssueKind.MissingPrefab,
                level,
                mapGraph,
                prefabPath,
                $"Failed to scan prefab '{prefabPath}'. {ex.Message}");
        }
        finally
        {
            if (prefabRoot != null)
                PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    private void AuditSpriteRenderer(
        LevelConfigSO level,
        MapGraphSO mapGraph,
        string prefabPath,
        GameObject prefabRoot,
        SpriteRenderer renderer,
        ThemeBlockPaletteSO expectedPalette,
        IReadOnlyDictionary<Sprite, List<PaletteSpriteOwner>> spriteOwners)
    {
        var sprite = renderer.sprite;
        var objectPath = GetHierarchyPath(renderer.transform, prefabRoot.transform);

        if (!spriteOwners.TryGetValue(sprite, out var owners) || owners.Count == 0)
        {
            if (!reportUnknownSprites)
                return;

            _issues.Add(new AuditIssue
            {
                kind = IssueKind.UnknownSprite,
                levelId = level.levelId,
                expectedMapType = level.mapType,
                level = level,
                mapGraph = mapGraph,
                prefabPath = prefabPath,
                objectPath = objectPath,
                sprite = sprite,
                message = FormatIssueMessage(
                    IssueKind.UnknownSprite,
                    level,
                    mapGraph,
                    prefabPath,
                    objectPath,
                    sprite,
                    "Sprite is not listed in any selected ThemeBlockPaletteSO.")
            });
            return;
        }

        var hasExpectedOwner = owners.Any(x => x.Palette == expectedPalette);
        if (!hasExpectedOwner)
        {
            _issues.Add(new AuditIssue
            {
                kind = IssueKind.CrossThemeSprite,
                levelId = level.levelId,
                expectedMapType = level.mapType,
                level = level,
                mapGraph = mapGraph,
                prefabPath = prefabPath,
                objectPath = objectPath,
                sprite = sprite,
                owners = owners,
                message = FormatIssueMessage(
                    IssueKind.CrossThemeSprite,
                    level,
                    mapGraph,
                    prefabPath,
                    objectPath,
                    sprite,
                    $"Expected palette '{expectedPalette.name}', but sprite belongs to: {FormatOwners(owners)}")
            });
            return;
        }

        if (reportSharedPaletteSprites && owners.Select(x => x.Palette).Distinct().Count() > 1)
        {
            _issues.Add(new AuditIssue
            {
                kind = IssueKind.SharedPaletteSprite,
                levelId = level.levelId,
                expectedMapType = level.mapType,
                level = level,
                mapGraph = mapGraph,
                prefabPath = prefabPath,
                objectPath = objectPath,
                sprite = sprite,
                owners = owners,
                message = FormatIssueMessage(
                    IssueKind.SharedPaletteSprite,
                    level,
                    mapGraph,
                    prefabPath,
                    objectPath,
                    sprite,
                    $"Sprite exists in multiple palettes: {FormatOwners(owners)}")
            });
        }
    }

    private void AddSimpleIssue(
        IssueKind kind,
        LevelConfigSO level,
        MapGraphSO mapGraph,
        string prefabPath,
        string message)
    {
        _issues.Add(new AuditIssue
        {
            kind = kind,
            levelId = level != null ? level.levelId : -1,
            expectedMapType = level != null ? level.mapType : default,
            level = level,
            mapGraph = mapGraph,
            prefabPath = prefabPath,
            message = message
        });
    }

    private static string ResolveMapPrefabPath(MapGraphSO mapGraph)
    {
        if (mapGraph == null)
            return null;

        if (mapGraph.MapPrefabEditor != null)
        {
            var editorPath = AssetDatabase.GetAssetPath(mapGraph.MapPrefabEditor.gameObject);
            if (!string.IsNullOrEmpty(editorPath))
                return editorPath;
        }

        var reference = mapGraph.MapPrefabReference;
        if (reference == null)
            return null;

        var guid = reference.AssetGUID;
        if (!string.IsNullOrEmpty(guid))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!string.IsNullOrEmpty(path))
                return path;
        }

        var runtimeKey = reference.RuntimeKey?.ToString();
        return !string.IsNullOrEmpty(runtimeKey)
            ? AssetDatabase.GUIDToAssetPath(runtimeKey)
            : null;
    }

    private static string FormatIssueMessage(
        IssueKind kind,
        LevelConfigSO level,
        MapGraphSO mapGraph,
        string prefabPath,
        string objectPath,
        Sprite sprite,
        string detail)
    {
        var spritePath = sprite != null ? AssetDatabase.GetAssetPath(sprite) : string.Empty;
        return $"{kind}\n"
               + $"Level: {level.levelId + 1} ({level.name}) | MapType: {level.mapType}\n"
               + $"MapGraph: {(mapGraph != null ? mapGraph.name : "<null>")}\n"
               + $"Prefab: {prefabPath}\n"
               + $"Object: {objectPath}\n"
               + $"Sprite: {(sprite != null ? sprite.name : "<null>")} | {spritePath}\n"
               + detail;
    }

    private static string FormatOwners(IEnumerable<PaletteSpriteOwner> owners)
    {
        return string.Join(
            ", ",
            owners.Select(x => $"{x.MapType}/{x.Palette.name}/{x.Block.name}").Distinct());
    }

    private static string GetHierarchyPath(Transform target, Transform root)
    {
        if (target == null)
            return string.Empty;

        var stack = new Stack<string>();
        var current = target;

        while (current != null)
        {
            stack.Push(current.name);

            if (current == root)
                break;

            current = current.parent;
        }

        return string.Join("/", stack);
    }

    private void CopyResultsToClipboard()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Kind\tLevel\tMapType\tMapGraph\tPrefab\tObject\tSprite\tSpritePath\tOwners\tMessage");

        foreach (var issue in _issues)
        {
            sb.Append(issue.kind).Append('\t');
            sb.Append(issue.level != null ? (issue.level.levelId + 1).ToString() : string.Empty).Append('\t');
            sb.Append(issue.expectedMapType).Append('\t');
            sb.Append(issue.mapGraph != null ? issue.mapGraph.name : string.Empty).Append('\t');
            sb.Append(issue.prefabPath).Append('\t');
            sb.Append(issue.objectPath).Append('\t');
            sb.Append(issue.sprite != null ? issue.sprite.name : string.Empty).Append('\t');
            sb.Append(issue.sprite != null ? AssetDatabase.GetAssetPath(issue.sprite) : string.Empty).Append('\t');
            sb.Append(issue.owners != null ? FormatOwners(issue.owners) : string.Empty).Append('\t');
            sb.Append(issue.message?.Replace('\n', ' ')).AppendLine();
        }

        EditorGUIUtility.systemCopyBuffer = sb.ToString();
        Debug.Log($"[ThemeSpriteUsageAudit] Copied {_issues.Count} rows to clipboard.");
    }
}
#endif
