using DG.Tweening;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Shared;
using Spine.Unity;
using UnityEngine;

namespace HeroTower.Hero
{
    // VFX world-target: bí ngô hiện trên cao, rơi xuống anchor, chờ impactDelay rồi nổ (rung cam burstShake). Hit trong data canh theo LandTime (lúc chạm đất).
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
        [SerializeField, Min(0f)] private float impactDelay = 0.2f;
        [SerializeField] private Vector2 landSquash = new(1.18f, 0.8f);
        [SerializeField] private Vector2 burstSwell = new(1.08f, 1.12f);
        [SerializeField, Range(0.05f, 0.95f)] private float squashPortion = 0.35f;
        [SerializeField, Min(0f)] private float explosionLifetime = 1f;
        [SerializeField] private CameraShakeType burstShake = CameraShakeType.LightHit;

        private Sequence _sequence;

        public float LandTime => PumpkinDropTimeline.LandTime(AppearDuration, appearTimeScale, hold, fall);

        public float ImpactTime => PumpkinDropTimeline.ImpactTime(AppearDuration, appearTimeScale, hold, fall, impactDelay);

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
                .Append(pumpkin.transform.DOLocalMoveY(0f, fall).SetEase(Ease.InQuad));

            if (impactDelay > 0f)
            {
                var baseScale = pumpkin.transform.localScale;
                _sequence
                    .Append(pumpkin.transform.DOScale(Scaled(baseScale, landSquash), impactDelay * squashPortion).SetEase(Ease.OutQuad))
                    .Append(pumpkin.transform.DOScale(Scaled(baseScale, burstSwell), impactDelay * (1f - squashPortion)).SetEase(Ease.InQuad));
            }

            _sequence.OnComplete(Explode);
        }

        private static Vector3 Scaled(Vector3 scale, Vector2 factor) => new(scale.x * factor.x, scale.y * factor.y, scale.z);

        private void Explode()
        {
            if (explosionPrefab != null)
            {
                var boom = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
                boom.transform.localScale = explosionScale;
                if (explosionLifetime > 0f)
                    Destroy(boom, explosionLifetime);
            }

            if (burstShake != CameraShakeType.None)
                EventBus<CameraShakeRequestedEvent>.Raise(new CameraShakeRequestedEvent { Type = burstShake });

            Destroy(gameObject);
        }

        private void OnDestroy() => _sequence?.Kill();
    }
}
