using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HeroTower.Map
{
    /// <summary>
    /// ScriptableObject chứa toàn bộ cấu trúc graph của 1 map layout.
    /// - nodes: topology (BFS dùng neighborIds trong MapNodeData)
    /// - connections: visual waypoints cho từng đường nối
    ///
    /// 1 MapGraphSO có thể tái sử dụng cho nhiều level có cùng layout.
    /// Enemy/Item config tách riêng sang LevelConfig.
    /// </summary>
    [CreateAssetMenu(fileName = "MapGraph_Layout_XX", menuName = "HeroTower/Map/Map Graph")]
    public class MapGraphSO : ScriptableObject
    {
        [SerializeField] private List<MapNodeData>       nodes       = new();
        [SerializeField] private List<MapConnectionData> connections = new();

        public IReadOnlyList<MapNodeData>       Nodes       => nodes;
        public IReadOnlyList<MapConnectionData> Connections => connections;

        // ─── Node Queries ────────────────────────────────────────────────────────

        public MapNodeData GetNodeData(string id) =>
            nodes.FirstOrDefault(n => n.id == id);

        public bool HasNode(string id) =>
            nodes.Any(n => n.id == id);

        // ─── Connection Queries ──────────────────────────────────────────────────

        public bool HasConnection(string fromId, string toId) =>
            GetNodeData(fromId)?.neighborIds.Contains(toId) ?? false;

        public MapConnectionData GetConnectionData(string fromId, string toId) =>
            connections.FirstOrDefault(c => c.Connects(fromId, toId));

        /// <summary>
        /// Lấy waypoints từ fromId đến toId (world-space).
        /// Trả về list rỗng nếu connection không có waypoints.
        /// </summary>
        public List<Vector3> GetWaypoints(string fromId, string toId)
        {
            var conn = GetConnectionData(fromId, toId);
            return conn?.GetWaypointsFrom(fromId) ?? new List<Vector3>();
        }

        // ─── Node Mutations (Editor Only) ────────────────────────────────────────

        /// <summary>Thêm node mới hoặc cập nhật position nếu đã tồn tại.</summary>
        public void AddOrUpdateNode(string id, Vector3 localPos)
        {
            var existing = GetNodeData(id);
            if (existing != null)
                existing.localPosition = localPos;
            else
                nodes.Add(new MapNodeData { id = id, localPosition = localPos });
        }

        public void RemoveNode(string id)
        {
            nodes.RemoveAll(n => n.id == id);
            foreach (var node in nodes)
                node.neighborIds.Remove(id);

            // Xóa tất cả connection liên quan
            connections.RemoveAll(c => c.fromId == id || c.toId == id);
        }

        // ─── Connection Mutations (Editor Only) ──────────────────────────────────

        /// <summary>
        /// Tạo connection 2 chiều, đồng thời tạo MapConnectionData (không có waypoints).
        /// Waypoints sẽ được thêm sau qua SetWaypoints() hoặc auto-gen.
        /// </summary>
        public void AddConnection(string fromId, string toId)
        {
            if (fromId == toId) return;

            var from = GetNodeData(fromId);
            var to   = GetNodeData(toId);
            if (from == null || to == null) return;

            // Update topology
            if (!from.neighborIds.Contains(toId)) from.neighborIds.Add(toId);
            if (!to.neighborIds.Contains(fromId)) to.neighborIds.Add(fromId);

            // Tạo ConnectionData nếu chưa có
            if (GetConnectionData(fromId, toId) == null)
            {
                connections.Add(new MapConnectionData
                {
                    fromId = fromId,
                    toId   = toId
                });
            }
        }

        /// <summary>Xóa connection 2 chiều và ConnectionData tương ứng.</summary>
        public void RemoveConnection(string fromId, string toId)
        {
            GetNodeData(fromId)?.neighborIds.Remove(toId);
            GetNodeData(toId)?.neighborIds.Remove(fromId);
            connections.RemoveAll(c => c.Connects(fromId, toId));
        }

        /// <summary>Cập nhật waypoints cho 1 connection. Gọi từ Editor Tool sau khi bake.</summary>
        public void SetWaypoints(string fromId, string toId, List<Vector3> waypoints)
        {
            var conn = GetConnectionData(fromId, toId);
            if (conn == null)
            {
                Debug.LogWarning($"[MapGraphSO] Connection {fromId}↔{toId} không tồn tại. Tạo connection trước.");
                return;
            }
            conn.waypoints = new List<Vector3>(waypoints);
        }

        /// <summary>
        /// Auto-generate waypoints thẳng hàng từ posA đến posB.
        /// count = số waypoints nội bộ (không tính 2 đầu node).
        /// </summary>
        public void AutoGenerateWaypoints(string fromId, string toId, Vector3 worldPosA, Vector3 worldPosB, int count)
        {
            if (count < 0) count = 0;
            var wps = new List<Vector3>(count);
            for (int i = 1; i <= count; i++)
            {
                float t = (float)i / (count + 1);
                wps.Add(Vector3.Lerp(worldPosA, worldPosB, t));
            }
            SetWaypoints(fromId, toId, wps);
        }

        /// <summary>Xóa toàn bộ waypoints của 1 connection.</summary>
        public void ClearWaypoints(string fromId, string toId)
        {
            var conn = GetConnectionData(fromId, toId);
            if (conn != null) conn.waypoints.Clear();
        }
    }
}
