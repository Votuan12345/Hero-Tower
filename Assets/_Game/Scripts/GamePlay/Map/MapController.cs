using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using HeroTower.Entities;
using HeroTower.Relic;

namespace HeroTower.Map
{
    public class MapController : MonoBehaviour
    {
        [SerializeField] private List<MapNode> allNodes = new();
        [SerializeField] private List<FogArea> fogAreas = new();

#if UNITY_EDITOR
        [BoxGroup("Editor Tools")]
        [SerializeField, AssetsOnly] private PowerDisplay powerDisplayPrefab;
#endif

        private readonly Dictionary<string, MapNode> _nodeMap = new();
        private readonly MapContentTracker _contentTracker = new();
        private MapGraphSO graphData;

        public MapContentTracker ContentTracker => _contentTracker;
        public IEnumerable<FogArea> GetAllFogAreas() => fogAreas;
        public static MapController Current { get; private set; }

        private void OnEnable()
        {
            if (Current != null && Current != this)
            {
                GameLogger.LogWarning("[MapController] Duplicate MapController detected. Destroying duplicate.");
                return;
            }

            Current = this;
        }

        private void OnDisable()
        {
            if (Current == this)
                Current = null;
        }

        public void Initialize(MapGraphSO graphData)
        {
            this.graphData = graphData;
            _contentTracker.Clear();

            if (graphData == null)
            {
                GameLogger.LogError("[MapController] MapGraphSO is not assigned!");
                return;
            }

            _nodeMap.Clear();

            if (allNodes.Count == 0)
            {
                allNodes.Clear();
                allNodes = GetComponentsInChildren<MapNode>().ToList();
            }

            foreach (var node in allNodes)
            {
                if (string.IsNullOrEmpty(node.NodeId))
                {
                    GameLogger.LogWarning($"[MapController] Node '{node.name}' thieu NodeId, bo qua.");
                    continue;
                }

                if (_nodeMap.ContainsKey(node.NodeId))
                {
                    GameLogger.LogWarning(
                        $"[MapController] Duplicate NodeId '{node.NodeId}' tren '{node.name}', bo qua.");
                    continue;
                }

                _nodeMap[node.NodeId] = node;
            }

            foreach (var nodeData in graphData.Nodes)
            {
                if (!_nodeMap.TryGetValue(nodeData.id, out var node))
                {
                    GameLogger.LogWarning(
                        $"[MapController] NodeId '{nodeData.id}' co trong SO nhung khong tim thay trong prefab.");
                    continue;
                }

                var neighbors = new List<MapNode>();
                foreach (var neighborId in nodeData.neighborIds)
                {
                    if (_nodeMap.TryGetValue(neighborId, out var neighbor))
                        neighbors.Add(neighbor);
                    else
                        GameLogger.LogWarning(
                            $"[MapController] Neighbor '{neighborId}' cua node '{nodeData.id}' khong tim thay.");
                }

                node.SetupNeighbors(neighbors);
            }

            GameLogger.Log($"[MapController] Initialized {_nodeMap.Count} nodes.");
        }

        public List<MapNode> FindPath(MapNode from, MapNode to)
        {
            if (from == null || to == null) return null;
            if (from == to) return new List<MapNode> { from };

            var visited = new HashSet<MapNode> { from };
            var queue = new Queue<MapNode>();
            var parent = new Dictionary<MapNode, MapNode> { [from] = null };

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
                    {
                        if (!neighbor.CanVisit) continue;
                        if (neighbor.IsHardBlocked) continue;
                        return ReconstructPath(parent, to);
                    }

                    if (!neighbor.IsBlocked)
                        queue.Enqueue(neighbor);
                }
            }

            return null;
        }

        public IReadOnlyList<MapNode> GetNeighbors(MapNode mapNode)
        {
            if (mapNode == null) return System.Array.Empty<MapNode>();
            return mapNode.Neighbors;
        }

        public bool HasValidPath(MapNode from, MapNode to) => FindPath(from, to) != null;

        private static List<MapNode> ReconstructPath(Dictionary<MapNode, MapNode> parent, MapNode to)
        {
            var path = new List<MapNode>();
            var current = to;
            while (current != null)
            {
                path.Add(current);
                parent.TryGetValue(current, out current);
            }

            path.Reverse();
            return path;
        }

        public List<Vector3> GetWaypoints(MapNode from, MapNode to)
        {
            if (from == null || to == null) return new List<Vector3>();
            return graphData.GetWaypoints(from.NodeId, to.NodeId);
        }

        public Vector3[] GetFullMovePath(List<MapNode> nodePath)
        {
            if (nodePath == null || nodePath.Count == 0) return System.Array.Empty<Vector3>();
            if (nodePath.Count == 1) return new[] { nodePath[0].transform.position };

            var points = new List<Vector3>();

            for (int i = 0; i < nodePath.Count - 1; i++)
            {
                var waypoints = GetWaypoints(nodePath[i], nodePath[i + 1]);
                points.AddRange(waypoints);
                points.Add(nodePath[i + 1].transform.position);
            }

            return points.ToArray();
        }

        public void RegisterEntity(MapNode node, IMapEntity entity)
        {
            if (node == null || entity == null) return;
            node.AddEntity(entity);
            entity.OccupiedNode = node;
            _contentTracker.Register(entity, RelicMechanicClassifier.Classify(entity));
        }

        public void UnregisterEntity(IMapEntity entity)
        {
            _contentTracker.Unregister(entity);
            if (entity?.OccupiedNode == null) return;
            entity.OccupiedNode.RemoveEntity(entity);
            entity.OccupiedNode = null;
        }

        public MapNode GetNodeById(string id)
        {
            _nodeMap.TryGetValue(id, out var node);
            return node;
        }

        public bool TryGetNode(string id, out MapNode node) =>
            _nodeMap.TryGetValue(id, out node);

        public IEnumerable<MapNode> GetAllNodes() => allNodes;

        public void ResetRuntimeState()
        {
            foreach (var node in allNodes)
                node?.ResetRuntimeState();

            foreach (var fog in fogAreas)
                fog?.ResetRuntimeState();
        }

#if UNITY_EDITOR
        [Button("Find All Nodes")]
        private void FindAllNodes()
        {
            allNodes.Clear();
            allNodes = GetComponentsInChildren<MapNode>(true).ToList();

            int i = 1;
            foreach (var node in allNodes)
            {
                node.FindPowerDisplay();
                node.gameObject.name = $"Node_{i++}";
                node.GenerateIdFromName();
                UnityEditor.EditorUtility.SetDirty(node);
            }

            GameLogger.Log("[MapController] Find All Nodes");
        }

        [BoxGroup("Editor Tools")]
        [Button("Ensure Node Power Displays")]
        private void EnsureNodePowerDisplays()
        {
            if (powerDisplayPrefab == null)
            {
                UnityEditor.EditorUtility.DisplayDialog(
                    "Missing Power Display Prefab",
                    "Assign a PowerDisplay prefab from Project assets first.",
                    "OK");
                return;
            }

            allNodes = GetComponentsInChildren<MapNode>(true).ToList();

            var createdCount = 0;
            var deletedCount = 0;
            var skippedCount = 0;

            UnityEditor.Undo.IncrementCurrentGroup();
            var undoGroup = UnityEditor.Undo.GetCurrentGroup();
            UnityEditor.Undo.SetCurrentGroupName("Recreate node power displays");

            foreach (var node in allNodes)
            {
                if (node == null) continue;

                // Lấy toàn bộ PowerDisplay đang nằm trong node này.
                // Filter thêm để tránh xóa nhầm PowerDisplay của node con nếu sau này có nested node.
                var existingDisplays = node
                    .GetComponentsInChildren<PowerDisplay>(true)
                    .Where(display => display != null && display.GetComponentInParent<MapNode>(true) == node)
                    .ToArray();

                foreach (var display in existingDisplays)
                {
                    if (display == null) continue;

                    // Tránh trường hợp PowerDisplay nằm trực tiếp trên chính GameObject node,
                    // vì DestroyObjectImmediate(display.gameObject) sẽ xóa luôn node.
                    if (display.gameObject == node.gameObject)
                    {
                        UnityEditor.Undo.DestroyObjectImmediate(display);
                        deletedCount++;
                        continue;
                    }

                    UnityEditor.Undo.DestroyObjectImmediate(display.gameObject);
                    deletedCount++;
                }

                var instanceGo = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(
                    powerDisplayPrefab.gameObject,
                    node.transform);

                var instance = instanceGo != null ? instanceGo.GetComponent<PowerDisplay>() : null;

                if (instance == null)
                {
                    GameLogger.LogWarning($"[MapController] Cannot instantiate PowerDisplay for node {node.name}.");
                    skippedCount++;
                    continue;
                }

                instance.name = powerDisplayPrefab.name;
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;

                UnityEditor.Undo.RegisterCreatedObjectUndo(instance.gameObject, "Create node power display");

                node.AssignPowerDisplay(instance);

                UnityEditor.EditorUtility.SetDirty(node);
                UnityEditor.EditorUtility.SetDirty(instance);

                createdCount++;
            }

            UnityEditor.Undo.CollapseUndoOperations(undoGroup);

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);

            Debug.Log(
                $"[MapController] PowerDisplay recreate done. Deleted={deletedCount}, Created={createdCount}, Skipped={skippedCount}.");
        }

        [Button]
        private void FindBlockMapOrderSorting()
        {
            var renders = GetComponentsInChildren<SpriteRenderer>();

            Dictionary<string, HashSet<int>> blockMapOrder = new Dictionary<string, HashSet<int>>();
            
            foreach (var render in renders)
            {
                if (render.sprite == null) continue;
                if (render.transform.parent.name == "Power") continue;

                if (blockMapOrder.ContainsKey(render.sortingLayerName))
                {
                    var hashSet = new HashSet<int>(blockMapOrder[render.sortingLayerName]);

                    if (!hashSet.Add(render.sortingOrder))
                    {
                        Debug.Log("Duplicate sorting order in " + render.gameObject.name);
                    }
                    
                    blockMapOrder[render.sortingLayerName] = hashSet;
                }
                else blockMapOrder[render.sortingLayerName] = new HashSet<int>(render.sortingOrder);
            }
        }

        [Button]
        private void SetOrderInLayerLampVFX()
        {
            var list = GetComponentsInChildren<ParticleSystemRenderer>();

            foreach (var particleSystemRenderer in list)
            {
                if (particleSystemRenderer.sortingLayerName == GameConst.VFXSortingLayer && particleSystemRenderer.transform.parent.name.Contains("Terrain")
                    && particleSystemRenderer.transform.parent != this.transform)
                {
                    var renderer = particleSystemRenderer.transform.parent.GetComponent<SpriteRenderer>();
                    
                    if (renderer != null)
                    {
                        particleSystemRenderer.sortingLayerName = renderer.sortingLayerName;
                        particleSystemRenderer.sortingOrder = renderer.sortingOrder + 1;
                        
                        var render2 = particleSystemRenderer.GetComponentsInChildren<ParticleSystemRenderer>();
                        foreach (var particleSystemRenderer2 in render2)
                        {
                            if(particleSystemRenderer2 == particleSystemRenderer) continue;
                            
                            particleSystemRenderer2.sortingLayerName = renderer.sortingLayerName;
                            particleSystemRenderer2.sortingOrder = renderer.sortingOrder + 1;
                        }
                    }
                }
            }
        }

        [Button]
        private void FindFogArea()
        {
            fogAreas.Clear();
            fogAreas = GetComponentsInChildren<FogArea>(true).ToList();
        }
#endif
    }
}
