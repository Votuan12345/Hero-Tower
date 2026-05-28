using System.Collections.Generic;
using System.Linq;
using HeroTower.Entities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Map
{
    public class MapNode : MonoBehaviour
    {
        [BoxGroup("Config")]
        [SerializeField] private string nodeId;
        [BoxGroup("Config")]
        [SerializeField] private float clusterStep = 0.3f;
    
        // ─── Runtime State ───────────────────────────────────────────────────────
        private readonly List<IMapEntity> _entities = new();
        private List<MapNode> _neighbors = new();
        
        public bool IsVisited { get; private set; }

        public void MarkVisited() => IsVisited = true;
        public void ResetVisited() => IsVisited = false;
        
        // ─── Public API ──────────────────────────────────────────────────────────

        public string NodeId => nodeId;
        public float ClusterStep => clusterStep;
        [ShowInInspector, ReadOnly] public IReadOnlyList<MapNode> Neighbors  => _neighbors;
        [ShowInInspector, ReadOnly] public IReadOnlyList<IMapEntity> Entities => _entities;

        /// <summary>A node is blocked if there are any entities on it (enemy, item, princess).</summary>
        public bool IsBlocked => _entities.Any(e => e.IsBlocked);
        public bool IsInteractable => _entities.Count > 0;
        
        public int TotalPower => _entities.Sum(e => e.Power);

        public float GetStopOffset()
        {
            if (!IsBlocked) return 0f;

            var baseOffset = _entities.Max(e => e.StopOffset);
            var bonus = Mathf.Max(0, _entities.Count - 1) * clusterStep;
            return baseOffset + bonus;
        }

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
        
        public bool HasCombatEntity()
        {
            if (Entities == null)
                return false;

            foreach (var entity in Entities)
            {
                if (entity.EntityType is EntityType.Enemy or EntityType.Boss)
                    return true;
            }

            return false;
        }
        // ─── Editor ──────────────────────────────────────────────────────────────

#if UNITY_EDITOR
        [BoxGroup("Config")]
        [Button("Generate ID from Name")]
        private void GenerateIdFromName()
        {
            nodeId = gameObject.name.Replace(" ", "_");
            UnityEditor.EditorUtility.SetDirty(this);
        }

        [Button("Get Total Power")]
        private void GetTotalPower()
        {
            Debug.Log("TotalPower: " + TotalPower);
        }
        
        private void OnDrawGizmos()
        {
            Gizmos.color = (Application.isPlaying && IsBlocked) ? Color.red : Color.cyan;
            Gizmos.DrawSphere(transform.position, 0.5f);
            
            UnityEditor.Handles.color = Color.white;
            //UnityEditor.Handles.Label(transform.position + Vector3.up * 0.35f, nodeId);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 1f, 0f, 0.4f);
            Gizmos.DrawSphere(transform.position, 0.22f);
        }
#endif
    }
}
