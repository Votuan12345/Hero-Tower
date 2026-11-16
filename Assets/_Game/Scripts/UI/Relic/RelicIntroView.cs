using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Player;
using HeroTower.Relic;
using UnityEngine;

namespace HeroTower.UI
{
    // Relic Intro (phase 1, level ≥2 phase): ngôi sao (object world, kèm VFX) hiện tại nút tab Relic → bay lên đầu player
    // → bật VFX player → chờ → bay về nút → thu nhỏ, tắt. Vị trí nút đổi UI → world mỗi lần dùng (đúng mọi tỉ lệ màn hình).
    public class RelicIntroView : MonoBehaviour, IRelicIntroPresenter
    {
        [SerializeField] private Transform star;
        [SerializeField] private RelicTabButton tabButton;
        [Tooltip("Điểm UI ngôi sao xuất phát / thu về. Trống = tâm nút tab.")]
        [SerializeField] private RectTransform tabPoint;
        [Tooltip("Canvas chứa nút tab (Overlay → không cần camera UI).")]
        [SerializeField] private Canvas uiCanvas;
        [Tooltip("Camera gameplay. Trống = Camera.main.")]
        [SerializeField] private UnityEngine.Camera worldCamera;
        [Tooltip("Lệch thêm so với HeadAnchor của player.")]
        [SerializeField] private Vector3 headOffset;

        [Header("Timing (unscaled)")]
        [SerializeField, Min(0f)] private float appearDuration = 0.25f;
        [SerializeField, Min(0f)] private float flyUpDuration = 0.5f;
        [SerializeField, Min(0f)] private float vfxHoldDuration = 0.8f;
        [SerializeField, Min(0f)] private float flyBackDuration = 0.45f;
        [SerializeField, Min(0f)] private float disappearDuration = 0.2f;
        [SerializeField] private Ease flyUpEase = Ease.OutCubic;
        [SerializeField] private Ease flyBackEase = Ease.InCubic;

        private Vector3 _starScale = Vector3.one;
        private Sequence _sequence;
        private RelicManager _relicManager;

        public bool CanPlay => star != null && tabButton != null;

        private void Awake()
        {
            if (star == null) return;

            _starScale = star.localScale;
            star.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            _relicManager = RelicManager.Instance;
            if (_relicManager != null) _relicManager.SetIntroPresenter(this);
        }

        private void OnDisable()
        {
            if (_relicManager != null) _relicManager.ClearIntroPresenter(this);
            _relicManager = null;
            KillSequence();
            if (star != null) star.gameObject.SetActive(false);
        }

        public async UniTask PlayAsync(PlayerController player, CancellationToken token)
        {
            if (!CanPlay || player == null) return;

            KillSequence();
            player.SetRelicIntroHidden(true);

            var vfx = player.RelicIntroVfx;

            try
            {
                // 1. Hiện tại nút: scale 0 → 1.
                star.position = TabWorldPosition(player);
                star.localScale = Vector3.zero;
                star.gameObject.SetActive(true);
                await RunAsync(star.DOScale(_starScale, appearDuration).SetEase(Ease.OutBack), token);

                // 2. Bay lên đầu player.
                var headPosition = player.HeadAnchor.position + headOffset;
                headPosition.z = star.position.z;
                await RunAsync(star.DOMove(headPosition, flyUpDuration).SetEase(flyUpEase), token);

                // 3. VFX player + chờ.
                if (vfx != null)
                {
                    vfx.SetActive(false);
                    vfx.SetActive(true);
                }

                await UniTask.Delay(System.TimeSpan.FromSeconds(vfxHoldDuration), ignoreTimeScale: true, cancellationToken: token);

                // 4. Bay về nút (tính lại vị trí lúc này) + thu nhỏ, tắt.
                await RunAsync(star.DOMove(TabWorldPosition(player), flyBackDuration).SetEase(flyBackEase), token);
                await RunAsync(star.DOScale(Vector3.zero, disappearDuration).SetEase(Ease.InBack), token);
            }
            finally
            {
                KillSequence();
                if (star != null) star.gameObject.SetActive(false);
                if (vfx != null) vfx.SetActive(false);
                if (player != null) player.SetRelicIntroHidden(false);
            }
        }

        private async UniTask RunAsync(Tween tween, CancellationToken token)
        {
            _sequence = DOTween.Sequence().SetUpdate(true).Append(tween);
            await _sequence.ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, token);
            _sequence = null;
        }

        // Nút tab (UI) → màn hình → world, cùng mặt phẳng (z) với player.
        private Vector3 TabWorldPosition(PlayerController player)
        {
            var camera = worldCamera != null ? worldCamera : UnityEngine.Camera.main;
            var uiCamera = uiCanvas != null && uiCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? uiCanvas.worldCamera : null;
            var point = tabPoint != null ? tabPoint : (RectTransform)tabButton.transform;
            var screen = RectTransformUtility.WorldToScreenPoint(uiCamera, point.TransformPoint(point.rect.center));

            if (camera == null) return player.HeadAnchor.position;

            var playerPosition = player.transform.position;
            var depth = Vector3.Dot(playerPosition - camera.transform.position, camera.transform.forward);
            var world = camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
            world.z = playerPosition.z;
            return world;
        }

        private void KillSequence()
        {
            _sequence?.Kill();
            _sequence = null;
        }
    }
}
