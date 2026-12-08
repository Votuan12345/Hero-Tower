using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.Player
{
    // Path: đường từ chỗ đứng bắn tới node mục tiêu (null = không đứng ở điểm bắn).
    // StopDistance: khoảng đứng cận chiến của node (MapNode.GetStopOffset).
    public readonly struct AttackApproach
    {
        public readonly IReadOnlyList<Vector3> Path;
        public readonly float StopDistance;

        public AttackApproach(IReadOnlyList<Vector3> path, float stopDistance)
        {
            Path = path;
            StopDistance = stopDistance;
        }
    }
}
