using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using DG.Tweening;

namespace HeroTower.Entities
{
    public class FogArea : MonoBehaviour, ILeverTriggerable
    {
        [SerializeField] private List<MapNode> coveredNodes = new();
        [SerializeField] private List<int> requiredTriggerIds = new();

        [Header("Clear Visual")]
        [SerializeField] private float fadeDuration = 0.35f;
        [Tooltip("0 = tất cả mờ cùng lúc. Tăng lên để tile càng xa Lever mờ càng trễ (hiệu ứng lan toả).")]
        [SerializeField] private float delayPerUnitDistance = 0.05f;

        [SerializeField] private List<FogTileVisual> tileVisuals = new();

        [System.Serializable]
        public struct FogTileVisual
        {
            public SpriteRenderer renderer;
            public Vector2Int cell;
        }

        public bool IsCleared { get; private set; }
        public IReadOnlyList<int> RequiredTriggerIds => requiredTriggerIds;

        private LeverTriggerGroup _triggerGroup;
        private CancellationTokenSource _cts;
        private readonly List<Tween> _fadeTweens = new();
        private UniTaskCompletionSource _clearCompletionSource = new();

        private void Awake() => ResetRuntimeState();

        private void OnEnable() => EventBus<LeverActivatedEvent>.Subscribe(HandleLeverActivated);
        private void OnDisable() => EventBus<LeverActivatedEvent>.Unsubscribe(HandleLeverActivated);

        private void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            KillFadeTweens();
        }

        public void ResetRuntimeState()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            _clearCompletionSource = new UniTaskCompletionSource();
            KillFadeTweens();
            ResetTileAlpha();          

            IsCleared = false;
            _triggerGroup = new LeverTriggerGroup(requiredTriggerIds);

            foreach (var node in coveredNodes)
                node?.AddFogBlocker(this);
        }

        private void HandleLeverActivated(LeverActivatedEvent evt)
        {
            if (IsCleared) return;
            if (_triggerGroup == null || !_triggerGroup.RegisterActivation(evt.TriggerId)) return;

            var originNode = MapController.Current?.GetNodeById(evt.NodeId);
            var originPosition = originNode != null ? originNode.transform.position : transform.position;
            ClearAsync(originPosition, _cts.Token).Forget();
        }

        public void OnLeverActivated(int triggerId)
        {
            if (IsCleared) return;
            if (_triggerGroup != null && _triggerGroup.RegisterActivation(triggerId))
                ClearAsync(transform.position, _cts.Token).Forget();
        }

        private async UniTaskVoid ClearAsync(Vector3 originWorldPosition, CancellationToken ct)
        {
            try
            {
                await PlayClearVisualAsync(originWorldPosition, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            IsCleared = true;
            foreach (var node in coveredNodes)
                node?.RemoveFogBlocker(this);

            GameManager.Instance?.Player?.RefreshReachableGroundRings();
            _clearCompletionSource.TrySetResult();
        }

        protected virtual async UniTask PlayClearVisualAsync(Vector3 originWorldPosition, CancellationToken ct)
        {
            if (tileVisuals == null || tileVisuals.Count == 0) return;

            var tasks = new List<UniTask>(tileVisuals.Count);
            foreach (var tile in tileVisuals)
            {
                if (tile.renderer == null) continue;
                var delay = Vector3.Distance(tile.renderer.transform.position, originWorldPosition) * delayPerUnitDistance;
                tasks.Add(FadeTileAsync(tile.renderer, delay, fadeDuration, ct));
            }

            await UniTask.WhenAll(tasks);
        }

        private async UniTask FadeTileAsync(SpriteRenderer renderer, float delay, float duration, CancellationToken ct)
        {
            if (renderer == null) return;

            var tween = renderer
                .DOFade(0f, duration)
                .SetDelay(Mathf.Max(0f, delay))
                .SetEase(Ease.InQuad);

            _fadeTweens.Add(tween);

            try
            {
                await tween.ToUniTask(cancellationToken: ct);
            }
            finally
            {
                _fadeTweens.Remove(tween);
            }
        }

        public bool WouldClearOnTrigger(int triggerId) =>
            !IsCleared && _triggerGroup != null && _triggerGroup.WouldSatisfy(triggerId);

        public UniTask WaitForClearAsync() => _clearCompletionSource.Task;

        public Vector3 GetFocusWorldPosition()
        {
            if (coveredNodes == null || coveredNodes.Count == 0)
                return transform.position; 

            var sum = Vector3.zero;
            var count = 0;
            foreach (var node in coveredNodes)
            {
                if (node == null) continue;
                sum += node.transform.position;
                count++;
            }

            return count > 0 ? sum / count : transform.position;
        }

        private void KillFadeTweens()
        {
            foreach (var tween in _fadeTweens)
                tween?.Kill();
            _fadeTweens.Clear();
        }

        private void ResetTileAlpha()
        {
            if (tileVisuals == null) return;

            foreach (var tile in tileVisuals)
            {
                if (tile.renderer == null) continue;
                var c = tile.renderer.color;
                c.a = 1f;
                tile.renderer.color = c;
            }
        }

#if UNITY_EDITOR
        public void SetRequiredTriggerIdsEditor(List<int> ids) => requiredTriggerIds = ids ?? new List<int>();
        public void SetCoveredNodesEditor(List<MapNode> nodes) => coveredNodes = nodes ?? new List<MapNode>();
        public void SetTileVisualsEditor(List<FogTileVisual> visuals) => tileVisuals = visuals ?? new List<FogTileVisual>();
#endif
    }
}