#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Editor
{
    public enum QuickAssetKind { Level, Graph, Layout, Prefab }

    public enum QuickLevelSet { Normal, TapJoy }

    public sealed class QuickLevelFolders
    {
        public string Level;
        public string Graph;
        public string Layout;
        public string Prefab;

        public static QuickLevelFolders Default(QuickLevelSet set = QuickLevelSet.Normal) => set == QuickLevelSet.TapJoy
            ? new()
            {
                Level = "Assets/_Game/Data/Configs/TapJoy/Levels",
                Graph = "Assets/_Game/Data/Configs/TapJoy/MapGraphs",
                Layout = "Assets/_Game/Data/Configs/Create Map/Map",
                Prefab = "Assets/_Game/Prefabs/Maps/MapTapJoy"
            }
            : new()
            {
                Level = "Assets/_Game/Data/Configs/Normal/Levels",
                Graph = "Assets/_Game/Data/Configs/Normal/MapGraphs",
                Layout = "Assets/_Game/Data/Configs/Create Map/Map",
                Prefab = "Assets/_Game/Prefabs/Maps/MapNormal"
            };

        public string Get(QuickAssetKind kind) => kind switch
        {
            QuickAssetKind.Level => Level,
            QuickAssetKind.Graph => Graph,
            QuickAssetKind.Layout => Layout,
            _ => Prefab
        };

        public void Set(QuickAssetKind kind, string folder)
        {
            switch (kind)
            {
                case QuickAssetKind.Level: Level = folder; break;
                case QuickAssetKind.Graph: Graph = folder; break;
                case QuickAssetKind.Layout: Layout = folder; break;
                default: Prefab = folder; break;
            }
        }
    }

    public static class QuickLevelBuilder
    {
        public static readonly Vector3 DefaultStep = new(6f, 3f, 0f);

        public static string Suffix(QuickLevelSet set) => set == QuickLevelSet.TapJoy ? "_TJ" : string.Empty;

        public static string FileName(QuickAssetKind kind, int level, QuickLevelSet set = QuickLevelSet.Normal) => kind switch
        {
            QuickAssetKind.Level => $"Level_{level}{Suffix(set)}.asset",
            QuickAssetKind.Graph => $"MapGraph_Layout_{level}{Suffix(set)}.asset",
            QuickAssetKind.Layout => $"MapLayout_{level}{Suffix(set)}.asset",
            _ => $"Map_Level{level}{Suffix(set)}.prefab"
        };

        public static string AssetPath(string folder, QuickAssetKind kind, int level, QuickLevelSet set = QuickLevelSet.Normal) =>
            $"{(folder ?? string.Empty).Replace('\\', '/').TrimEnd('/')}/{FileName(kind, level, set)}";

        public static string NodeId(int index) => $"Node_{index}";

        public static IReadOnlyList<(string id, Vector3 pos)> Nodes(int count, Vector3 step)
        {
            var nodes = new List<(string, Vector3)>();
            for (int i = 1; i <= Mathf.Max(1, count); i++)
                nodes.Add((NodeId(i), step * (i - 1)));
            return nodes;
        }

        public static IReadOnlyList<(string from, string to)> ChainEdges(int count)
        {
            var edges = new List<(string, string)>();
            for (int i = 1; i < count; i++)
                edges.Add((NodeId(i), NodeId(i + 1)));
            return edges;
        }
    }
}
#endif
