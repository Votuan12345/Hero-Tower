using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using HeroTower.Entities;
using Sirenix.OdinInspector;
using UnityEngine.AddressableAssets;
using UnityEngine.Serialization;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
#endif

namespace HeroTower.Map
{
    [CreateAssetMenu(fileName = "MapGraph_Layout_XX", menuName = "HeroTower/Map/Map Graph")]
    public class MapGraphSO : ScriptableObject
    {
        [Header("Prefab")]
        [SerializeField] private AssetReferenceGameObject mapPrefabReference;
#if UNITY_EDITOR
        [FormerlySerializedAs("mapPrefab")]
        [SerializeField] private MapController mapPrefabEditor;
#endif

        [SerializeField] private List<MapNodeData>       nodes       = new();
        [SerializeField] private List<MapConnectionData> connections = new();

        [Header("Enemy Pool")]
        [SerializeField] private List<EnemyDataSO> enemyPool = new();

        [Header("Camera Pan Bounds")]
        [SerializeField] private bool usePanBounds;
        [SerializeField] private Rect panBounds = new(-5f, -5f, 10f, 10f);

        public IReadOnlyList<EnemyDataSO> EnemyPool => enemyPool;
        public IReadOnlyList<MapNodeData>       Nodes       => nodes;
        public IReadOnlyList<MapConnectionData> Connections => connections;
        public bool UsePanBounds => usePanBounds;
        public Rect PanBounds => panBounds;
        public AssetReferenceGameObject MapPrefabReference => mapPrefabReference;

#if UNITY_EDITOR
        public MapController MapPrefabEditor => mapPrefabEditor;

        [Button("Copy Editor Prefab To Addressable Ref"), BoxGroup("Prefab")]
        private void CopyEditorPrefabToAddressableRef()
        {
            if (mapPrefabEditor == null)
            {
                Debug.LogWarning($"[MapGraphSO] '{name}' has no editor map prefab to copy.", this);
                return;
            }

            var prefab = mapPrefabEditor.gameObject;
            var path = AssetDatabase.GetAssetPath(prefab);
            var guid = AssetDatabase.AssetPathToGUID(path);

            if (string.IsNullOrEmpty(guid))
            {
                Debug.LogError($"[MapGraphSO] Cannot find asset GUID for prefab '{prefab.name}'.", this);
                return;
            }

            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                Debug.LogError("[MapGraphSO] AddressableAssetSettings not found.", this);
                return;
            }

            var group = settings.DefaultGroup;
            if (group == null)
            {
                Debug.LogError("[MapGraphSO] Addressables Default Group not found.", this);
                return;
            }

            var entry = settings.FindAssetEntry(guid) ??
                        settings.CreateOrMoveEntry(guid, group, readOnly: false, postEvent: false);

            if (entry == null)
            {
                Debug.LogError($"[MapGraphSO] Failed to create addressable entry for '{prefab.name}'.", this);
                return;
            }

            entry.address = prefab.name;
            mapPrefabReference = new AssetReferenceGameObject(guid);

            EditorUtility.SetDirty(this);
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, entry, true);
            AssetDatabase.SaveAssets();

            Debug.Log($"[MapGraphSO] Copied '{prefab.name}' to MapPrefabReference.", this);
        }
#endif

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
        
        public List<Vector3> GetWaypoints(string fromId, string toId)
        {
            var conn = GetConnectionData(fromId, toId);
            return conn?.GetWaypointsFrom(fromId) ?? new List<Vector3>();
        }

        // ─── Node Mutations (Editor Only) ────────────────────────────────────────
        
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
            
            connections.RemoveAll(c => c.fromId == id || c.toId == id);
        }

        // ─── Connection Mutations (Editor Only) ──────────────────────────────────
        
        public void AddConnection(string fromId, string toId)
        {
            if (fromId == toId) return;

            var from = GetNodeData(fromId);
            var to   = GetNodeData(toId);
            if (from == null || to == null) return;

            // Update topology
            if (!from.neighborIds.Contains(toId)) from.neighborIds.Add(toId);
            if (!to.neighborIds.Contains(fromId)) to.neighborIds.Add(fromId);
            
            if (GetConnectionData(fromId, toId) == null)
            {
                connections.Add(new MapConnectionData
                {
                    fromId = fromId,
                    toId   = toId
                });
            }
        }
        
        public void RemoveConnection(string fromId, string toId)
        {
            GetNodeData(fromId)?.neighborIds.Remove(toId);
            GetNodeData(toId)?.neighborIds.Remove(fromId);
            connections.RemoveAll(c => c.Connects(fromId, toId));
        }
        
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
        
        public void ClearWaypoints(string fromId, string toId)
        {
            var conn = GetConnectionData(fromId, toId);
            if (conn != null) conn.waypoints.Clear();
        }

#if UNITY_EDITOR
        public void SetUsePanBounds(bool enabled)
        {
            usePanBounds = enabled;
        }

        public void SetPanBounds(Rect bounds)
        {
            panBounds = NormalizeRect(bounds);
        }

        private static Rect NormalizeRect(Rect rect)
        {
            if (rect.width < 0f)
            {
                rect.x += rect.width;
                rect.width = -rect.width;
            }

            if (rect.height < 0f)
            {
                rect.y += rect.height;
                rect.height = -rect.height;
            }

            return rect;
        }
#endif
    }
}
