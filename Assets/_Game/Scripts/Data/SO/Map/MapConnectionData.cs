using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Map
{
    /// <summary>
    /// Data của 1 connection giữa 2 node, bao gồm waypoints để PlayerController di chuyển mượt.
    /// A↔B dùng chung 1 bộ waypoints — chiều ngược lại tự động reverse.
    /// Waypoints lưu ở world-space (được bake từ Editor Tool).
    /// </summary>
    [Serializable]
    public class MapConnectionData
    {
        public string fromId;
        public string toId;

        [Tooltip("World-space waypoints từ fromId đến toId. Bake từ Editor Tool.")]
        public List<Vector3> waypoints = new();

        /// <summary>Connection này có nối 2 node đó không (không phân biệt chiều).</summary>
        public bool Connects(string a, string b) =>
            (fromId == a && toId == b) || (fromId == b && toId == a);

        /// <summary>
        /// Lấy waypoints đi từ startId đến node còn lại.
        /// Nếu startId == fromId → trả về đúng chiều.
        /// Nếu startId == toId   → trả về reversed.
        /// </summary>
        public List<Vector3> GetWaypointsFrom(string startId)
        {
            var result = new List<Vector3>(waypoints);
            if (startId == toId) result.Reverse();
            return result;
        }

        /// <summary>Node còn lại của connection khi biết 1 đầu.</summary>
        public string GetOtherEnd(string knownId) =>
            knownId == fromId ? toId : fromId;
    }
}
