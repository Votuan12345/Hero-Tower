using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Entities
{
    public class TrapEntity : ItemEntity
    {
        [Header("Trap Visual")]
        [SerializeField] private MonoBehaviour interactVisualBehaviour;

        [Header("Trap Feedback")]
        [SerializeField] private AudioClip triggerSfx;
        [SerializeField] private bool shakeCamera;
        [SerializeField, HideIf(nameof(HideShakeForce))] private float shakeForce = 1f;

        private bool HideShakeForce => !shakeCamera;
        
        public override async UniTask PlayInteractVisualAsync(CancellationToken ct)
        {
            CacheInteractVisual();
            
            _powerDisplay.Hide();
            
            if (triggerSfx != null)
                AudioManager.Instance?.PlaySFX(triggerSfx);

            var visualTask = _interactVisual != null
                ? _interactVisual.PlayInteractVisualAsync(ct)
                : UniTask.CompletedTask;

            if (shakeCamera)
            {
                GameManager.Instance?.PlayShake(shakeForce);
            }

            await visualTask;
        }

        protected override void CacheInteractVisual()
        {
            if (interactVisualBehaviour is IItemInteractVisual visual)
            {
                _interactVisual = visual;
                return;
            }

            foreach (var behaviour in GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour is IItemInteractVisual childVisual)
                {
                    _interactVisual = childVisual;
                    return;
                }
            }

            _interactVisual = null;
        }
    }
}
