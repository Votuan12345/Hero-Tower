using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;

namespace HeroTower.Player
{
    public class ArrowProjectile : MonoBehaviour
    {
        [SerializeField] private float flySpeed = 18f;
        [SerializeField] private bool compensateParentFlipX = true;

        [Header("Arc Settings")]
        [Tooltip("Độ cao đỉnh vòng cung (world units). 0 = bay thẳng như cũ.")]
        [SerializeField] private float arcHeight = 1.2f;
        [SerializeField] private Transform visualRoot;

        private Vector3 _defaultLocalScale;
        private Vector3 _visualDefaultLocalPos;
        private bool _hasSeparateVisualRoot;

        private void Awake()
        {
            _defaultLocalScale = transform.localScale;

            _hasSeparateVisualRoot = visualRoot != null && visualRoot != transform;
            if (visualRoot == null) visualRoot = transform;

            _visualDefaultLocalPos = visualRoot.localPosition;
        }

        // ─── Public API ──────────────────────────────────────────────────────────

        [Button]
        public async UniTask FlyToAsync(Vector3 targetPos, CancellationToken ct)
        {
            gameObject.SetActive(true);
            ApplyParentFlipCompensation();
            
            if (_hasSeparateVisualRoot)
                visualRoot.localPosition = _visualDefaultLocalPos;

            Vector3 startPos = transform.position;
            float distance = Vector2.Distance(startPos, targetPos);
            float duration = distance / flySpeed;

            if (duration <= 0f)
            {
                gameObject.SetActive(false);
                return;
            }

            await DOVirtual.Float(0f, 1f, duration, t =>
            {
                transform.position = Vector3.Lerp(startPos, targetPos, t);
                
                float height = arcHeight * Mathf.Sin(t * Mathf.PI);

                if (_hasSeparateVisualRoot)
                {
                    Vector3 localPos = _visualDefaultLocalPos;
                    localPos.y += height;
                    visualRoot.localPosition = localPos;
                }
                else
                {
                    Vector3 pos = transform.position;
                    pos.y += height;
                    transform.position = pos;
                }
                
                float dx = targetPos.x - startPos.x;
                float dy = (targetPos.y - startPos.y) + arcHeight * Mathf.PI * Mathf.Cos(t * Mathf.PI);
                float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                visualRoot.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
            })
            .SetEase(Ease.Linear) 
            .WithCancellation(ct);

            gameObject.SetActive(false);
        }

        private void ApplyParentFlipCompensation()
        {
            var scale = _defaultLocalScale;

            if (compensateParentFlipX && IsParentFlippedX())
                scale.x = -scale.x;

            transform.localScale = scale;
        }

        private bool IsParentFlippedX()
        {
            return transform.parent != null && transform.parent.lossyScale.x < 0f;
        }
    }
}