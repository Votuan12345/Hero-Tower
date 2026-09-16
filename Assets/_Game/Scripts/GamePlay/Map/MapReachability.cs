using System.Collections.Generic;

namespace HeroTower.Map
{
    public sealed class MapReachabilityResult
    {
        private readonly Dictionary<MapNode, int> _distanceByNode;
        private readonly Dictionary<MapNode, MapNode> _parentByNode;

        internal MapReachabilityResult(
            MapNode startNode,
            Dictionary<MapNode, int> distanceByNode,
            Dictionary<MapNode, MapNode> parentByNode)
        {
            StartNode = startNode;
            _distanceByNode = distanceByNode;
            _parentByNode = parentByNode;
        }

        public MapNode StartNode { get; }
        public IReadOnlyDictionary<MapNode, int> DistanceByNode => _distanceByNode;

        public bool CanReach(MapNode node)
        {
            return node != null && _distanceByNode.ContainsKey(node);
        }

        public bool TryGetDistance(MapNode node, out int distance)
        {
            if (node != null && _distanceByNode.TryGetValue(node, out distance))
                return true;

            distance = int.MaxValue;
            return false;
        }

        public bool TryGetPathLength(MapNode node, out int pathLength)
        {
            if (TryGetDistance(node, out var distance))
            {
                pathLength = distance + 1;
                return true;
            }

            pathLength = int.MaxValue;
            return false;
        }

        public List<MapNode> BuildPathTo(MapNode targetNode)
        {
            if (!CanReach(targetNode))
                return null;

            var path = new List<MapNode>();
            var current = targetNode;

            while (current != null)
            {
                path.Add(current);
                _parentByNode.TryGetValue(current, out current);
            }

            path.Reverse();
            return path;
        }
    }

    public static class MapReachability
    {
        public static MapReachabilityResult Build(MapNode startNode, MapController mapController)
        {
            var reachableDistanceByNode = new Dictionary<MapNode, int>();
            var traversalDistanceByNode = new Dictionary<MapNode, int>();
            var parentByNode = new Dictionary<MapNode, MapNode>();

            if (startNode == null || mapController == null)
                return new MapReachabilityResult(startNode, reachableDistanceByNode, parentByNode);

            var queue = new Queue<MapNode>();
            queue.Enqueue(startNode);
            traversalDistanceByNode[startNode] = 0;
            reachableDistanceByNode[startNode] = 0;
            parentByNode[startNode] = null;

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                var nextDistance = traversalDistanceByNode[current] + 1;

                foreach (var neighbor in mapController.GetNeighbors(current))
                {
                    if (neighbor == null || traversalDistanceByNode.ContainsKey(neighbor))
                        continue;

                    traversalDistanceByNode[neighbor] = nextDistance;
                    parentByNode[neighbor] = current;

                    if (neighbor.CanVisit && !neighbor.IsHardBlocked)
                        reachableDistanceByNode[neighbor] = nextDistance;

                    if (!neighbor.IsBlocked)
                        queue.Enqueue(neighbor);
                }
            }

            return new MapReachabilityResult(startNode, reachableDistanceByNode, parentByNode);
        }
    }
}
