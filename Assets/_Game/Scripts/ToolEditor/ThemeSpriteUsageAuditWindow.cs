#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HeroTower.Level;
using HeroTower.Map;
using HeroTower.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class ThemeSpriteUsageAuditWindow : EditorWindow
{
    private const string RootIndexPath = "<root>";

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

    private enum HighlightSeverity
    {
        None,
        Warning,
        Error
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
        public string objectIndexPath;
        public Sprite sprite;
        public List<PaletteSpriteOwner> owners = new();
        public string message;
    }

    private class AuditIssueGroup
    {
        public int levelId;
        public MapType expectedMapType;
        public LevelConfigSO level;
        public MapGraphSO mapGraph;
        public string prefabPath;
        public readonly List<AuditIssue> issues = new();
        public readonly Dictionary<IssueKind, int> kindCounts = new();
        public readonly HashSet<Sprite> sprites = new();
        public readonly HashSet<string> objectPaths = new();
        public int errorCount;
        public int warningCount;
        public int infoCount;
    }

    [SerializeField] private LevelDatabaseSO levelDatabase;
    [SerializeField] private List<MapTypePaletteBinding> paletteBindings = new();
    [SerializeField] private bool includeInactive = true;
    [SerializeField] private bool reportUnknownSprites = true;
    [SerializeField] private bool reportSharedPaletteSprites = true;
    [SerializeField] private bool scanEachPrefabOnce = false;
    [SerializeField] private bool highlightHierarchyRows = true;

    private readonly List<AuditIssue> _issues = new();
    private readonly List<AuditIssueGroup> _issueGroups = new();
    private readonly Dictionary<string, Dictionary<string, HighlightSeverity>> _highlightByPrefabAndIndexPath =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Dictionary<string, HighlightSeverity>> _highlightByPrefabAndObjectPath =
        new(StringComparer.OrdinalIgnoreCase);
    private Vector2 _scroll;
    private Vector2 _bindingScroll;
    private bool _highlightCacheDirty = true;
    private string _summaryText = string.Empty;

    [MenuItem("HeroTower/Map Tools/Theme Sprite Usage Audit")]
    private static void Open()
    {
        GetWindow<ThemeSpriteUsageAuditWindow>("Theme Sprite Audit");
    }

    private void OnEnable()
    {
        EditorApplication.hierarchyWindowItemOnGUI -= OnHierarchyWindowItemGUI;
        EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyWindowItemGUI;
    }

    private void OnDisable()
    {
        EditorApplication.hierarchyWindowItemOnGUI -= OnHierarchyWindowItemGUI;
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

        EditorGUI.BeginChangeCheck();
        highlightHierarchyRows = EditorGUILayout.Toggle("Highlight Hierarchy Rows", highlightHierarchyRows);
        if (EditorGUI.EndChangeCheck())
            EditorApplication.RepaintHierarchyWindow();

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
            {
                _issues.Clear();
                _issueGroups.Clear();
                _summaryText = string.Empty;
                MarkHighlightCacheDirty();
            }

            GUI.enabled = _issues.Count > 0;
            if (GUILayout.Button("Copy Full TSV", GUILayout.Height(28)))
                CopyResultsToClipboard();
            GUI.enabled = true;
        }
    }

    private void DrawResults()
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField(
            $"Results: {_issues.Count} issues / {_issueGroups.Count} level rows",
            EditorStyles.boldLabel);

        if (_issues.Count == 0)
            return;

        DrawSummary();

        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        foreach (var group in _issueGroups)
            DrawIssueGroup(group);

        EditorGUILayout.EndScrollView();
    }

    private void DrawSummary()
    {
        if (!string.IsNullOrEmpty(_summaryText))
            EditorGUILayout.HelpBox(_summaryText, MessageType.None);
    }

    private void DrawIssueGroup(AuditIssueGroup group)
    {
        var messageType = GetGroupMessageType(group);

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.HelpBox(FormatGroupMessage(group), messageType);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (group.level != null && GUILayout.Button("Level", GUILayout.Width(70)))
                    Selection.activeObject = group.level;

                if (group.mapGraph != null && GUILayout.Button("MapGraph", GUILayout.Width(82)))
                    Selection.activeObject = group.mapGraph;

                if (!string.IsNullOrEmpty(group.prefabPath) && GUILayout.Button("Prefab", GUILayout.Width(70)))
                    Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(group.prefabPath);

                var issueToOpen = GetBestOpenIssue(group);

                GUI.enabled = issueToOpen != null;
                if (GUILayout.Button("Open/Highlight", GUILayout.Width(112)))
                    OpenPrefabAndSelectIssue(issueToOpen);
                GUI.enabled = true;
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
        _issueGroups.Clear();
        _summaryText = string.Empty;
        MarkHighlightCacheDirty();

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

        RebuildIssueGroups();
        MarkHighlightCacheDirty();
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
        var objectIndexPath = GetHierarchyIndexPath(renderer.transform, prefabRoot.transform);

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
                objectIndexPath = objectIndexPath,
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
                objectIndexPath = objectIndexPath,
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
                objectIndexPath = objectIndexPath,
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

    private static string GetHierarchyIndexPath(Transform target, Transform root)
    {
        if (target == null)
            return string.Empty;

        if (root == null || target == root)
            return RootIndexPath;

        var stack = new Stack<int>();
        var current = target;

        while (current != null && current != root)
        {
            stack.Push(current.GetSiblingIndex());
            current = current.parent;
        }

        return stack.Count > 0
            ? string.Join("/", stack)
            : RootIndexPath;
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

    private static MessageType GetMessageType(IssueKind kind)
    {
        return kind switch
        {
            IssueKind.CrossThemeSprite => MessageType.Error,
            IssueKind.MissingMapGraph => MessageType.Error,
            IssueKind.MissingPrefab => MessageType.Error,
            IssueKind.MissingPaletteBinding => MessageType.Warning,
            IssueKind.InvalidPalette => MessageType.Warning,
            IssueKind.SharedPaletteSprite => MessageType.Warning,
            _ => MessageType.Info
        };
    }

    private void RebuildIssueGroups()
    {
        _issueGroups.Clear();
        _summaryText = BuildSummaryText();

        var groupByKey = new Dictionary<string, AuditIssueGroup>();

        foreach (var issue in _issues)
        {
            var key = GetIssueGroupKey(issue);
            if (!groupByKey.TryGetValue(key, out var group))
            {
                group = CreateIssueGroup(issue);
                groupByKey.Add(key, group);
                _issueGroups.Add(group);
            }

            AddIssueToGroup(group, issue);
        }

        _issueGroups.Sort(CompareIssueGroups);
    }

    private string BuildSummaryText()
    {
        if (_issues.Count == 0)
            return string.Empty;

        var kindCounts = new Dictionary<IssueKind, int>();
        foreach (var issue in _issues)
        {
            if (issue == null)
                continue;

            if (!kindCounts.ContainsKey(issue.kind))
                kindCounts.Add(issue.kind, 0);
            kindCounts[issue.kind]++;
        }

        return string.Join(
            " | ",
            kindCounts
                .OrderByDescending(x => GetIssueKindRank(x.Key))
                .ThenBy(x => x.Key.ToString())
                .Select(x => $"{x.Key}: {x.Value}"));
    }

    private static string GetIssueGroupKey(AuditIssue issue)
    {
        if (issue == null)
            return "null";

        if (issue.level != null)
            return $"level:{issue.level.GetInstanceID()}";

        var prefabPath = NormalizeAssetPath(issue.prefabPath);
        if (!string.IsNullOrEmpty(prefabPath))
            return $"prefab:{prefabPath}";

        return $"setup:{issue.kind}:{issue.expectedMapType}:{issue.message}";
    }

    private static AuditIssueGroup CreateIssueGroup(AuditIssue issue)
    {
        return new AuditIssueGroup
        {
            levelId = issue != null ? issue.levelId : -1,
            expectedMapType = issue != null ? issue.expectedMapType : default,
            level = issue?.level,
            mapGraph = issue?.mapGraph,
            prefabPath = issue?.prefabPath
        };
    }

    private static void AddIssueToGroup(AuditIssueGroup group, AuditIssue issue)
    {
        if (group == null || issue == null)
            return;

        group.issues.Add(issue);

        if (group.level == null && issue.level != null)
            group.level = issue.level;
        if (group.mapGraph == null && issue.mapGraph != null)
            group.mapGraph = issue.mapGraph;
        if (string.IsNullOrEmpty(group.prefabPath) && !string.IsNullOrEmpty(issue.prefabPath))
            group.prefabPath = issue.prefabPath;

        if (!group.kindCounts.ContainsKey(issue.kind))
            group.kindCounts.Add(issue.kind, 0);
        group.kindCounts[issue.kind]++;

        if (issue.sprite != null)
            group.sprites.Add(issue.sprite);
        var objectKey = !string.IsNullOrEmpty(issue.objectIndexPath)
            ? issue.objectIndexPath
            : issue.objectPath;
        if (!string.IsNullOrEmpty(objectKey))
            group.objectPaths.Add(objectKey);

        switch (GetMessageType(issue.kind))
        {
            case MessageType.Error:
                group.errorCount++;
                break;
            case MessageType.Warning:
                group.warningCount++;
                break;
            default:
                group.infoCount++;
                break;
        }
    }

    private static int CompareIssueGroups(AuditIssueGroup a, AuditIssueGroup b)
    {
        if (a == null && b == null)
            return 0;
        if (a == null)
            return 1;
        if (b == null)
            return -1;

        var levelCompare = a.levelId.CompareTo(b.levelId);
        if (levelCompare != 0)
            return levelCompare;

        return string.Compare(
            NormalizeAssetPath(a.prefabPath),
            NormalizeAssetPath(b.prefabPath),
            StringComparison.OrdinalIgnoreCase);
    }

    private static MessageType GetGroupMessageType(AuditIssueGroup group)
    {
        if (group == null)
            return MessageType.None;

        if (group.errorCount > 0)
            return MessageType.Error;
        if (group.warningCount > 0)
            return MessageType.Warning;
        return MessageType.Info;
    }

    private static string FormatGroupMessage(AuditIssueGroup group)
    {
        if (group == null)
            return string.Empty;

        var levelText = group.level != null
            ? $"Level {group.level.levelId + 1} ({group.level.name})"
            : "Tool Setup";
        var mapGraphText = group.mapGraph != null ? group.mapGraph.name : "<null>";
        var prefabText = string.IsNullOrEmpty(group.prefabPath) ? "<none>" : group.prefabPath;

        return $"{levelText} | MapType: {group.expectedMapType}\n"
               + $"MapGraph: {mapGraphText}\n"
               + $"Prefab: {prefabText}\n"
               + $"Issues: {FormatGroupCounts(group)}\n"
               + $"Affected: {group.objectPaths.Count} objects | {group.sprites.Count} sprites";
    }

    private static string FormatGroupCounts(AuditIssueGroup group)
    {
        if (group == null || group.kindCounts.Count == 0)
            return "0";

        return string.Join(
            " | ",
            group.kindCounts
                .OrderByDescending(x => GetIssueKindRank(x.Key))
                .ThenBy(x => x.Key.ToString())
                .Select(x => $"{x.Key}: {x.Value}"));
    }

    private static int GetIssueKindRank(IssueKind kind)
    {
        return GetMessageType(kind) switch
        {
            MessageType.Error => 3,
            MessageType.Warning => 2,
            MessageType.Info => 1,
            _ => 0
        };
    }

    private static AuditIssue GetBestOpenIssue(AuditIssueGroup group)
    {
        if (group == null)
            return null;

        AuditIssue bestIssue = null;
        var bestRank = -1;

        foreach (var issue in group.issues)
        {
            if (issue == null ||
                string.IsNullOrEmpty(issue.prefabPath) ||
                string.IsNullOrEmpty(issue.objectPath))
            {
                continue;
            }

            var rank = GetIssueKindRank(issue.kind);
            if (rank <= bestRank)
                continue;

            bestIssue = issue;
            bestRank = rank;
        }

        return bestIssue;
    }

    private static HighlightSeverity GetHighlightSeverity(IssueKind kind)
    {
        return kind switch
        {
            IssueKind.CrossThemeSprite => HighlightSeverity.Error,
            IssueKind.SharedPaletteSprite => HighlightSeverity.Warning,
            _ => HighlightSeverity.None
        };
    }

    private void OpenPrefabAndSelectIssue(AuditIssue issue)
    {
        if (issue == null || string.IsNullOrEmpty(issue.prefabPath))
            return;

        PrefabStageUtility.OpenPrefab(issue.prefabPath);
        MarkHighlightCacheDirty();

        EditorApplication.delayCall += () =>
        {
            SelectIssueObjectInCurrentPrefab(issue);
            EditorApplication.RepaintHierarchyWindow();
        };
    }

    private void SelectIssueObjectInCurrentPrefab(AuditIssue issue)
    {
        var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
        if (prefabStage == null || issue == null)
            return;

        var currentPrefabPath = NormalizeAssetPath(prefabStage.assetPath);
        var issuePrefabPath = NormalizeAssetPath(issue.prefabPath);
        if (!string.Equals(currentPrefabPath, issuePrefabPath, StringComparison.OrdinalIgnoreCase))
            return;

        var root = prefabStage.prefabContentsRoot != null
            ? prefabStage.prefabContentsRoot.transform
            : null;
        if (root == null)
            return;

        var target = FindTransformByIndexPath(root, issue.objectIndexPath)
                     ?? FindTransformByPath(root, issue.objectPath);
        if (target == null)
            return;

        Selection.activeGameObject = target.gameObject;
        EditorGUIUtility.PingObject(target.gameObject);
    }

    private void OnHierarchyWindowItemGUI(int instanceId, Rect selectionRect)
    {
        if (!highlightHierarchyRows || _issues.Count == 0 || Event.current.type != EventType.Repaint)
            return;

        if (_highlightCacheDirty)
            RebuildHighlightCache();

        var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
        if (prefabStage == null || prefabStage.prefabContentsRoot == null)
            return;

        var currentPrefabPath = NormalizeAssetPath(prefabStage.assetPath);
        if (string.IsNullOrEmpty(currentPrefabPath))
            return;

        var gameObject = EditorUtility.InstanceIDToObject(instanceId) as GameObject;
        if (gameObject == null)
            return;

        var root = prefabStage.prefabContentsRoot.transform;
        var indexPath = GetHierarchyIndexPath(gameObject.transform, root);
        if (TryGetHighlightByIndexPath(currentPrefabPath, indexPath, out var severity))
        {
            DrawHierarchyHighlight(selectionRect, severity);
            return;
        }

        var objectPath = GetHierarchyPath(gameObject.transform, root);
        if (TryGetHighlightByObjectPath(currentPrefabPath, objectPath, out severity))
            DrawHierarchyHighlight(selectionRect, severity);
    }

    private void RebuildHighlightCache()
    {
        _highlightByPrefabAndIndexPath.Clear();
        _highlightByPrefabAndObjectPath.Clear();

        foreach (var issue in _issues)
        {
            var severity = GetHighlightSeverity(issue.kind);
            if (severity == HighlightSeverity.None)
                continue;

            var prefabPath = NormalizeAssetPath(issue.prefabPath);
            if (string.IsNullOrEmpty(prefabPath))
                continue;

            if (!string.IsNullOrEmpty(issue.objectIndexPath))
                AddHighlight(_highlightByPrefabAndIndexPath, prefabPath, issue.objectIndexPath, severity);

            if (!string.IsNullOrEmpty(issue.objectPath))
                AddHighlight(_highlightByPrefabAndObjectPath, prefabPath, issue.objectPath, severity);
        }

        _highlightCacheDirty = false;
    }

    private static void AddHighlight(
        Dictionary<string, Dictionary<string, HighlightSeverity>> lookup,
        string prefabPath,
        string objectPath,
        HighlightSeverity severity)
    {
        if (!lookup.TryGetValue(prefabPath, out var objectLookup))
        {
            objectLookup = new Dictionary<string, HighlightSeverity>(StringComparer.Ordinal);
            lookup.Add(prefabPath, objectLookup);
        }

        if (!objectLookup.TryGetValue(objectPath, out var existing) ||
            GetSeverityRank(severity) > GetSeverityRank(existing))
        {
            objectLookup[objectPath] = severity;
        }
    }

    private bool TryGetHighlightByIndexPath(
        string prefabPath,
        string indexPath,
        out HighlightSeverity severity)
    {
        severity = HighlightSeverity.None;

        if (_highlightByPrefabAndIndexPath.TryGetValue(prefabPath, out var indexLookup) &&
            !string.IsNullOrEmpty(indexPath) &&
            indexLookup.TryGetValue(indexPath, out severity))
        {
            return true;
        }

        return false;
    }

    private bool TryGetHighlightByObjectPath(
        string prefabPath,
        string objectPath,
        out HighlightSeverity severity)
    {
        severity = HighlightSeverity.None;

        if (_highlightByPrefabAndObjectPath.TryGetValue(prefabPath, out var objectLookup) &&
            !string.IsNullOrEmpty(objectPath) &&
            objectLookup.TryGetValue(objectPath, out severity))
        {
            return true;
        }

        return false;
    }

    private static void DrawHierarchyHighlight(Rect selectionRect, HighlightSeverity severity)
    {
        var rowRect = new Rect(0f, selectionRect.y, EditorGUIUtility.currentViewWidth, selectionRect.height);
        var color = severity == HighlightSeverity.Error
            ? new Color(1f, 0.12f, 0.12f, 0.34f)
            : new Color(1f, 0.72f, 0.05f, 0.32f);

        EditorGUI.DrawRect(rowRect, color);

        var stripRect = new Rect(rowRect.x, rowRect.y, 4f, rowRect.height);
        var stripColor = severity == HighlightSeverity.Error
            ? new Color(1f, 0.05f, 0.05f, 0.9f)
            : new Color(1f, 0.65f, 0f, 0.9f);
        EditorGUI.DrawRect(stripRect, stripColor);
    }

    private static int GetSeverityRank(HighlightSeverity severity)
    {
        return severity switch
        {
            HighlightSeverity.Error => 2,
            HighlightSeverity.Warning => 1,
            _ => 0
        };
    }

    private static Transform FindTransformByIndexPath(Transform root, string indexPath)
    {
        if (root == null || string.IsNullOrEmpty(indexPath))
            return null;

        if (indexPath == RootIndexPath)
            return root;

        var current = root;
        var parts = indexPath.Split('/');

        foreach (var part in parts)
        {
            if (!int.TryParse(part, out var childIndex))
                return null;

            if (childIndex < 0 || childIndex >= current.childCount)
                return null;

            current = current.GetChild(childIndex);
        }

        return current;
    }

    private static Transform FindTransformByPath(Transform root, string objectPath)
    {
        if (root == null || string.IsNullOrEmpty(objectPath))
            return null;

        var parts = objectPath.Split('/');
        var current = root;
        var startIndex = parts.Length > 0 && parts[0] == root.name ? 1 : 0;

        for (var i = startIndex; i < parts.Length; i++)
        {
            current = FindDirectChildByName(current, parts[i]);
            if (current == null)
                return null;
        }

        return current;
    }

    private static Transform FindDirectChildByName(Transform parent, string childName)
    {
        if (parent == null)
            return null;

        for (var i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (child.name == childName)
                return child;
        }

        return null;
    }

    private static string NormalizeAssetPath(string path)
    {
        return string.IsNullOrEmpty(path)
            ? string.Empty
            : path.Replace('\\', '/');
    }

    private void MarkHighlightCacheDirty()
    {
        _highlightCacheDirty = true;
        EditorApplication.RepaintHierarchyWindow();
    }
}
#endif
