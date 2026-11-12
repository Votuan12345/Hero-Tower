using UnityEditor;
using UnityEngine;

namespace HeroTower.Editor.GraphToMap
{
    // Lưới mịn = lưới của Level Authoring Tool. Ô thô (u,v) tầng f ↔ ô mịn (K·u + L·f, K·v + L·f): độ cao là dời ô.
    [CreateAssetMenu(fileName = "GraphToMapConfig", menuName = "HeroTower/Map/Graph To Map Config")]
    public class GraphToMapConfigSO : ScriptableObject
    {
        public const string DefaultPath = "Assets/_Game/Data/Configs/LevelGenerator/GraphToMapConfig.asset";

        public float mapScale = 5f;
        public float cellWidth = 1f;
        public float cellHeight = 0.5f;
        [Min(1)] public int fineCellsPerCoarse = 2;
        [Min(1)] public int floorLiftCells = 2;

        public float PlateStepX => fineCellsPerCoarse * cellWidth * mapScale * 0.5f;
        public float PlateStepY => fineCellsPerCoarse * cellHeight * mapScale * 0.5f;
        public float FloorHeight => floorLiftCells * cellHeight * mapScale;
        public int FloorRows => Mathf.Max(1, Mathf.RoundToInt(FloorHeight / PlateStepY));

        public static GraphToMapConfigSO LoadDefault()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GraphToMapConfigSO>(DefaultPath);
            return cfg != null ? cfg : CreateInstance<GraphToMapConfigSO>();
        }

        public Vector2Int FineAnchor(Vector2Int coarse, int floor) =>
            new(fineCellsPerCoarse * coarse.x + floorLiftCells * floor, fineCellsPerCoarse * coarse.y + floorLiftCells * floor);

        public Vector3 CellCenter(Vector2Int coarse, float floor)
        {
            var fine = new Vector2(fineCellsPerCoarse * coarse.x + floorLiftCells * floor, fineCellsPerCoarse * coarse.y + floorLiftCells * floor);
            return AuthoringGrid.CellToWorld(fine, mapScale, cellWidth, cellHeight);
        }
    }
}
