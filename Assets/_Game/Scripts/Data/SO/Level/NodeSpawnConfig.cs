using UnityEngine;
using System;
using System.Collections.Generic;
using HeroTower.Entities;
using Sirenix.OdinInspector;

namespace HeroTower.Level
{
    [Serializable]
    public class NodeSpawnConfig
    {
        [HorizontalGroup("Row", Width = 120), LabelWidth(50)]
        [ValueDropdown("GetNodeIds")]
        public string nodeId;

        [HorizontalGroup("Row"), LabelWidth(70)]
        public bool faceRight = true;

        // ─── Warnings ────────────────────────────────────────────────────────────

        [InfoBox("Node này có nhiều hơn 1 loại Entity khác nhau!", InfoMessageType.Warning,
            VisibleIf = nameof(HasMixedTypes))]
        [InfoBox("Chỉ Enemy mới được có số lượng > 1!", InfoMessageType.Warning,
            VisibleIf = nameof(HasMultiNonEnemy))]

        // ─── Entities ────────────────────────────────────────────────────────────

        [ListDrawerSettings(ShowIndexLabels = true, DraggableItems = true, NumberOfItemsPerPage = 3)]
        [ValidateInput(nameof(ValidateEntityCount), "Tối đa 3 entity per node!")]
        public List<EntityEntry> entities = new();

        // ─── Offsets ─────────────────────────────────────────────────────────────

        [Tooltip("Offset vị trí từng entity so với tâm node.\nNên khớp số phần tử với entities.")]
        public List<Vector2> offsets = new() { Vector2.zero };

        // ─── TotalPower Display ──────────────────────────────────────────────────

        [ShowInInspector, ReadOnly, LabelText("Total Power")]
        [Tooltip("Tổng power của tất cả entity trong node này.")]
        private int TotalPower
        {
            get
            {
                int total = 0;
                if (entities == null) return 0;
                foreach (var e in entities)
                    total += e?.GetEffectivePower() ?? 0;
                return total;
            }
        }

        // ─── Helpers ─────────────────────────────────────────────────────────────

        public int GetEffectivePower() => TotalPower;

        // ─── Validation Helpers ──────────────────────────────────────────────────

        private bool ValidateEntityCount(List<EntityEntry> list) =>
            list == null || list.Count <= 3;

        private bool HasMixedTypes()
        {
            if (entities == null || entities.Count <= 1) return false;
            var firstType = entities[0]?.data?.GetType();
            return entities.Exists(e => e?.data != null && e.data.GetType() != firstType);
        }

        private bool HasMultiNonEnemy()
        {
            if (entities == null || entities.Count <= 1) return false;
            return entities.Exists(e =>
                e?.data != null && e.data is not EnemyDataSO);
        }
        
#if UNITY_EDITOR
        public static HeroTower.Map.MapGraphSO EditorMapGraph;

        private System.Collections.Generic.IEnumerable<string> GetNodeIds()
        {
            if (EditorMapGraph == null)
            {
                if (!string.IsNullOrEmpty(nodeId)) yield return nodeId;
                yield break;
            }
            foreach (var n in EditorMapGraph.Nodes)
                yield return n.id;
        }
#endif
    }
}