using Cysharp.Text;
using Cysharp.Threading.Tasks;
using HeroTower.Player;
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

        [Header("Warning Scale")]
        [Tooltip("Ban kinh ma warningSprite duoc author o scale = 1. Runtime scale = explosionRadius / referenceWarningRadius.")]
        [Min(0.1f)]
        [SerializeField] private float referenceWarningRadius = 3f;

        [Header("Timing")]
        [Tooltip("Delay sau khi VFX no truoc khi bao Bomber despawn, de VFX kip choi het.")]
        [Min(0f)]
        [SerializeField] private float postExplosionDelay = 0.5f;

        private CancellationTokenSource _bombCts;

        private void OnDisable()
        {
            _bombCts?.Cancel();
            _bombCts?.Dispose();
            _bombCts = null;

            warningRoot?.SetActive(false);
            explosionVfx?.SetActive(false);
            HidePowerText();
        }

        public void Detonate(float radius, int damage, float delaySeconds, Action onResolved)
        {
            _bombCts?.Cancel();
            _bombCts?.Dispose();
            _bombCts = new CancellationTokenSource();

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
            if(powerText != null) powerText?.gameObject.SetActive(false);
        }

        private void ShowWarning(float radius)
        {
            warningRoot?.SetActive(true);

            if (warningSprite != null)
            {
                var scale = referenceWarningRadius > 0f ? radius / referenceWarningRadius : 1f;
                warningSprite.transform.localScale = Vector3.one * scale;
            }
        }

        private async UniTask PlayCountdownAsync(float delaySeconds, CancellationToken ct)
        {
            var remaining = Mathf.Max(0, Mathf.CeilToInt(delaySeconds));

            while (remaining > 0)
            {
                UpdateCountdownText(remaining);
                await UniTask.Delay(TimeSpan.FromSeconds(1f), cancellationToken: ct);
                remaining--;
            }

            UpdateCountdownText(0);
        }

        private void UpdateCountdownText(int value)
        {
            if (countdownText != null)
                countdownText.text = value.ToString();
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

            if (explosionVfx == null)
                return;

            explosionVfx.SetActive(true);
        }
    }
}