using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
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

        [Header("Trap Feedback")]
        [SerializeField] private AudioClip triggerSfx;
        [SerializeField] private bool shakeCamera;
        [SerializeField, HideIf(nameof(HideShakeForce))] private float shakeForce = 1f;
        
        private bool isInitInteractVisuals;
        private bool HideShakeForce => !shakeCamera;
        private readonly List<IItemInteractVisual> _interactVisuals = new();
        protected override bool UseRedPowerDisplayBg => true;
        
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
                GameManager.Instance?.PlayShake(shakeForce);
            }

            await visualTask;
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
