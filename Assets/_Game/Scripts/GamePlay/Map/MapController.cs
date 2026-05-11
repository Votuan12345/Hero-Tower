using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Map
{
    public class MapController : Singleton<MapController>
    {
        [SerializeField] private MapGraphSO graphData;

        private readonly Dictionary<string, MapNode> _nodeMap = new();

        // ─── Lifecycle ───────────────────────────────────────────────────────────

        protected override void Awake()
        {
            base.Awake();
            Initialize();
        }

        private void Initialize()
        {
            if (graphData == null)
            {
                GameLogger.LogError("[MapController] MapGraphSO is not assigned!");
                return;
            }

            _nodeMap.Clear();

            var allNodes = FindObjectsByType<MapNode>(FindObjectsSortMode.None);
            foreach (var node in allNodes)
            {
                if (string.IsNullOrEmpty(node.NodeId))
                {
                    GameLogger.LogWarning($"[MapController] Node '{node.name}' thiếu NodeId, bỏ qua.");
                    continue;
                }
                if (_nodeMap.ContainsKey(node.NodeId))
                {
                    GameLogger.LogWarning($"[MapController] Duplicate NodeId '{node.NodeId}' trên '{node.name}', bỏ qua.");
                    continue;
                }
                _nodeMap[node.NodeId] = node;
            }

            foreach (var nodeData in graphData.Nodes)
            {
                if (!_nodeMap.TryGetValue(nodeData.id, out var node))
                {
                    GameLogger.LogWarning($"[MapController] NodeId '{nodeData.id}' có trong SO nhưng không tìm thấy trong scene.");
                    continue;
                }

                var neighbors = new List<MapNode>();
                foreach (var neighborId in nodeData.neighborIds)
                {
                    if (_nodeMap.TryGetValue(neighborId, out var neighbor))
                        neighbors.Add(neighbor);
                    else
                        GameLogger.LogWarning($"[MapController] Neighbor '{neighborId}' của node '{nodeData.id}' không tìm thấy.");
                }
                node.SetupNeighbors(neighbors);
            }

            GameLogger.Log($"[MapController] Initialized {_nodeMap.Count} nodes.");
        }

        // ─── Pathfinding (BFS) ───────────────────────────────────────────────────
        public List<MapNode> FindPath(MapNode from, MapNode to)
        {
            if (from == null || to == null) return null;
            if (from == to) return new List<MapNode> { from };

            var visited = new HashSet<MapNode> { from };
            var queue   = new Queue<MapNode>();
            var parent  = new Dictionary<MapNode, MapNode> { [from] = null };

            queue.Enqueue(from);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();

                foreach (var neighbor in current.Neighbors)
                {
                    if (visited.Contains(neighbor)) continue;
                    visited.Add(neighbor);
                    parent[neighbor] = current;

                    if (neighbor == to)
                        return ReconstructPath(parent, to);

                    if (!neighbor.IsBlocked)
                        queue.Enqueue(neighbor);
                }
            }

            return null;
        }

        public bool HasValidPath(MapNode from, MapNode to) => FindPath(from, to) != null;

        private static List<MapNode> ReconstructPath(Dictionary<MapNode, MapNode> parent, MapNode to)
        {
            var path    = new List<MapNode>();
            var current = to;
            while (current != null)
            {
                path.Add(current);
                parent.TryGetValue(current, out current);
            }
            path.Reverse();
            return path;
        }

        // ─── Waypoints ───────────────────────────────────────────────────────────
        
        public List<Vector3> GetWaypoints(MapNode from, MapNode to)
        {
            if (from == null || to == null) return new List<Vector3>();
            return graphData.GetWaypoints(from.NodeId, to.NodeId);
        }

        /// <summary>
        /// Kết hợp path nodes + waypoints cho từng edge thành 1 mảng Vector3
        /// dùng thẳng cho DOPath hoặc PathVisualizer.
        ///
        /// Kết quả: [from.pos, wp1, wp2..., node2.pos, wp1, wp2..., to.pos]
        /// </summary>
        public Vector3[] GetFullMovePath(List<MapNode> nodePath)
        {
            if (nodePath == null || nodePath.Count == 0) return System.Array.Empty<Vector3>();
            if (nodePath.Count == 1) return new[] { nodePath[0].transform.position };

            var points = new List<Vector3> { nodePath[0].transform.position };

            for (int i = 0; i < nodePath.Count - 1; i++)
            {
                var waypoints = GetWaypoints(nodePath[i], nodePath[i + 1]);
                points.AddRange(waypoints);
                points.Add(nodePath[i + 1].transform.position);
            }

            return points.ToArray();
        }

        // ─── Entity Management ───────────────────────────────────────────────────

        public void RegisterEntity(MapNode node, IMapEntity entity)
        {
            if (node == null || entity == null) return;
            node.AddEntity(entity);
            entity.OccupiedNode = node;
        }

        public void UnregisterEntity(IMapEntity entity)
        {
            if (entity?.OccupiedNode == null) return;
            entity.OccupiedNode.RemoveEntity(entity);
            entity.OccupiedNode = null;
        }

        // ─── Queries ─────────────────────────────────────────────────────────────

        public MapNode GetNodeById(string id)
        {
            _nodeMap.TryGetValue(id, out var node);
            return node;
        }

        public bool TryGetNode(string id, out MapNode node) =>
            _nodeMap.TryGetValue(id, out node);

        public IReadOnlyDictionary<string, MapNode> GetAllNodes() => _nodeMap;
    }
}
