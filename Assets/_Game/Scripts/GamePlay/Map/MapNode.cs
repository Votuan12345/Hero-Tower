using System.Collections.Generic;
using System.Linq;
using HeroTower.Entities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Map
{
    public class MapNode : MonoBehaviour
    {
        [BoxGroup("Config")][SerializeField] private string nodeId;
        [BoxGroup("Config")][SerializeField] private float clusterStep = 1f;
        [BoxGroup("Config")][SerializeField] private PowerDisplay powerDisplay;

        // ─── Runtime State ───────────────────────────────────────────────────────
        private readonly List<IMapEntity> _entities = new();
        private List<MapNode> _neighbors = new();
        private readonly List<BaseEntity> baseEntities = new();
        private Collider2D _collider2D;
        private CircleCollider2D _circleCollider;
        private bool _initialColliderEnabled;
        private const int SortingBaseOrder = 3000;
        private const int SortingYMultiplier = 100;
        private const int SortingEntityStep = 1;
        private const int SortingPlayerOffset = 10;
        private const float MaxColliderRadius = 10f;

        [ShowInInspector, ReadOnly]
        public bool IsVisited { get; private set; }

        public void MarkVisited() => IsVisited = true;
        public void ResetVisited() => IsVisited = false;

        public bool CanVisit => !IsVisited || HasGateTeleport();
        // ─── Public API ──────────────────────────────────────────────────────────

        public string NodeId => nodeId;
        public float ClusterStep => clusterStep;
        [ShowInInspector, ReadOnly] public IReadOnlyList<MapNode> Neighbors => _neighbors;
        [ShowInInspector, ReadOnly] public IReadOnlyList<IMapEntity> Entities => _entities;
        public IReadOnlyList<BaseEntity> BaseEntities => baseEntities;

        /// <summary>A node is blocked if there are any entities on it (enemy, item, princess).</summary>
        public bool IsBlocked => _entities.Any(e => e.IsBlocked);

        public bool IsInteractable => _entities.Count > 0;
        public bool IsEnemies => _entities.All(e => e.EntityType is EntityType.Enemy or EntityType.Boss or EntityType.RangeEnemy);
        public bool IsBoss => _entities.Any(e => e.EntityType is EntityType.Boss);
        public int TotalPower => _entities.Sum(e => e.Power);
        public int BaseSortingOrder => SortingBaseOrder - Mathf.RoundToInt(transform.position.y * SortingYMultiplier);
        public Collider2D Collider => _collider2D;

        public bool IsHardBlocked => IsFogged || _entities.Any(e => e.IsHardBlocking);

        private readonly HashSet<FogArea> _blockingFogAreas = new();

        public IReadOnlyCollection<FogArea> BlockingFogAreas => _blockingFogAreas;
        public bool IsFogged => _blockingFogAreas.Count > 0;

        public void AddFogBlocker(FogArea fog) { if (fog != null) _blockingFogAreas.Add(fog); }
        public void RemoveFogBlocker(FogArea fog) { if (fog != null) _blockingFogAreas.Remove(fog); }
        public bool HasNonSelectableEntity => _entities.Any(e => e.DisablesNodeSelection);

        [ShowInInspector, ReadOnly]
        private string FogDebugInfo => _blockingFogAreas.Count == 0
            ? "(none)"
            : string.Join(" | ", _blockingFogAreas.Select(f => $"[{string.Join(",", f.RequiredTriggerIds)}]"));


        private void Awake()
        {
            _collider2D = GetComponent<Collider2D>();
            _circleCollider = _collider2D as CircleCollider2D;
            _initialColliderEnabled = _collider2D == null || _collider2D.enabled;
        }

        public int GetEntitySortingOrder(BaseEntity entity, int index = 0)
        {
            if (entity == null)
                return BaseSortingOrder;

            return GetWorldSortingOrder(entity.transform.position, index);
        }

        public int GetPlayerSortingOrder(Vector3 playerPosition)
        {
            var playerBaseOrder = GetWorldSortingOrder(playerPosition);
            var playerOrder = playerBaseOrder;

            foreach (var entity in baseEntities)
            {
                if (entity == null) continue;

                if (entity.AlwaysBelowPlayer)
                {
                    playerOrder = Mathf.Max(playerOrder, entity.CurrentSortingOrder + SortingPlayerOffset);
                    continue;
                }

                var entityCenterY = entity.transform.position.y + entity.InteractionCenterOffsetY;
                if (Mathf.Abs(playerPosition.y - entityCenterY) <= entity.SortingOverlapRangeY)
                    playerOrder = Mathf.Max(playerOrder, entity.CurrentSortingOrder + SortingPlayerOffset);
            }

            return playerOrder;
        }

        public static int GetWorldSortingOrder(Vector3 worldPosition, int tieBreakOffset = 0)
        {
            const float xTieBreakMultiplier = 10f;

            var yOrder = -worldPosition.y * SortingYMultiplier;
            var xOrder = worldPosition.x * xTieBreakMultiplier;

            return SortingBaseOrder + Mathf.RoundToInt(yOrder + xOrder) + tieBreakOffset;
        }

        public float GetStopOffset()
        {
            if (!IsBlocked) return 0f;

            var baseOffset = _entities.Max(e => e.StopOffset);
            var bonus = Mathf.Max(0, _entities.Count - 1) * clusterStep;
            return baseOffset + bonus;
        }

        public bool HasGateTeleport()
        {
            foreach (var e in Entities)
            {
                if (e == null) return false;
                if (e.EntityType == EntityType.TeleportGate) return true;
            }

            return false;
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
            {
                _entities.Add(entity);
                baseEntities.Add(entity as BaseEntity);
            }

            RefreshSelectionCollider();
            RefreshPowerDisplay();
        }

        // Tính lại collider chọn node khi DisablesNodeSelection của entity đổi lúc runtime
        // (vd cửa thoát phase vừa mở → chạm được).
        public void RefreshSelectionCollider()
        {
            if (HasNonSelectableEntity)
                DisableCollider();
            else if (_entities.Count > 0)
                EnableCollider();

            RefreshColliderFit();
        }

        public void RemoveEntity(IMapEntity entity)
        {
            _entities.Remove(entity);
            baseEntities.Remove(entity as BaseEntity);

            if (_entities.Count == 0 || HasNonSelectableEntity)
                DisableCollider();
            else
            {
                EnableCollider();
                RefreshColliderFit();
            }

            RefreshPowerDisplay();
        }

        public void ClearEntities()
        {
            _entities.Clear();
            baseEntities.Clear();
            DisableCollider();
            RefreshPowerDisplay();
        }

        public void EnableCollider()
        {
            if (_collider2D != null && !_collider2D.enabled)
                _collider2D.enabled = true;
        }

        public void DisableCollider()
        {
            if (_collider2D != null && _collider2D.enabled)
                _collider2D.enabled = false;
        }

        private Vector2 GetEntityLocalCenter(BaseEntity entity)
        {
            var worldCenter = entity.transform.position + Vector3.up * entity.InteractionCenterOffsetY;
            return (Vector2)transform.InverseTransformPoint(worldCenter);
        }

        private void RefreshColliderFit()
        {
            if (_circleCollider == null || baseEntities.Count == 0)
                return;

            var centerLocal = Vector2.zero;
            var count = 0;

            foreach (var entity in baseEntities)
            {
                if (entity == null || entity.InteractionRadius <= 0f) continue;
                centerLocal += GetEntityLocalCenter(entity);
                count++;
            }

            if (count == 0) return;
            centerLocal /= count;

            var radius = 0f;
            foreach (var entity in baseEntities)
            {
                if (entity == null || entity.InteractionRadius <= 0f) continue;

                var entityLocal = GetEntityLocalCenter(entity);
                var reach = Vector2.Distance(centerLocal, entityLocal) + entity.InteractionRadius;
                if (reach > radius) radius = reach;
            }

            _circleCollider.offset = centerLocal;
            _circleCollider.radius = Mathf.Min(radius, MaxColliderRadius);
        }

        public void ResetRuntimeState()
        {
            ResetVisited();
            _entities.Clear();
            baseEntities.Clear();

            if (_collider2D == null)
                _collider2D = GetComponent<Collider2D>();

            if (_collider2D != null)
                _collider2D.enabled = _initialColliderEnabled;

            RefreshPowerDisplay();
        }

        public void SetActivePowerDisplay(bool active)
        {
            if (powerDisplay == null) return;

            if (powerDisplay != null && powerDisplay.gameObject.activeSelf != active)
            {
                if (active) powerDisplay.Show(TotalPower.ToString());
                else powerDisplay.Hide();
            }
        }

        public PowerDisplay PowerDisplay => powerDisplay;

        public void RefreshPowerDisplay() => ApplyPowerDisplay(baseEntities, powerDisplay);

        /// <summary>
        /// Dùng chung cho runtime và LevelPreviewEditorWindow để điểm hiển thị trong preview khớp với game.
        /// </summary>
        public static void ApplyPowerDisplay(IReadOnlyList<BaseEntity> entities, PowerDisplay nodeDisplay)
        {
            if (entities.Count == 0)
            {
                nodeDisplay?.Hide();
                return;
            }

            if (entities.Count == 1)
            {
                var one = entities[0];
                one.SetPowerTextVisible(true);
                one.RefreshPowerTextVisual();
                nodeDisplay?.Hide();
                return;
            }

            var isEnemies = entities.All(e => e.EntityType is EntityType.Enemy or EntityType.Boss or EntityType.RangeEnemy);
            if (isEnemies)
            {
                var powerTextOffsetY = 0f;
                foreach (var e in entities)
                {
                    e.SetPowerTextVisible(false);
                    powerTextOffsetY = Mathf.Max(powerTextOffsetY, e.GetDisplayHeight());
                }

                var pos = Vector3.up * Mathf.Max(0.1f, powerTextOffsetY);
                nodeDisplay?.Show(entities.Sum(e => e.Power).ToString(), pos);
            }
            else
            {
                foreach (var e in entities)
                {
                    e.SetPowerTextVisible(true);
                    e.RefreshPowerTextVisual();
                }

                nodeDisplay?.Hide();
            }

            // Set Bg power display
            var isRedBg = entities.Any(e => e is EnemyEntity or TrapEntity);
            if (isRedBg) nodeDisplay?.SetSpriteRed();
            else nodeDisplay?.SetSpriteBlue();
        }

        public bool HasEntityOfType(EntityType type) =>
            _entities.Any(e => e.EntityType == type);

        public bool HasAlwaysBelowPlayerEntity() =>
            baseEntities.Any(e => e.AlwaysBelowPlayer);

        public float GetAlwaysBelowPlayerCrossoverRadius()
        {
            var radius = 0f;
            foreach (var entity in baseEntities)
            {
                if (entity == null || !entity.AlwaysBelowPlayer) continue;
                radius = Mathf.Max(radius, entity.SortingCrossoverRadius);
            }
            return radius;
        }

        public bool HasCombatEntity()
        {
            if (Entities == null)
                return false;

            foreach (var entity in Entities)
            {
                if (entity.EntityType is EntityType.Enemy or EntityType.Boss or EntityType.RangeEnemy)
                    return true;
            }

            return false;
        }
        // ─── Editor ──────────────────────────────────────────────────────────────

#if UNITY_EDITOR
        [BoxGroup("Config")]
        [Button("Generate ID from Name")]
        public void GenerateIdFromName()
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
            UnityEditor.Handles.Label(transform.position + Vector3.up * 0.35f, nodeId);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 1f, 0f, 0.4f);
            Gizmos.DrawSphere(transform.position, 0.22f);
        }

        [Button]
        public void FindPowerDisplay()
        {
            powerDisplay = GetComponentInChildren<PowerDisplay>(true);
            if (powerDisplay == null) return;

            powerDisplay.gameObject.SetActive(false);
            UnityEditor.EditorUtility.SetDirty(powerDisplay);
        }

        public bool HasPowerDisplay() => powerDisplay != null || GetComponentInChildren<PowerDisplay>(true) != null;

        public void AssignPowerDisplay(PowerDisplay display)
        {
            powerDisplay = display;
            if (powerDisplay != null)
                powerDisplay.gameObject.SetActive(false);

            UnityEditor.EditorUtility.SetDirty(this);
            if (powerDisplay != null)
                UnityEditor.EditorUtility.SetDirty(powerDisplay);
        }
#endif
    }
}
