using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Text;
using Cysharp.Threading.Tasks;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Shared;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Entities
{
    public class TrapEntity : ItemEntity
    {
        [Header("Trap Visual")]
        [SerializeField] private List<MonoBehaviour> interactVisualBehaviours;

        [SerializeField] private bool isFloor;

        [Header("Trap Feedback")]
        [SerializeField] private AudioClip triggerSfx;
        [SerializeField] private bool shakeCamera;
        
        private bool isInitInteractVisuals;
        private bool HideShakeForce => !shakeCamera;
        private readonly List<IItemInteractVisual> _interactVisuals = new();
        // Bẫy bom + Boom Master = cộng Power → nền xanh như item Buff.
        protected override bool UseRedPowerDisplayBg => !IsPositiveBomb;
        private const int FloorSortingOffset = 800;
        
        public override bool IsDecorTarget => true;
        // Cờ nằm ở ItemDataSO để quét tĩnh phase kế đọc được (prefab Addressable không đọc được).
        public bool IsBomb => _itemData != null && _itemData.isBombTrap;
        
        public override void Initialize(ItemDataSO data, MapNode node, int overriderValue = -1, float stopOffsetOverride = -1f, ItemType? overrideType = null,
            bool requireRewardedAd = false)
        {
            base.Initialize(data, node, overriderValue, stopOffsetOverride, overrideType, requireRewardedAd);

            if (!isInitInteractVisuals)
            {
                if (interactVisualBehaviours != null && _interactVisuals.Count == 0)
                {
                    foreach (var behaviour in interactVisualBehaviours)
                    {
                        if (behaviour is IItemInteractVisual visual)
                        {
                            _interactVisuals.Add(visual);
                            visual.ResetInteractVisual();
                        }
                    }

                    isInitInteractVisuals = true;
                }
            }
            else
            {
                foreach (var visual in _interactVisuals)
                {
                    visual.ResetInteractVisual();
                }
            }
            
        }

        // Data gán ở Initialize (sau OnEnable khi lấy từ pool) → luôn subscribe, handler tự kiểm IsBomb.
        private void OnEnable()
        {
            EventBus<RelicAcquiredEvent>.Subscribe(HandleRelicChanged);
            EventBus<RunResetEvent>.Subscribe(HandleRunReset);
        }

        protected override void OnDisable()
        {
            EventBus<RelicAcquiredEvent>.Unsubscribe(HandleRelicChanged);
            EventBus<RunResetEvent>.Unsubscribe(HandleRunReset);

            base.OnDisable();
        }

        private void HandleRelicChanged(RelicAcquiredEvent evt) => RefreshBombVisual();
        private void HandleRunReset(RunResetEvent evt) => RefreshBombVisual();

        private void RefreshBombVisual()
        {
            if (!IsBomb) return;

            UpdateCurrentPowerText();
            SetBgPowerDisplay();
        }

        private bool IsPositiveBomb =>
            IsBomb && ItemType == ItemType.DeBuff
                   && RelicManager.Instance != null && RelicManager.Instance.PreviewBombDelta(-1) > 0;

        // Bẫy bom + Boom Master: hiện "+d" giống bom Bomber.
        protected override void UpdateCurrentPowerText()
        {
            if (powerDisplay != null && Power > 0 && IsPositiveBomb)
            {
                powerDisplay.Show(ZString.Concat("+", Power));
                return;
            }

            base.UpdateCurrentPowerText();
        }

        public override async UniTask PlayInteractVisualAsync(CancellationToken ct)
        {
            powerDisplay.Hide();
            
            if (triggerSfx != null)
                AudioManager.Instance?.PlaySFX(triggerSfx);

            UniTask visualTask;
            
            if (_interactVisuals != null)
            {
                visualTask = UniTask.WhenAll(_interactVisuals.Select(x => x.PlayInteractVisualAsync(ct)));
            }
            else
            {
                visualTask = UniTask.CompletedTask;
            }

            if (shakeCamera)
            {
                EventBus<CameraShakeRequestedEvent>.Raise(new CameraShakeRequestedEvent { Type = CameraShakeType.Skill });
            }

            await visualTask;
        }

        public override void SetOrderSorting(int order)
        {
            base.SetOrderSorting(order);

            if (!isFloor) return;
            
            foreach (var ren in renderers)
            {
                var currentOrder = ren.sortingOrder;
                ren.sortingOrder = currentOrder - FloorSortingOffset;
            }

            foreach (var ren2 in effectFloorRenderers)
            {
                var currentOrder = ren2.sortingOrder;
                ren2.sortingOrder = currentOrder - FloorSortingOffset;
            }
        }
        
        [Button]
        private void FindInteractVisuals()
        {
            interactVisualBehaviours = new List<MonoBehaviour>();
            
            var list = new List<MonoBehaviour>();
            list.AddRange(GetComponentsInChildren<MonoBehaviour>());

            foreach (var interactVisualBehaviour in list)
            {
                if (interactVisualBehaviour is IItemInteractVisual)
                {
                    interactVisualBehaviours.Add(interactVisualBehaviour);
                }
            }
        }
    }
}
