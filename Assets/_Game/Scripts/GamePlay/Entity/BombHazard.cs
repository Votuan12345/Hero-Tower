using Cysharp.Text;
using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Player;
using Spine.Unity;
using System;
using System.Threading;
using TMPro;
using UnityEngine;

namespace HeroTower.Entities
{
    /// <summary>
    /// Qua bom gan san trong prefab Bomber (khong phai IMapEntity, khong qua pool rieng -
    /// song co dinh nhu child, giong idleArrow/moveArrow cua RangeEnemyEntity).
    /// Bomber goi Detonate() ngay sau khi OnDefeated; onResolved bao Bomber biet da xong de RequestDespawn that su.
    /// </summary>
    public class BombHazard : MonoBehaviour
    {
        [Header("Visual")]
        [SerializeField] private GameObject warningRoot;
        [SerializeField] private SpriteRenderer warningSprite;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private TMP_Text powerText;
        [SerializeField] private GameObject explosionVfx;
        [SerializeField] private GameObject shadowObj;
        [SerializeField] private SkeletonAnimation skeletonAnimation;
        [SerializeField] private Transform model;
        [SerializeField] private AudioClip explosionSfx;

        [Header("Warning Scale")]
        [Tooltip("Ban kinh ma warningSprite duoc author o scale = 1. Runtime scale = explosionRadius / referenceWarningRadius.")]
        [Min(0.1f)]
        [SerializeField] private float referenceWarningRadius = 3f;

        [Header("Timing")]
        [Tooltip("Delay sau khi VFX no truoc khi bao Bomber despawn, de VFX kip choi het.")]
        [Min(0f)]
        [SerializeField] private float postExplosionDelay = 0.5f;

        private CancellationTokenSource _bombCts;
        private WorldCounter _counter;
        private const string DieAnim = "die";
        private float radius = 0f;

        private void Awake()
        {
            if (countdownText != null)
                _counter = new WorldCounter(countdownText, tickInterval: 1f);

            HideAllVisuals();
        }

        public void Init()
        {
            StopTask();
            if (model != null) model.gameObject.SetActive(true);
            if (skeletonAnimation != null) SpineAnimationUtility.ResetForReuse(skeletonAnimation);

            this.radius = 0;

            HideAllVisuals();
        }

        private void OnDisable()
        {
            StopTask();
        }

        private void StopTask()
        {
            if(_bombCts != null)
            {
                _bombCts.Cancel();
                _bombCts?.Dispose();
                _bombCts = null;
            }

            _counter?.Stop();
        }

        private void HideAllVisuals()
        {
            if (warningRoot != null) warningRoot.SetActive(false);
            if (explosionVfx != null) explosionVfx.SetActive(false);
            if (shadowObj != null) shadowObj.SetActive(false);
            if (countdownText != null) countdownText.gameObject.SetActive(false);

            HidePowerText();
        }

        public UniTask PlayDieAsync(CancellationToken ct, float timeScale = 1f)
        {
            if (skeletonAnimation != null)
                skeletonAnimation.timeScale = timeScale;

            return SpineAnimationUtility.PlayOneShotAsync(skeletonAnimation, DieAnim, ct, nextAnimation: null);
        }

        public void Detonate(float radius, int damage, float delaySeconds, Action onResolved)
        {
            _bombCts?.Cancel();
            _bombCts?.Dispose();
            _bombCts = new CancellationTokenSource();

            this.radius = radius;

            if (powerText != null) powerText.SetText(damage);
            DetonateAsync(radius, damage, delaySeconds, onResolved, _bombCts.Token).Forget();
        }

        private async UniTaskVoid DetonateAsync(
            float radius,
            int damage,
            float delaySeconds,
            Action onResolved,
            CancellationToken ct)
        {
            try
            {
                ShowPowerText();
                ShowWarning(radius);
                shadowObj.SetActive(true);

                await PlayCountdownAsync(delaySeconds, ct);

                ApplyExplosionDamage(radius, damage);
                PlayExplosionVfx();

                if (postExplosionDelay > 0f)
                    await UniTask.Delay(TimeSpan.FromSeconds(postExplosionDelay), cancellationToken: ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            onResolved?.Invoke();
        }

        private void ShowPowerText()
        {
            if (powerText != null) powerText.gameObject.SetActive(true);
        }

        private void HidePowerText()
        {
            if (powerText != null) powerText.gameObject.SetActive(false);
        }

        private void ShowWarning(float radius)
        {
            warningRoot?.SetActive(true);
            if (countdownText != null) countdownText.gameObject.SetActive(true);

            if (warningSprite != null)
            {
                var scale = referenceWarningRadius > 0f ? radius / referenceWarningRadius : 1f;
                warningSprite.transform.localScale = Vector3.one * scale;
            }
        }

        private async UniTask PlayCountdownAsync(float delaySeconds, CancellationToken ct)
        {
            if (_counter == null)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(delaySeconds), cancellationToken: ct);
                return;
            }

            await _counter.Start(delaySeconds, 0f, CounterMode.CountDown, CounterUnit.Number);
            ct.ThrowIfCancellationRequested();
        }

        private void ApplyExplosionDamage(float radius, int damage)
        {
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null || damage <= 0)
                return;

            var distance = Vector3.Distance(transform.position, player.transform.position);

            if (distance <= radius)
                PlayerPendingDamageQueue.Enqueue(damage);
        }

        private void PlayExplosionVfx()
        {
            warningRoot?.SetActive(false);
            model.gameObject.SetActive(false);
            if (countdownText != null) countdownText.gameObject.SetActive(false);
            if (shadowObj != null) shadowObj.SetActive(false);

            AudioManager.Instance.PlaySFX(explosionSfx);

            HidePowerText();

            if (explosionVfx == null)
                return;

            explosionVfx.SetActive(true);
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if(radius != 0)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(transform.position, radius);
            }
        }

        public void ShowEditorPreview(float radius, int damage)
        {
            ShowPowerText();
            if (powerText != null) powerText.SetText(damage);

            ShowWarning(radius);
            if (countdownText != null) countdownText.text = Mathf.CeilToInt(radius > 0 ? radius : 0).ToString();
        }
#endif

    }
}