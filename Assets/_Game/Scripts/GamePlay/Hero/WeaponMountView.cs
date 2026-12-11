using DG.Tweening;
using HeroTower.Player;
using UnityEngine;

namespace HeroTower.Hero
{
    // Hình vật cưỡi của vũ khí (vd. mây Khỉ). Chỉ nghe PlayerSpineAnimator, không đụng gameplay.
    public class WeaponMountView : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private SpriteRenderer sprite;
        [Tooltip("Order = order của hero + offset (dương = vẽ đè chân).")]
        [SerializeField] private int sortingOffset = 1;
        [Tooltip("Bật khi đang bay (vd. trail).")]
        [SerializeField] private GameObject flyOnly;

        [Header("Căn chỉnh (sửa được lúc Play, cộng thêm vào transform gốc của Visual)")]
        [Tooltip("Dời vật cưỡi so với chân hero (local). y âm = vật cưỡi thấp xuống = hero như cao lên.")]
        [SerializeField] private Vector3 visualOffset;
        [SerializeField, Min(0.01f)] private float visualScale = 1f;

        [Header("Lên / xuống")]
        [SerializeField] private GameObject puffPrefab;
        [SerializeField] private Vector3 puffLocalOffset;
        [SerializeField, Min(0f)] private float puffScale = 0.5f;
        [SerializeField, Min(0f)] private float showDuration = 0.22f;
        [SerializeField, Min(0f)] private float hideDuration = 0.15f;

        [Header("Nhấp nhô khi bay (local)")]
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField, Min(0.01f)] private float bobPeriod = 1.2f;

        private PlayerSpineAnimator _animator;
        private MeshRenderer _heroRenderer;
        private Vector3 _visualBasePosition;
        private Vector3 _visualBaseScale;
        private Tween _scaleTween;
        private bool _mounted = true;
        private bool _airborne;
        private float _bobTime;
        private bool _hasBase;

        private void Awake()
        {
            CaptureBase();
            ApplyLayout();
        }

        // Instantiate dưới hero đang inactive thì Bind chạy trước Awake: phải chốt transform gốc trước khi chỉnh scale.
        private void CaptureBase()
        {
            if (_hasBase) return;
            if (visual == null) visual = transform;
            _visualBasePosition = visual.localPosition;
            _visualBaseScale = visual.localScale;
            _hasBase = true;
        }

        public void Bind(PlayerSpineAnimator animator)
        {
            CaptureBase();
            Unbind();
            _animator = animator;
            if (_animator == null) return;

            _heroRenderer = _animator.MainRenderer as MeshRenderer;
            _animator.MountChanged += HandleMountChanged;
            _animator.AirborneChanged += HandleAirborneChanged;
            ApplyMounted(_animator.IsMounted, animate: false);
            HandleAirborneChanged(_animator.IsAirborne);
        }

        private void OnDestroy()
        {
            Unbind();
            _scaleTween?.Kill();
        }

        private void Unbind()
        {
            if (_animator == null) return;
            _animator.MountChanged -= HandleMountChanged;
            _animator.AirborneChanged -= HandleAirborneChanged;
            _animator = null;
        }

        private void HandleMountChanged(bool mounted) => ApplyMounted(mounted, animate: true);

        private void HandleAirborneChanged(bool airborne)
        {
            _airborne = airborne;
            if (!airborne) _bobTime = 0f;
            RefreshFlyOnly();
        }

        private void ApplyMounted(bool mounted, bool animate)
        {
            _mounted = mounted;
            _scaleTween?.Kill();
            RefreshFlyOnly();

            if (animate) SpawnPuff();

            if (!animate)
            {
                visual.gameObject.SetActive(mounted);
                visual.localScale = BaseScale;
                return;
            }

            if (mounted)
            {
                visual.gameObject.SetActive(true);
                visual.localScale = BaseScale * 0.3f;
                _scaleTween = visual.DOScale(BaseScale, showDuration).SetEase(Ease.OutBack).SetLink(gameObject);
            }
            else
            {
                _scaleTween = visual.DOScale(BaseScale * 0.2f, hideDuration).SetEase(Ease.InQuad).SetLink(gameObject)
                    .OnComplete(() =>
                    {
                        visual.gameObject.SetActive(false);
                        visual.localScale = BaseScale;
                    });
            }
        }

        private void RefreshFlyOnly()
        {
            if (flyOnly != null) flyOnly.SetActive(_mounted && _airborne);
        }

        private void SpawnPuff()
        {
            if (puffPrefab == null) return;
            var puff = Instantiate(puffPrefab, transform.TransformPoint(puffLocalOffset), Quaternion.Euler(0f, 90f, 0f));
            puff.transform.localScale = Vector3.one * puffScale;
            Destroy(puff, 2f);
        }

        private void LateUpdate()
        {
            if (sprite != null && _heroRenderer != null)
            {
                var layerId = _heroRenderer.sortingLayerID;
                var order = _heroRenderer.sortingOrder + sortingOffset;
                if (sprite.sortingLayerID != layerId) sprite.sortingLayerID = layerId;
                if (sprite.sortingOrder != order) sprite.sortingOrder = order;
            }

            if (_mounted && _airborne)
            {
                _bobTime += Time.deltaTime;
                var position = BasePosition;
                position.y += Mathf.Sin(_bobTime * Mathf.PI * 2f / bobPeriod) * bobAmplitude;
                visual.localPosition = position;
            }
            else if (visual.localPosition != BasePosition)
            {
                visual.localPosition = BasePosition;
            }
        }

        private Vector3 BasePosition => _visualBasePosition + visualOffset;
        private Vector3 BaseScale => _visualBaseScale * visualScale;

        private void ApplyLayout()
        {
            if (visual == null || !_hasBase) return;
            visual.localPosition = BasePosition;
            if (_scaleTween == null || !_scaleTween.IsActive()) visual.localScale = BaseScale;
        }

        // Sửa offset/scale trong Inspector lúc Play thấy ngay
        private void OnValidate()
        {
            if (Application.isPlaying && visual != null) ApplyLayout();
        }
    }
}
