using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using HeroTower.Map;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Entities
{
    public class DecorEntity : BaseEntity
    {
        [SerializeField] private List<MonoBehaviour> interactVisualBehaviours;

        public override EntityType EntityType => EntityType.Decor;
        public override int Power => 0;
        public override bool IsDecorTarget => false;

        private DecorDataSO _decorData;
        private readonly List<IItemInteractVisual> _interactVisuals = new();
        private readonly HashSet<BaseEntity> _remainingTargets = new();
        private readonly HashSet<BaseEntity> _hiddenTargets = new();
        private readonly List<(BaseEntity target, Action removedHandler, Action<bool> visibilityHandler)> _subscriptions = new();
        private bool _isInitInteractVisuals;
        private CancellationTokenSource _removalCts;

        public void Initialize(DecorDataSO data, MapNode node, float stopOffsetOverride = -1f)
        {
            base.Initialize(data, stopOffsetOverride);
            _decorData = data;

            UnsubscribeAll();
            _remainingTargets.Clear();
            _hiddenTargets.Clear();

            _removalCts?.Cancel();
            _removalCts?.Dispose();
            _removalCts = new CancellationTokenSource();

            if (!_isInitInteractVisuals)
            {
                if (interactVisualBehaviours != null)
                {
                    foreach (var behaviour in interactVisualBehaviours)
                    {
                        if (behaviour is IItemInteractVisual visual)
                            _interactVisuals.Add(visual);
                    }
                }

                _isInitInteractVisuals = true;
            }

            foreach (var visual in _interactVisuals)
                visual.ResetInteractVisual();

            SetModelVisible(true);
            MapController.Current?.RegisterEntity(node, this);
        }

        public void LinkTargets(IReadOnlyList<BaseEntity> targets)
        {
            if (targets == null) return;

            foreach (var target in targets)
            {
                if (target == null || target == this) continue;

                _remainingTargets.Add(target);

                void OnTargetRemoved() => HandleTargetRemoved(target);
                void OnTargetVisibilityChanged(bool visible) => HandleTargetVisibilityChanged(target, visible);

                target.Removed += OnTargetRemoved;
                target.VisibilityChanged += OnTargetVisibilityChanged;

                _subscriptions.Add((target, OnTargetRemoved, OnTargetVisibilityChanged));
            }
        }

        private void HandleTargetRemoved(BaseEntity target)
        {
            _remainingTargets.Remove(target);
            _hiddenTargets.Remove(target);

            if (_remainingTargets.Count > 0)
                return;

            ResolveRemovalAsync(_removalCts?.Token ?? CancellationToken.None).Forget();
        }

        private void HandleTargetVisibilityChanged(BaseEntity target, bool visible)
        {
            if (!IsActive) return;

            if (visible)
                _hiddenTargets.Remove(target);
            else
                _hiddenTargets.Add(target);

            SetModelVisible(_hiddenTargets.Count == 0);
        }

        private async UniTaskVoid ResolveRemovalAsync(CancellationToken ct)
        {
            try
            {
                if (_decorData != null
                    && _decorData.removalMode == DecorRemovalMode.PlayVisualThenDespawn
                    && _interactVisuals.Count > 0)
                {
                    await UniTask.WhenAll(_interactVisuals.Select(v => v.PlayInteractVisualAsync(ct)));
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (!IsActive) return;

            OnRemoved();
            RequestDespawn();
        }

        private void SetModelVisible(bool visible)
        {
            if (model != null)
                model.gameObject.SetActive(visible);
        }

        private void UnsubscribeAll()
        {
            foreach (var (target, removedHandler, visibilityHandler) in _subscriptions)
            {
                if (target == null) continue;
                target.Removed -= removedHandler;
                target.VisibilityChanged -= visibilityHandler;
            }

            _subscriptions.Clear();
        }

        public override void OnRemoved()
        {
            _removalCts?.Cancel();
            UnsubscribeAll();
            base.OnRemoved();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _removalCts?.Cancel();
            UnsubscribeAll();
        }

        [Button]
        private void FindInteractVisuals()
        {
            interactVisualBehaviours = new List<MonoBehaviour>();
            var list = new List<MonoBehaviour>();
            list.AddRange(GetComponentsInChildren<MonoBehaviour>());

            foreach (var behaviour in list)
            {
                if (behaviour is IItemInteractVisual)
                    interactVisualBehaviours.Add(behaviour);
            }
        }
    }
}