using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Map
{
    public class MapNode : MonoBehaviour
    {
        [BoxGroup("Config")]
        [SerializeField] private string nodeId;

        // ─── Runtime State ───────────────────────────────────────────────────────
        private readonly List<IMapEntity> _entities = new();
        private List<MapNode> _neighbors = new();

        // ─── Public API ──────────────────────────────────────────────────────────

        public string NodeId => nodeId;
        public IReadOnlyList<MapNode> Neighbors  => _neighbors;
        public IReadOnlyList<IMapEntity> Entities => _entities;

        /// <summary>A node is blocked if there are any entities on it (enemy, item, princess).</summary>
        public bool IsBlocked => _entities.Count > 0;
        
        public int TotalPower => _entities.Sum(e => e.Power);

        // ─── Initialization  ──────────────────────────────

        public void SetupNeighbors(List<MapNode> neighbors)
        {
            _neighbors = neighbors;
        }

        // ─── Entity Management ───────────────────────────────────────────────────

        public void AddEntity(IMapEntity entity)
        {
            if (!_entities.Contains(entity))
                _entities.Add(entity);
        }

        public void RemoveEntity(IMapEntity entity)
        {
            _entities.Remove(entity);
        }

        public void ClearEntities() => _entities.Clear();

        public bool HasEntityOfType(EntityType type) =>
            _entities.Any(e => e.EntityType == type);

        // ─── Editor ──────────────────────────────────────────────────────────────

#if UNITY_EDITOR
        [BoxGroup("Config")]
        [Button("Generate ID from Name")]
        private void GenerateIdFromName()
        {
            nodeId = gameObject.name.Replace(" ", "_");
            UnityEditor.EditorUtility.SetDirty(this);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = (Application.isPlaying && IsBlocked) ? Color.red : Color.cyan;
            Gizmos.DrawSphere(transform.position, 0.12f);
            
            UnityEditor.Handles.color = Color.white;
            UnityEditor.Handles.Label(transform.position + Vector3.up * 0.35f, nodeId);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 1f, 0f, 0.4f);
            Gizmos.DrawSphere(transform.position, 0.22f);
        }
#endif
    }
}
