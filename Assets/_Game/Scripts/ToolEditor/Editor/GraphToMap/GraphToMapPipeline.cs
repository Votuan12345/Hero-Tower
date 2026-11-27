using System;
using System.Collections.Generic;
using System.Linq;
using HeroTower.Editor.LevelGenerator;
using HeroTower.Level;
using HeroTower.Shared;
using UnityEngine;

namespace HeroTower.Editor.GraphToMap
{
    public sealed class GraphToMapOptions
    {
        public int Seed = 1;
        public int? Floors;
        public bool FillFloors = true;
        public TerrainKitSO Kit;
        public bool ZoneFences = true;
        public bool BackWall = true;
    }

    public sealed class GraphToMapResult
    {
        public ParseResult Parse;
        public FloorResult Floors;
        public LayoutResult Layout;
        public GenMap Map;
        public GenRequest Request;
        public Dictionary<string, string> NodeIdByLabel = new();
        public Dictionary<string, Vector3> NodePositions = new();
        public Dictionary<(string a, string b), List<Vector3>> Waypoints = new();
        public List<string> Report = new();
        public TerrainKitSO Kit;
        public BlockPlan Blocks;
        public bool Ok => Map != null;
    }

    // Chuỗi: text → tầng → lưới → GenMap (spec §5). Không đụng asset.
    public static class GraphToMapPipeline
    {
        public static GraphToMapResult Run(string text, GraphToMapOptions options, GraphToMapConfigSO cfg)
        {
            var result = new GraphToMapResult { Parse = GraphSpecParser.Parse(text) };
            result.Report.AddRange(result.Parse.Errors.Select(e => "Lỗi: " + e));
            result.Report.AddRange(result.Parse.Warnings.Select(e => "Cảnh báo: " + e));
            if (!result.Parse.Ok) return result;

            var spec = result.Parse.Spec;
            if (options.Floors is int floors) spec.Floors = floors;

            result.Floors = FloorAssigner.Assign(spec);
            result.Report.AddRange(result.Floors.Errors.Select(e => "Lỗi: " + e));
            result.Report.AddRange(result.Floors.Warnings.Select(e => "Cảnh báo: " + e));
            if (!result.Floors.Ok) return result;

            result.Layout = GridLayouter.Layout(spec, result.Floors, new LayoutOptions
            {
                Seed = options.Seed,
                FillFloors = options.FillFloors,
                FloorRows = cfg.FloorRows,
            });
            result.Report.AddRange(result.Layout.Errors.Select(e => "Lỗi: " + e));
            if (!result.Layout.Ok) return result;

            var plan = result.Layout.Plan;
            result.Report.AddRange(plan.Warnings.Select(e => "Cảnh báo: " + e));
            if (plan.FenceEdges.Count > 0) result.Report.Add($"Cần lan can: {plan.FenceEdges.Count} cạnh");

            BuildMap(spec, result, cfg);
            if (options.Kit != null) PlanBlocks(result, options, cfg);
            return result;
        }

        private static void PlanBlocks(GraphToMapResult result, GraphToMapOptions options, GraphToMapConfigSO cfg)
        {
            var kit = options.Kit;
            result.Kit = kit;
            result.Report.AddRange(kit.Validate().Select(e => "Cảnh báo: " + e));
            int? SlotOf(BlockRole role) => kit.TryGet(role, out var e) ? e.slot : role == BlockRole.Floor ? 0 : 2;
            result.Blocks = TerrainBlockPlanner.Plan(result.Layout.Plan, cfg.fineCellsPerCoarse, cfg.floorLiftCells, SlotOf,
                new BlockPlanOptions { ZoneFences = options.ZoneFences, BackWall = options.BackWall });
            result.Report.AddRange(result.Blocks.Report.Select(e => "Cảnh báo: " + e));
            result.Report.AddRange(TerrainWriter.MissingRoles(result.Blocks, kit).Select(e => "Cảnh báo: " + e));
        }

        public static EnemyTheme DefaultEnemyTheme(int mapTheme) => mapTheme switch
        {
            2 => EnemyTheme.Demon,
            3 => EnemyTheme.Skeleton,
            4 => EnemyTheme.Nam,
            _ => EnemyTheme.Goblin,
        };

        private static void BuildMap(GraphSpec spec, GraphToMapResult result, GraphToMapConfigSO cfg)
        {
            var plan = result.Layout.Plan;
            var ordered = spec.Nodes.Where(n => !n.IsStart)
                .OrderBy(n => plan.NodeCells[n.Label].Min(TerrainPlan.Depth))
                .ThenBy(n => plan.NodeCells[n.Label].Min(TerrainPlan.Side))
                .ThenBy(n => n.Label, StringComparer.Ordinal).ToList();
            ordered.Insert(0, spec.Start);
            for (int i = 0; i < ordered.Count; i++) result.NodeIdByLabel[ordered[i].Label] = $"Node_{i + 1}";

            var goal = spec.Goal;
            var map = new GenMap
            {
                StartId = "Node_1",
                GoalId = result.NodeIdByLabel[goal.Label],
                Theme = spec.Enemy ?? DefaultEnemyTheme(spec.Theme),
                LevelType = goal.Kind switch { GenEntityKind.Boss => LevelType.Boss, GenEntityKind.Princess => LevelType.SaveTheGirl, _ => LevelType.Normal },
            };

            foreach (var node in ordered)
            {
                string id = result.NodeIdByLabel[node.Label];
                var cells = plan.NodeCells[node.Label];
                map.Nodes[id] = new GenNode
                {
                    Id = id,
                    Cell = cells[0],
                    Kind = node.Kind,
                    Value = node.Value,
                    Neighbors = spec.Neighbors(node.Label).Select(l => result.NodeIdByLabel[l]).ToList(),
                };
                var center = cells.Aggregate(Vector3.zero, (sum, c) => sum + cfg.CellCenter(c, plan.Cells[c].Floor)) / cells.Count;
                result.NodePositions[id] = center;
            }

            foreach (var ((a, b), route) in plan.Routes)
            {
                var points = route.Skip(1).Take(route.Count - 2).Select(c =>
                {
                    var cell = plan.Cells[c];
                    return cfg.CellCenter(c, cell.Kind == PlanCellKind.Stair ? cell.Floor + 0.5f : cell.Floor);
                }).ToList();
                result.Waypoints[(result.NodeIdByLabel[a], result.NodeIdByLabel[b])] = points;
            }

            result.Request = new GenRequest
            {
                LevelNumber = spec.Level,
                StartPower = spec.StartPower,
                Theme = map.Theme,
                Goal = goal.Kind switch { GenEntityKind.Boss => GenGoal.Boss, GenEntityKind.Princess => GenGoal.Princess, _ => GenGoal.EndRoom },
            };
            result.Map = map;
        }
    }
}
