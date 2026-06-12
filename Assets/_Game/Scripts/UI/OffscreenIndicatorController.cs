using System.Collections.Generic;
using HeroTower.Entities;
using HeroTower.Map;
using HeroTower.Player;
using UnityEngine;

namespace HeroTower.UI
{
    public class OffscreenIndicatorController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private UnityEngine.Camera worldCamera;
        [SerializeField] private Canvas canvas;
        [SerializeField] private RectTransform indicatorRoot;
        [SerializeField] private OffscreenIndicatorItem indicatorPrefab;
        [SerializeField] private Sprite fallbackIcon;

        [Header("Rules")]
        [SerializeField] private bool showOnlyWhenPlayerIdle = true;
        [SerializeField] private bool showOnlyDefeatableEnemies = true;
        [SerializeField] private int maxIndicators = 4;
        [SerializeField] private float refreshInterval = 0.15f;

        [Header("Screen Clamp")]
        [SerializeField] private Vector2 screenPadding = new Vector2(64f, 96f);
        [SerializeField] private float visibleViewportPadding = 0.04f;
        [SerializeField] private float overlapOffset = 42f;

        private readonly List<IndicatorTarget> _targets = new();
        private readonly List<OffscreenIndicatorItem> _items = new();
        private float _nextRefreshTime;

        private RectTransform Root => indicatorRoot != null ? indicatorRoot : transform as RectTransform;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            RefreshTargets();
        }

        private void OnDisable()
        {
            HideAll();
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime >= _nextRefreshTime)
            {
                RefreshTargets();
                _nextRefreshTime = Time.unscaledTime + Mathf.Max(0.02f, refreshInterval);
            }

            UpdateIndicators();
        }

        public void RefreshTargets()
        {
            ResolveReferences();
            _targets.Clear();

            if (!CanShowIndicators())
            {
                HideAll();
                return;
            }

            var currentNode = player.CurrentNode;
            if (currentNode?.Neighbors == null)
            {
                HideAll();
                return;
            }

            foreach (var neighbor in currentNode.Neighbors)
            {
                if (_targets.Count >= maxIndicators) break;
                if (!IsValidTargetNode(neighbor)) continue;

                var entity = GetRepresentativeEntity(neighbor);
                if (entity == null) continue;

                _targets.Add(new IndicatorTarget
                {
                    Node = neighbor,
                    Icon = entity.Icon,
                    Power = neighbor.TotalPower
                });
            }

            EnsureItemCount(_targets.Count);
        }

        private bool CanShowIndicators()
        {
            if (player == null || worldCamera == null || Root == null || indicatorPrefab == null)
                return false;

            if (!player.IsInputEnabled)
                return false;

            if (!showOnlyWhenPlayerIdle)
                return true;

            return player.StateMachine != null && player.StateMachine.IsState<PlayerIdleState>();
        }

        private bool IsValidTargetNode(MapNode node)
        {
            if (node == null || !node.HasCombatEntity())
                return false;

            return !showOnlyDefeatableEnemies || player.CurrentPower > node.TotalPower;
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

            var visibleCount = 0;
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

                var viewport = worldCamera.WorldToViewportPoint(target.Node.transform.position);
                if (IsVisible(viewport))
                {
                    _items[i].gameObject.SetActive(false);
                    continue;
                }

                var item = _items[i];
                item.gameObject.SetActive(true);
                item.Setup(target.Icon, fallbackIcon, target.Power);
                item.SetAnchoredPosition(GetClampedCanvasPosition(viewport, visibleCount));
                item.SetDirection(GetIndicatorDirection(viewport));
                visibleCount++;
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

        private Vector2 GetClampedCanvasPosition(Vector3 viewport, int visibleIndex)
        {
            if (viewport.z < 0f)
            {
                viewport.x = 1f - viewport.x;
                viewport.y = 1f - viewport.y;
            }

            var screenPosition = new Vector2(
                Mathf.Clamp(viewport.x * Screen.width, screenPadding.x, Screen.width - screenPadding.x),
                Mathf.Clamp(viewport.y * Screen.height, screenPadding.y, Screen.height - screenPadding.y));

            var uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                Root,
                screenPosition,
                uiCamera,
                out var localPosition);

            if (visibleIndex > 0)
                localPosition.y -= overlapOffset * visibleIndex;

            return localPosition;
        }

        private static Vector2 GetIndicatorDirection(Vector3 viewport)
        {
            if (viewport.z < 0f)
            {
                viewport.x = 1f - viewport.x;
                viewport.y = 1f - viewport.y;
            }

            var direction = new Vector2(viewport.x - 0.5f, viewport.y - 0.5f);
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.down;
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

        private void HideAll()
        {
            foreach (var item in _items)
            {
                if (item != null)
                    item.gameObject.SetActive(false);
            }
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
        }
    }
}
