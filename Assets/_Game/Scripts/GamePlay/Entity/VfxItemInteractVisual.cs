using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Entities
{
    public class VfxItemInteractVisual : MonoBehaviour, IItemInteractVisual
    {
        [SerializeField] private GameObject idleVfx;
        [SerializeField] private GameObject triggerVfx;
        [SerializeField] private float duration = 0.6f;
        [SerializeField] private bool hideIdleOnTrigger = true;

        public void ResetInteractVisual()
        {
            if (idleVfx != null)
                idleVfx.SetActive(true);

            if (triggerVfx != null)
                triggerVfx.SetActive(false);
        }

        public async UniTask PlayInteractVisualAsync(CancellationToken ct)
        {
            if (hideIdleOnTrigger && idleVfx != null)
                idleVfx.SetActive(false);

            if (triggerVfx != null)
                triggerVfx.SetActive(true);

            if (duration > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(duration), cancellationToken: ct);
        }
    }
}
