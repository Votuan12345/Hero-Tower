using System.Collections.Generic;
using HeroTower.Editor.LevelGenerator;
using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor.GraphToMap
{
    // Lưu bước 1 (spec §9): dùng lại GenAssetFactory + GenSaver, thêm waypoint và sàn tạm theo tầng.
    public static class GraphToMapSaver
    {
        private static readonly Color[] FloorColors =
        {
            new(0.72f, 0.9f, 0.68f, 1f),
            new(0.98f, 0.9f, 0.5f, 1f),
            new(0.98f, 0.68f, 0.4f, 1f),
            new(0.92f, 0.45f, 0.45f, 1f),
        };

        public static List<string> Conflicts(int level, string root = "Assets/_Game")
        {
            var list = GenSaver.Conflicts(level, root);
            string layout = TerrainWriter.LayoutPath(level, root);
            if (System.IO.File.Exists(layout)) list.Add(layout);
            return list;
        }

        public static bool Save(GraphToMapResult result, GraphToMapConfigSO cfg, out string error, string root = "Assets/_Game", bool addressable = true)
        {
            error = null;
            if (result == null || !result.Ok)
            {
                error = "Chưa dựng được bố cục, không lưu.";
                return false;
            }

            var genCfg = LevelGeneratorConfigSO.LoadDefault();
            int level = result.Request.LevelNumber;
            string layoutPath = TerrainWriter.LayoutPath(level, root);
            if (result.Blocks != null && System.IO.File.Exists(layoutPath))
            {
                error = "Đã có file, không ghi đè: " + layoutPath;
                return false;
            }

            var layout = result.Blocks != null ? TerrainWriter.BuildLayout(result.Blocks, result.Kit, cfg) : null;
            var assets = GenAssetFactory.Create(result.Map, result.Request, genCfg, n => result.NodePositions[n.Id]);
            try
            {
                GenAssetFactory.WriteValues(result.Map, assets, genCfg, level);
                foreach (var ((a, b), points) in result.Waypoints)
                {
                    if (points.Count == 0) continue;
                    var ordered = new List<Vector3>(points);
                    if (assets.Graph.GetConnectionData(a, b).fromId != a) ordered.Reverse();
                    assets.Graph.SetWaypoints(a, b, ordered);
                }

                var extras = new GenPrefabExtras
                {
                    DrawStraightPaths = false,
                    Build = layout != null
                        ? (prefabRoot, _) => TerrainWriter.BuildObjects(prefabRoot, layout, cfg)
                        : (prefabRoot, _) => BuildFloors(prefabRoot, result.Layout.Plan, cfg),
                };
                var variant = new GenVariant { Map = result.Map, Assets = assets, Passed = true };
                if (GenSaver.Save(variant, result.Request, genCfg, out error, root, addressable, extras))
                {
                    if (layout != null) TerrainWriter.SaveLayout(layout, layoutPath);
                    return true;
                }
            }
            catch (System.Exception e)
            {
                error = e.Message;
            }

            assets.Destroy();
            if (layout != null) Object.DestroyImmediate(layout);
            return false;
        }

        private static void BuildFloors(GameObject root, TerrainPlan plan, GraphToMapConfigSO cfg)
        {
            var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            float unit = sprite != null ? sprite.bounds.size.x : 1f;
            float side = 2f * cfg.PlateStepX / Mathf.Sqrt(2f) * 0.96f;
            var floorsRoot = new GameObject("GraphToMap_Floors").transform;
            floorsRoot.SetParent(root.transform, false);
            foreach (var (cell, data) in plan.Cells)
            {
                string kind = data.Kind == PlanCellKind.Stair ? "Stair" : "Floor";
                var go = new GameObject($"{kind}_{cell.x}_{cell.y}_T{data.Floor}");
                go.transform.SetParent(floorsRoot, false);
                go.transform.localPosition = cfg.CellCenter(cell, data.Kind == PlanCellKind.Stair ? data.Floor + 0.5f : data.Floor);
                go.transform.localScale = new Vector3(1f, cfg.PlateStepY / cfg.PlateStepX, 1f);

                var tile = new GameObject("Tile");
                tile.transform.SetParent(go.transform, false);
                tile.transform.localRotation = Quaternion.Euler(0, 0, 45f);
                tile.transform.localScale = Vector3.one * (side / unit);
                var renderer = tile.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                var color = FloorColors[Mathf.Clamp(data.Floor, 0, FloorColors.Length - 1)];
                renderer.color = data.Kind == PlanCellKind.Stair ? Color.Lerp(color, Color.white, 0.5f) : color;
                renderer.sortingOrder = -100 - TerrainPlan.Depth(cell) * 10 + data.Floor;
            }
        }
    }
}
