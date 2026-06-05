using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Player
{
    public class ArrowProjectile : MonoBehaviour
    {
        [SerializeField] private float flySpeed = 12f;

        // ─── Public API ──────────────────────────────────────────────────────────
        
        [Button]
        public async UniTask FlyToAsync(Vector3 targetPos, CancellationToken ct)
        {
            gameObject.SetActive(true);
            
            var dir   = (targetPos - transform.position).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);

            float duration = Vector3.Distance(transform.position, targetPos) / flySpeed;

            await transform
                .DOMove(targetPos, duration)
                .SetEase(Ease.Linear)
                .WithCancellation(ct);

            gameObject.SetActive(false);
        }
    }
}