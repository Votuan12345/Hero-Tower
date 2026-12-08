using DG.Tweening;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Hero
{
    // VFX world-target: bí ngô hiện trên cao, rơi xuống anchor rồi nổ. Hit do data canh theo ImpactTime.
    public class PumpkinDropView : MonoBehaviour
    {
        private const string AppearAnimation = "vfx_xh_bingo";
        private const string IdleAnimation = "idle_bingo";

        [SerializeField] private SkeletonAnimation pumpkin;
        [SerializeField] private GameObject explosionPrefab;
        [SerializeField] private Vector3 explosionScale = Vector3.one;
        [SerializeField] private float dropHeight = 4f;
        [SerializeField, Min(0.01f)] private float appearTimeScale = 2f;
        [SerializeField, Min(0f)] private float hold = 0.1f;
        [SerializeField, Min(0.01f)] private float fall = 0.25f;
        [SerializeField, Min(0f)] private float explosionLifetime = 1f;

        private Sequence _sequence;

        public float ImpactTime => PumpkinDropTimeline.ImpactTime(AppearDuration, appearTimeScale, hold, fall);

        private float AppearDuration
        {
            get
            {
                var data = pumpkin != null && pumpkin.skeletonDataAsset != null ? pumpkin.skeletonDataAsset.GetSkeletonData(true) : null;
                var anim = data?.FindAnimation(AppearAnimation);
                return anim != null ? anim.Duration : 0f;
            }
        }

        private void Start()
        {
            if (pumpkin == null)
            {
                Destroy(gameObject);
                return;
            }

            pumpkin.transform.localPosition = new Vector3(0f, dropHeight, 0f);
            pumpkin.AnimationState.SetAnimation(0, AppearAnimation, false).TimeScale = appearTimeScale;
            pumpkin.AnimationState.AddAnimation(0, IdleAnimation, true, 0f);

            _sequence = DOTween.Sequence()
                .AppendInterval(AppearDuration / appearTimeScale + hold)
                .Append(pumpkin.transform.DOLocalMoveY(0f, fall).SetEase(Ease.InQuad))
                .OnComplete(Explode);
        }

        private void Explode()
        {
            if (explosionPrefab != null)
            {
                var boom = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
                boom.transform.localScale = explosionScale;
                if (explosionLifetime > 0f)
                    Destroy(boom, explosionLifetime);
            }

            Destroy(gameObject);
        }

        private void OnDestroy() => _sequence?.Kill();
    }
}
