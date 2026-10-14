using HeroTower.Core;
using HeroTower.Entities;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Player;
using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;

namespace HeroTower.UI
{
    public class OffscreenIndicatorController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        private PlayerController player;

        [SerializeField] private UnityEngine.Camera worldCamera;
        [SerializeField] private Canvas canvas;
        [SerializeField] private RectTransform indicatorRoot;
        [SerializeField] private OffscreenIndicatorItem indicatorPrefab;

        [Header("Rules")][SerializeField] private bool showVerticalIndicators = false;
        [SerializeField] private float refreshInterval = 0.15f;

        [Header("Screen Clamp")]
        [SerializeField] private float horizontalScreenPadding = 64f;
        [SerializeField] private float topScreenPadding = 300f;
        [SerializeField] private float bottomScreenPadding = 650f;

        [SerializeField] private float visibleViewportPadding = 0.04f;

        [SerializeField] private RectTransform topBoundaryRect;   
        [SerializeField] private RectTransform bottomBoundaryRect; 
        [SerializeField] private float boundaryExtraPadding = 16f;

        [Header("Enemy")]
        [SerializeField] private bool showEnemyIndicators = true;
        [ShowIf(nameof(showEnemyIndicators))]
        [SerializeField] private Sprite fallbackIcon;

        [Header("Teleport Gate")]
        [SerializeField] private bool showTeleportIndicators = true;
        [ShowIf(nameof(showTeleportIndicators))]
        [SerializeField] private Sprite teleportIcon;

        [Header("End Point")]
        [SerializeField] private bool showEndPointIndicators = true;
        [ShowIf(nameof(showEndPointIndicators))]
        [SerializeField] private Sprite endRoomIcon;
        [ShowIf(nameof(showEndPointIndicators))]
        [SerializeField] private Sprite bossIcon;
        [ShowIf(nameof(showEndPointIndicators))]
        [SerializeField] private Sprite princessIcon;

        private const int DirectionCount = 4;
        private readonly List<IndicatorTarget> _targets = new();
        private readonly List<OffscreenIndicatorItem> _items = new();
        private readonly IndicatorTarget[] _directionTargets = new IndicatorTarget[DirectionCount];
        private readonly bool[] _hasDirectionTarget = new bool[DirectionCount];
        private float _nextRefreshTime;

        private readonly List<CachedEnemyTarget> _enemyCache = new();
        private readonly List<CachedEnemyTarget> _reachableCache = new();

        private readonly List<TeleportGateEntity> _teleportCache = new();
        private readonly List<OffscreenIndicatorItem> _teleportItems = new();
        private readonly List<TeleportIndicatorTarget> _teleportTargets = new();

        private readonly TeleportIndicatorTarget[] _teleportDirectionTargets =
            new TeleportIndicatorTarget[DirectionCount];

        private readonly bool[] _hasTeleportDirectionTarget = new bool[DirectionCount];

        private bool _teleportCacheDirty = true;
        private bool _enemyCacheDirty = true;
        private bool _reachableCacheDirty = true;
        private MapNode _lastPlayerNode;
        private MapController _lastMap;

        private EndPointIndicatorTarget _endPointTarget;
        private bool _hasEndPointTarget;
        private bool _endPointCacheDirty = true;
        private OffscreenIndicatorItem _endPointItem;

        private float _topBoundaryScreenY;
        private float _bottomBoundaryScreenY;
        private bool _hasTopBoundary;
        private bool _hasBottomBoundary;
        private bool _boundaryCacheDirty = true;
        private static readonly Vector3[] BoundaryCorners = new Vector3[4];

        private RectTransform Root => indicatorRoot != null ? indicatorRoot : transform as RectTransform;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            if (showEnemyIndicators || showTeleportIndicators || showEndPointIndicators)
            {
                EventBus<LevelStartedEvent>.Subscribe(OnLevelStarted);
                EventBus<PhaseStartedEvent>.Subscribe(OnPhaseStarted);
            }

            if (showEnemyIndicators)
            {
                EventBus<EnemyDefeatedEvent>.Subscribe(OnEnemyDefeated);
                EventBus<BossDefeatedEvent>.Subscribe(OnBossDefeated);
                MarkEnemyCacheDirty();
            }

            if (showTeleportIndicators)
                MarkTeleportCacheDirty();

            if (showEndPointIndicators)
                _endPointCacheDirty = true;
        }

        private void OnDisable()
        {
            if (showEnemyIndicators || showTeleportIndicators || showEndPointIndicators)
            {
                EventBus<LevelStartedEvent>.Unsubscribe(OnLevelStarted);
                EventBus<PhaseStartedEvent>.Unsubscribe(OnPhaseStarted);
            }

            if (showEnemyIndicators)
            {
                EventBus<EnemyDefeatedEvent>.Unsubscribe(OnEnemyDefeated);
                EventBus<BossDefeatedEvent>.Unsubscribe(OnBossDefeated);
            }

            ClearRuntimeCache();
        }

        private void OnPhaseStarted(PhaseStartedEvent evt) => OnLevelStarted(default);

        private void OnLevelStarted(LevelStartedEvent evt)
        {
            if (showEnemyIndicators) MarkEnemyCacheDirty();
            if (showTeleportIndicators) MarkTeleportCacheDirty();
            if (showEndPointIndicators) _endPointCacheDirty = true;

            _boundaryCacheDirty = true;
        }

        private void OnEnemyDefeated(EnemyDefeatedEvent evt) => MarkEnemyCacheDirty();
        private void OnBossDefeated(BossDefeatedEvent evt) => MarkEnemyCacheDirty();

        private void MarkEnemyCacheDirty()
        {
            _enemyCacheDirty = true;
            _reachableCacheDirty = true;
        }

        private void MarkTeleportCacheDirty() => _teleportCacheDirty = true;

        private void LateUpdate()
        {
            ResolveReferences();

            if (_lastMap != MapController.Current)
            {
                _lastMap = MapController.Current;
                if (showEnemyIndicators) MarkEnemyCacheDirty();
                if (showTeleportIndicators) MarkTeleportCacheDirty();
                if (showEndPointIndicators) _endPointCacheDirty = true;
            }

            if (showEnemyIndicators)
            {
                var currentNode = player != null ? player.CurrentNode : null;
                if (_lastPlayerNode != currentNode)
                {
                    _lastPlayerNode = currentNode;
                    _reachableCacheDirty = true;
                }

                if (_enemyCacheDirty)
                    RebuildEnemyCache();

                if (_reachableCacheDirty)
                    RebuildReachableCache();
            }

            if (showTeleportIndicators && _teleportCacheDirty)
                RebuildTeleportCache();

            if (showEndPointIndicators && _endPointCacheDirty)
                RebuildEndPointCache();

            if (_boundaryCacheDirty)
                RebuildBoundaryCache();

            if (Time.time >= _nextRefreshTime)
            {
                if (showEnemyIndicators) RefreshTargets();
                if (showTeleportIndicators) RefreshTeleportTargets();
                _nextRefreshTime = Time.time + Mathf.Max(0.02f, refreshInterval);
            }

            if (showEnemyIndicators) UpdateIndicators();
            if (showTeleportIndicators) UpdateTeleportIndicators();
            if (showEndPointIndicators) UpdateEndPointIndicator();
        }

        public void RefreshTargets()
        {
            ResolveReferences();
            _targets.Clear();
            ClearDirectionTargets();

            if (!CanShowIndicators())
            {
                HideAll();
                return;
            }

            var currentNode = player.CurrentNode;
            if (currentNode == null || MapController.Current == null)
            {
                HideAll();
                return;
            }

            foreach (var cached in _reachableCache)
            {
                if (!IsValidCachedTarget(cached))
                    continue;

                var targetPosition = cached.Entity.transform.position;
                var viewport = worldCamera.WorldToViewportPoint(targetPosition);

                if (IsVisible(viewport)) continue;
                if (!TryGetDirection(viewport, out var direction)) continue;

                TrySetDirectionTarget(new IndicatorTarget
                {
                    Node = cached.Node,
                    Icon = cached.Entity.Icon,
                    Power = cached.Node.TotalPower,
                    WorldPosition = targetPosition,
                    Direction = direction,
                    PathLength = cached.PathLength,
                    SqrDistanceToPlayer = cached.SqrDistanceToPlayer
                });
            }

            AddDirectionTarget(IndicatorDirection.Left);
            AddDirectionTarget(IndicatorDirection.Right);
            AddDirectionTarget(IndicatorDirection.Top);
            AddDirectionTarget(IndicatorDirection.Bottom);

            EnsureItemCount(_targets.Count);
        }

        private void RebuildEnemyCache()
        {
            _enemyCacheDirty = false;
            _reachableCacheDirty = true;
            _enemyCache.Clear();
            if (MapController.Current == null)
                return;
            foreach (var node in MapController.Current.GetAllNodes())
            {
                if (node == null || !node.HasCombatEntity())
                    continue;
                var entity = GetRepresentativeEntity(node);
                if (entity == null || !entity.IsActive)
                    continue;
                _enemyCache.Add(new CachedEnemyTarget
                {
                    Node = node,
                    Entity = entity
                });
            }
        }

        private void RebuildTeleportCache()
        {
            _teleportCacheDirty = false;
            _teleportCache.Clear();

            if (MapController.Current == null)
                return;

            foreach (var node in MapController.Current.GetAllNodes())
            {
                if (node?.Entities == null) continue;

                foreach (var entity in node.Entities)
                {
                    if (entity is TeleportGateEntity gate && gate.IsActive)
                        _teleportCache.Add(gate);
                }
            }
        }

        private void RefreshTeleportTargets()
        {
            _teleportTargets.Clear();
            ClearTeleportDirectionTargets();

            if (!CanShowIndicators())
                return;

            var currentNode = player.CurrentNode;

            foreach (var gate in _teleportCache)
            {
                if (gate == null || !gate.IsActive)
                    continue;

                var targetPosition = gate.transform.position;
                var viewport = worldCamera.WorldToViewportPoint(targetPosition);

                if (IsVisible(viewport)) continue;
                if (!TryGetDirection(viewport, out var direction)) continue;

                TrySetTeleportDirectionTarget(new TeleportIndicatorTarget
                {
                    Gate = gate,
                    WorldPosition = targetPosition,
                    Direction = direction,
                    SqrDistanceToPlayer = (targetPosition - currentNode.transform.position).sqrMagnitude
                });
            }

            AddTeleportDirectionTarget(IndicatorDirection.Left);
            AddTeleportDirectionTarget(IndicatorDirection.Right);
            AddTeleportDirectionTarget(IndicatorDirection.Top);
            AddTeleportDirectionTarget(IndicatorDirection.Bottom);

            EnsureTeleportItemCount(_teleportTargets.Count);
        }

        private void RebuildEndPointCache()
        {
            _endPointCacheDirty = false;
            _hasEndPointTarget = false;

            if (MapController.Current == null)
                return;

            foreach (var node in MapController.Current.GetAllNodes())
            {
                if (node?.Entities == null) continue;

                foreach (var entity in node.Entities)
                {
                    if (entity == null || !IsEndPointType(entity.EntityType))
                        continue;

                    _endPointTarget = new EndPointIndicatorTarget
                    {
                        WorldPosition = node.transform.position,
                        Icon = GetEndPointIcon(entity.EntityType)
                    };
                    _hasEndPointTarget = true;
                    return;
                }
            }
        }

        private void UpdateEndPointIndicator()
        {
            if (!_hasEndPointTarget || !CanShowIndicators())
            {
                if (_endPointItem != null)
                    _endPointItem.gameObject.SetActive(false);
                return;
            }

            var viewport = worldCamera.WorldToViewportPoint(_endPointTarget.WorldPosition);
            if (IsVisible(viewport) || !TryGetDirection(viewport, out _))
            {
                if (_endPointItem != null)
                    _endPointItem.gameObject.SetActive(false);
                return;
            }

            EnsureEndPointItem();
            _endPointItem.gameObject.SetActive(true);
            _endPointItem.Setup(_endPointTarget.Icon, _endPointTarget.Icon, 0);
            _endPointItem.SetAnchoredPosition(GetClampedCanvasPosition(viewport));
        }

        private void EnsureEndPointItem()
        {
            if (_endPointItem != null)
                return;

            _endPointItem = Instantiate(indicatorPrefab, Root);
            _endPointItem.gameObject.SetActive(false);
        }

        private static bool IsEndPointType(EntityType type) =>
            type is EntityType.EndRoom or EntityType.Boss or EntityType.Princess;

        private UnityEngine.Camera UiCamera =>
            canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

        private Sprite GetEndPointIcon(EntityType type) => type switch
        {
            EntityType.EndRoom => endRoomIcon,
            EntityType.Boss => bossIcon,
            EntityType.Princess => princessIcon,
            _ => null
        };

        private void TrySetTeleportDirectionTarget(TeleportIndicatorTarget candidate)
        {
            var index = (int)candidate.Direction;
            if (!_hasTeleportDirectionTarget[index] ||
                candidate.SqrDistanceToPlayer < _teleportDirectionTargets[index].SqrDistanceToPlayer)
            {
                _teleportDirectionTargets[index] = candidate;
                _hasTeleportDirectionTarget[index] = true;
            }
        }

        private void AddTeleportDirectionTarget(IndicatorDirection direction)
        {
            var index = (int)direction;
            if (_hasTeleportDirectionTarget[index])
                _teleportTargets.Add(_teleportDirectionTargets[index]);
        }

        private void ClearTeleportDirectionTargets()
        {
            for (var i = 0; i < DirectionCount; i++)
                _hasTeleportDirectionTarget[i] = false;
        }

        private void UpdateTeleportIndicators()
        {
            if (!CanShowIndicators() || _teleportTargets.Count == 0)
            {
                HideAllTeleportItems();
                return;
            }

            for (var i = 0; i < _teleportItems.Count; i++)
            {
                if (i >= _teleportTargets.Count)
                {
                    _teleportItems[i].gameObject.SetActive(false);
                    continue;
                }

                var target = _teleportTargets[i];
                if (target.Gate == null || !target.Gate.IsActive)
                {
                    _teleportItems[i].gameObject.SetActive(false);
                    continue;
                }

                var viewport = worldCamera.WorldToViewportPoint(target.WorldPosition);
                if (IsVisible(viewport))
                {
                    _teleportItems[i].gameObject.SetActive(false);
                    continue;
                }

                var item = _teleportItems[i];
                item.gameObject.SetActive(true);
                item.Setup(target.Gate.Icon, teleportIcon, 0);
                item.SetAnchoredPosition(GetClampedCanvasPosition(viewport));
            }
        }

        private void EnsureTeleportItemCount(int count)
        {
            while (_teleportItems.Count < count)
            {
                var item = Instantiate(indicatorPrefab, Root);
                item.gameObject.SetActive(false);
                _teleportItems.Add(item);
            }
        }

        private void HideAllTeleportItems()
        {
            foreach (var item in _teleportItems)
            {
                if (item != null)
                    item.gameObject.SetActive(false);
            }
        }

        private void RebuildReachableCache()
        {
            _reachableCacheDirty = false;
            _reachableCache.Clear();

            if (player == null || player.CurrentNode == null || MapController.Current == null)
                return;

            var currentNode = player.CurrentNode;
            var reachability = MapReachability.Build(currentNode, MapController.Current);

            foreach (var target in _enemyCache)
            {
                if (!IsValidCachedTarget(target))
                    continue;

                if (!reachability.TryGetPathLength(target.Node, out var pathLength))
                    continue;

                _reachableCache.Add(new CachedEnemyTarget
                {
                    Node = target.Node,
                    Entity = target.Entity,
                    PathLength = pathLength,
                    SqrDistanceToPlayer = (target.Node.transform.position - currentNode.transform.position).sqrMagnitude
                });
            }
        }

        private bool CanShowIndicators()
        {
            if (player == null || worldCamera == null || Root == null || indicatorPrefab == null)
                return false;

            return player.CurrentNode != null && MapController.Current != null;
        }

        private void TrySetDirectionTarget(IndicatorTarget candidate)
        {
            var index = (int)candidate.Direction;
            if (!_hasDirectionTarget[index] || IsBetterTarget(candidate, _directionTargets[index]))
            {
                _directionTargets[index] = candidate;
                _hasDirectionTarget[index] = true;
            }
        }

        private static bool IsBetterTarget(IndicatorTarget candidate, IndicatorTarget current)
        {
            if (candidate.PathLength != current.PathLength)
                return candidate.PathLength < current.PathLength;

            if (candidate.Power != current.Power)
                return candidate.Power > current.Power;

            return candidate.SqrDistanceToPlayer < current.SqrDistanceToPlayer;
        }

        private void AddDirectionTarget(IndicatorDirection direction)
        {
            var index = (int)direction;
            if (_hasDirectionTarget[index])
                _targets.Add(_directionTargets[index]);
        }

        private static BaseEntity GetRepresentativeEntity(MapNode node)
        {
            if (node?.BaseEntities == null)
                return null;

            BaseEntity boss = null;
            BaseEntity strongestEnemy = null;
            var strongestPower = int.MinValue;

            foreach (var entity in node.BaseEntities)
            {
                if (entity == null || !entity.IsActive) continue;

                if (entity.EntityType == EntityType.Boss && boss == null)
                    boss = entity;

                if (entity.EntityType != EntityType.Enemy) continue;
                if (entity.Power <= strongestPower) continue;

                strongestEnemy = entity;
                strongestPower = entity.Power;
            }

            return boss != null ? boss : strongestEnemy;
        }

        private void UpdateIndicators()
        {
            if (!CanShowIndicators())
            {
                HideAll();
                return;
            }

            if (_targets.Count == 0)
            {
                HideAll();
                return;
            }

            for (var i = 0; i < _items.Count; i++)
            {
                if (i >= _targets.Count)
                {
                    _items[i].gameObject.SetActive(false);
                    continue;
                }

                var target = _targets[i];
                if (target.Node == null)
                {
                    _items[i].gameObject.SetActive(false);
                    continue;
                }

                var viewport = worldCamera.WorldToViewportPoint(target.WorldPosition);
                if (IsVisible(viewport))
                {
                    _items[i].gameObject.SetActive(false);
                    continue;
                }

                var item = _items[i];
                item.gameObject.SetActive(true);
                item.Setup(target.Icon, fallbackIcon, target.Power);
                item.SetAnchoredPosition(GetClampedCanvasPosition(viewport));
            }
        }

        private bool IsVisible(Vector3 viewport)
        {
            return viewport.z > 0f &&
                   viewport.x >= visibleViewportPadding &&
                   viewport.x <= 1f - visibleViewportPadding &&
                   viewport.y >= visibleViewportPadding &&
                   viewport.y <= 1f - visibleViewportPadding;
        }

        private bool TryGetDirection(Vector3 viewport, out IndicatorDirection direction)
        {
            var isBehindCamera = viewport.z < 0f;
            if (isBehindCamera)
            {
                viewport.x = 1f - viewport.x;
                viewport.y = 1f - viewport.y;
            }

            if (viewport.x < visibleViewportPadding)
            {
                direction = IndicatorDirection.Left;
                return true;
            }

            if (viewport.x > 1f - visibleViewportPadding)
            {
                direction = IndicatorDirection.Right;
                return true;
            }

            if (showVerticalIndicators && viewport.y > 1f - visibleViewportPadding)
            {
                direction = IndicatorDirection.Top;
                return true;
            }

            if (showVerticalIndicators && viewport.y < visibleViewportPadding)
            {
                direction = IndicatorDirection.Bottom;
                return true;
            }

            if (isBehindCamera)
            {
                direction = viewport.x < 0.5f ? IndicatorDirection.Left : IndicatorDirection.Right;
                return true;
            }

            direction = IndicatorDirection.Right;
            return false;
        }

        private Vector2 GetClampedCanvasPosition(Vector3 viewport)
        {
            if (viewport.z < 0f)
            {
                viewport.x = 1f - viewport.x;
                viewport.y = 1f - viewport.y;
            }

            var minY = _hasBottomBoundary ? _bottomBoundaryScreenY : bottomScreenPadding;
            var maxY = _hasTopBoundary ? _topBoundaryScreenY : Screen.height - topScreenPadding;

            var screenPosition = new Vector2(
                Mathf.Clamp(viewport.x * Screen.width, horizontalScreenPadding, Screen.width - horizontalScreenPadding),
                Mathf.Clamp(viewport.y * Screen.height, minY, maxY));

            var uiCamera = UiCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                Root,
                screenPosition,
                uiCamera,
                out var localPosition);

            return localPosition;
        }

        private void EnsureItemCount(int count)
        {
            while (_items.Count < count)
            {
                var item = Instantiate(indicatorPrefab, Root);
                item.gameObject.SetActive(false);
                _items.Add(item);
            }
        }

        private void RebuildBoundaryCache()
        {
            _boundaryCacheDirty = false;

            _hasTopBoundary = topBoundaryRect != null;
            if (_hasTopBoundary)
                _topBoundaryScreenY = GetBottomScreenY(topBoundaryRect) - boundaryExtraPadding;

            _hasBottomBoundary = bottomBoundaryRect != null;
            if (_hasBottomBoundary)
                _bottomBoundaryScreenY = GetTopScreenY(bottomBoundaryRect) + boundaryExtraPadding;
        }

        private float GetTopScreenY(RectTransform rect)
        {
            rect.GetWorldCorners(BoundaryCorners);
            var maxY = float.MinValue;
            for (var i = 0; i < 4; i++)
            {
                var y = RectTransformUtility.WorldToScreenPoint(UiCamera, BoundaryCorners[i]).y;
                if (y > maxY) maxY = y;
            }
            return maxY;
        }

        private float GetBottomScreenY(RectTransform rect)
        {
            rect.GetWorldCorners(BoundaryCorners);
            var minY = float.MaxValue;
            for (var i = 0; i < 4; i++)
            {
                var y = RectTransformUtility.WorldToScreenPoint(UiCamera, BoundaryCorners[i]).y;
                if (y < minY) minY = y;
            }
            return minY;
        }

        private void HideAll()
        {
            foreach (var item in _items)
            {
                if (item != null)
                    item.gameObject.SetActive(false);
            }
        }

        private void ClearDirectionTargets()
        {
            for (var i = 0; i < DirectionCount; i++)
                _hasDirectionTarget[i] = false;
        }

        private static bool IsValidCachedTarget(CachedEnemyTarget target)
        {
            return target.Node != null
                   && target.Entity != null
                   && target.Entity.IsActive
                   && target.Node.HasCombatEntity();
        }

        public void ClearRuntimeCache()
        {
            _enemyCache.Clear();
            _reachableCache.Clear();
            _targets.Clear();
            ClearDirectionTargets();
            HideAll();

            _teleportCache.Clear();
            _teleportTargets.Clear();
            ClearTeleportDirectionTargets();
            HideAllTeleportItems();

            _hasEndPointTarget = false;                        
            if (_endPointItem != null)                           
                _endPointItem.gameObject.SetActive(false);        
        }

        private struct CachedEnemyTarget
        {
            public MapNode Node;
            public BaseEntity Entity;
            public int PathLength;
            public float SqrDistanceToPlayer;
        }

        private void ResolveReferences()
        {
            if (canvas == null)
                canvas = GetComponentInParent<Canvas>();

            if (worldCamera == null)
                worldCamera = UnityEngine.Camera.main;

            if (player == null)
                player = FindFirstObjectByType<PlayerController>();
        }

        private struct IndicatorTarget
        {
            public MapNode Node;
            public Sprite Icon;
            public int Power;
            public Vector3 WorldPosition;
            public IndicatorDirection Direction;
            public int PathLength;
            public float SqrDistanceToPlayer;
        }

        private struct TeleportIndicatorTarget
        {
            public TeleportGateEntity Gate;
            public Vector3 WorldPosition;
            public IndicatorDirection Direction;
            public float SqrDistanceToPlayer;
        }

        private struct EndPointIndicatorTarget
        {
            public Vector3 WorldPosition;
            public Sprite Icon;
        }

        private enum IndicatorDirection
        {
            Left = 0,
            Right = 1,
            Top = 2,
            Bottom = 3
        }
    }
}