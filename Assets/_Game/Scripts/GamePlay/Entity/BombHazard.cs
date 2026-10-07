using Cysharp.Text;
using Cysharp.Threading.Tasks;
using Game.Core;
using HeroTower.Core;
using HeroTower.Events;
using HeroTower.Map;
using HeroTower.Player;
using HeroTower.Relic;
using HeroTower.Shared;
using Spine.Unity;
using System;
using System.Threading;
using TMPro;
using Unity.VisualScripting;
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
        [SerializeField] private Transform coolDownRoot;
        [SerializeField] private GameObject warningRoot;
        [SerializeField] private SpriteRenderer warningSprite;
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private TMP_Text powerText;
        [SerializeField] private GameObject explosionVfx;
        [SerializeField] private GameObject shadowObj;
        [SerializeField] private SkeletonAnimation skeletonAnimation;
        [SerializeField] private Transform model;
        [SerializeField] private AudioClip explosionSfx;
        [SerializeField] private Transform modelEnemy;

        [Header("Relic (Boom Master)")]
        [Tooltip("Nen chu Power cua bom. De trong = khong doi nen.")]
        [SerializeField] private SpriteRenderer powerBg;
        [Tooltip("Nen khi bom cong Power (Boom Master). De trong = giu nen goc.")]
        [SerializeField] private Sprite positiveBgSprite;
        [Tooltip("Mau chu khi bom cong Power (Boom Master).")]
        [SerializeField] private Color positiveTextColor = new(0.3f, 1f, 0.3f, 1f);

        [Header("Warning Scale")]
        [Tooltip("Ban kinh TRUC DAI (X) ma warningSprite duoc author o scale = 1. Runtime scale = explosionRadius / referenceWarningRadius. Truc Y tu suy ra theo EllipseAspectRatio.")]
        [Min(0.1f)]
        [SerializeField] private float referenceWarningRadius = 3f;

        // Ty le truc Y/X theo dung art warning hien tai (364x224) � single source of truth,
        // dung chung cho ca damage detect (runtime) va ring preview (editor tool).
        public const float EllipseAspectRatio = 224f / 364f;

        [Header("Timing")]
        [Tooltip("Delay sau khi VFX no truoc khi bao Bomber despawn, de VFX kip choi het.")]
        [Min(0f)]
        [SerializeField] private float postExplosionDelay = 0.5f;

        private CancellationTokenSource _bombCts;
        private WorldCounter _counter;
        private const string DieAnim = "die";
        private float radius = 0f;
        private int _damage;
        private bool _isTracked;
        private Sprite _defaultBgSprite;
        private Color _defaultTextColor = Color.white;

        private void Awake()
        {
            if (powerText != null)
                _defaultTextColor = powerText.color;

            if (powerBg != null)
                _defaultBgSprite = powerBg.sprite;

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
            NoFlipText(countdownText);
            NoFlipText(powerText);
        }

        private void OnDisable()
        {
            StopTask();
        }

        private void StopTask()
        {
            EndTracking();

            if (_bombCts != null)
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
            if (coolDownRoot != null) coolDownRoot.gameObject.SetActive(false);

            HidePowerText();
        }

        private void NoFlipText(TMP_Text text)
        {
            if (text != null && modelEnemy != null)
            {
                var dir = modelEnemy.transform.localScale.x > 0 ? 1 : -1;

                var scaleTxt = text.transform.localScale;
                scaleTxt.x = Mathf.Abs(scaleTxt.x) * dir;

                text.transform.localScale = scaleTxt;
            }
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

            NoFlipText(countdownText);
            NoFlipText(powerText);

            this.radius = radius;

            _damage = damage;
            RefreshPowerText();
            BeginTracking();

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
                coolDownRoot.gameObject.SetActive(true);

                await PlayCountdownAsync(delaySeconds, ct);

                EndTracking();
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

        // Bom dang dem nguoc: van tinh mechanic Bomb (Boom Master eligible) va doi text khi nhan relic.
        private void BeginTracking()
        {
            if (_isTracked) return;
            _isTracked = true;

            EventBus<RelicAcquiredEvent>.Subscribe(HandleRelicAcquired);

            var map = MapController.Current;
            if (map != null)
                map.ContentTracker.Register(this, RelicMechanic.Bomb);
        }

        private void EndTracking()
        {
            if (!_isTracked) return;
            _isTracked = false;

            EventBus<RelicAcquiredEvent>.Unsubscribe(HandleRelicAcquired);

            var map = MapController.Current;
            if (map != null)
                map.ContentTracker.Unregister(this);
        }

        private void HandleRelicAcquired(RelicAcquiredEvent evt) => RefreshPowerText();

        // Boom Master: delta duong -> "+d" + nen positive.
        private void RefreshPowerText()
        {
            var delta = ResolveBombDelta(_damage);

            if (powerText != null)
            {
                powerText.SetText(delta > 0 ? ZString.Concat("+", delta) : ZString.Concat("-", -delta));
                powerText.color = delta > 0 ? positiveTextColor : _defaultTextColor;
            }

            if (powerBg != null)
                powerBg.sprite = delta > 0 && positiveBgSprite != null ? positiveBgSprite : _defaultBgSprite;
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

            await _counter.Start(delaySeconds, 0f, CounterMode.CountDown, CounterUnit.TimeMMSS);
            ct.ThrowIfCancellationRequested();
        }

        private void ApplyExplosionDamage(float radius, int damage)
        {
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null || damage <= 0)
                return;

            var radiusX = radius;
            var radiusY = radius * EllipseAspectRatio;
            if (radiusX <= 0f || radiusY <= 0f)
                return;

            var delta = player.transform.position - transform.position;
            var normalized = (delta.x * delta.x) / (radiusX * radiusX) + (delta.y * delta.y) / (radiusY * radiusY);

            // Tính lại lúc nổ: relic có thể được chọn giữa countdown.
            if (normalized <= 1f)
                PlayerPendingDamageQueue.EnqueueDelta(ResolveBombDelta(damage));
        }

        private static int ResolveBombDelta(int damage) =>
            RelicManager.Instance != null ? RelicManager.Instance.PreviewBombDelta(-damage) : -damage;

        private void PlayExplosionVfx()
        {
            warningRoot?.SetActive(false);
            model.gameObject.SetActive(false);
            if(coolDownRoot != null) coolDownRoot.gameObject.SetActive(false);
            if (shadowObj != null) shadowObj.SetActive(false);

            AudioManager.Instance.PlaySFX(explosionSfx);
            GameManager.Instance.PlayShake(CameraShakeType.Skill);

            HidePowerText();

            if (explosionVfx == null)
                return;

            explosionVfx.SetActive(true);
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (radius != 0)
            {
                var prevMatrix = UnityEditor.Handles.matrix;
                UnityEditor.Handles.matrix = Matrix4x4.TRS(
                transform.position, Quaternion.identity, new Vector3(1f, EllipseAspectRatio, 1f));

                UnityEditor.Handles.color = Color.red;
                UnityEditor.Handles.DrawWireDisc(Vector3.zero, Vector3.forward, radius);

                UnityEditor.Handles.matrix = prevMatrix;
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