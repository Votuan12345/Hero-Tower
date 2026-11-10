using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Events;
using UnityEngine;

namespace HeroTower.UI
{
    // Con của Player: vòng Energy dưới chân (SpriteRenderer + Shader Graph "EnergyRing") + tooltip "MAX RELIC".
    // Shader đọc _Fill (0..1) và _UVRect (vùng sprite trong texture/atlas) qua MaterialPropertyBlock.
    public class EnergyRingView : MonoBehaviour
    {
        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly int UVRectId = Shader.PropertyToID("_UVRect");

        [SerializeField] private SpriteRenderer fillRenderer;
        [SerializeField, Min(0f)] private float fillTweenDuration = 0.25f;
        [SerializeField] private GameObject maxTooltip;
        [SerializeField, Min(0f)] private float tooltipDuration = 1.5f;

        private MaterialPropertyBlock _block;
        private CancellationTokenSource _tooltipCts;
        private Tween _fillTween;
        private float _fill;
        private bool _systemEnabled;
        private bool _introHidden;
        private readonly System.Collections.Generic.List<Renderer> _ringRenderers = new();

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            ApplyUVRect();

            // Renderer của vòng (bỏ tooltip) — ẩn bằng renderer để component vẫn nhận event.
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (maxTooltip != null && r.transform.IsChildOf(maxTooltip.transform)) continue;
                _ringRenderers.Add(r);
            }
        }

        private void OnEnable()
        {
            EventBus<RelicEnergyChangedEvent>.Subscribe(HandleEnergyChanged);
            EventBus<RelicMaxTooltipEvent>.Subscribe(HandleMaxTooltip);
            EventBus<RelicSystemStateChangedEvent>.Subscribe(HandleSystemStateChanged);
            EventBus<RelicIntroVisibilityChangedEvent>.Subscribe(HandleIntroVisibilityChanged);

            if (maxTooltip != null) maxTooltip.SetActive(false);
            _systemEnabled = RelicManager.Instance != null && RelicManager.Instance.IsSystemEnabled;
            RefreshRingVisible();

            var run = RelicManager.Instance != null ? RelicManager.Instance.Run : null;
            SetFillImmediate(ToFill(run != null ? run.Energy : 0, run != null ? run.MaxEnergy : 1));
        }

        private void OnDisable()
        {
            EventBus<RelicEnergyChangedEvent>.Unsubscribe(HandleEnergyChanged);
            EventBus<RelicMaxTooltipEvent>.Unsubscribe(HandleMaxTooltip);
            EventBus<RelicSystemStateChangedEvent>.Unsubscribe(HandleSystemStateChanged);
            EventBus<RelicIntroVisibilityChangedEvent>.Unsubscribe(HandleIntroVisibilityChanged);

            _fillTween?.Kill();
            _fillTween = null;
            CancelTooltip();
            if (maxTooltip != null) maxTooltip.SetActive(false);
        }

        // GD: level dưới 2 phase không có relic → ẩn vòng.
        private void HandleSystemStateChanged(RelicSystemStateChangedEvent evt)
        {
            _systemEnabled = evt.Enabled;
            RefreshRingVisible();
        }

        // Relic Intro: ẩn tạm vòng (không đè ngôi sao/VFX), bật lại khi intro xong / huỷ.
        private void HandleIntroVisibilityChanged(RelicIntroVisibilityChangedEvent evt)
        {
            _introHidden = evt.Hidden;
            RefreshRingVisible();
        }

        private void RefreshRingVisible()
        {
            var visible = _systemEnabled && !_introHidden;
            foreach (var r in _ringRenderers)
                if (r != null) r.enabled = visible;
        }

        private void HandleEnergyChanged(RelicEnergyChangedEvent evt)
        {
            float target = ToFill(evt.Energy, evt.Max);
            _fillTween?.Kill();

            // Về 0 (vừa chọn relic) thì reset ngay, tăng thì tween.
            if (target <= 0f || fillTweenDuration <= 0f)
            {
                SetFillImmediate(target);
                return;
            }

            _fillTween = DOTween.To(() => _fill, SetFillImmediate, target, fillTweenDuration)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true);
        }

        private static float ToFill(int energy, int max) => max > 0 ? Mathf.Clamp01((float)energy / max) : 0f;

        private void SetFillImmediate(float fill)
        {
            _fill = fill;
            if (fillRenderer == null) return;

            fillRenderer.GetPropertyBlock(_block);
            _block.SetFloat(FillId, fill);
            fillRenderer.SetPropertyBlock(_block);
        }

        // UV0 của sprite trong atlas không chạy 0..1 → shader cần vùng sprite để tính tâm elip.
        private void ApplyUVRect()
        {
            if (fillRenderer == null || fillRenderer.sprite == null) return;

            var sprite = fillRenderer.sprite;
            var uvs = sprite.uv;
            var min = uvs[0];
            var max = uvs[0];
            for (int i = 1; i < uvs.Length; i++)
            {
                min = Vector2.Min(min, uvs[i]);
                max = Vector2.Max(max, uvs[i]);
            }

            fillRenderer.GetPropertyBlock(_block);
            _block.SetVector(UVRectId, new Vector4(min.x, min.y, max.x - min.x, max.y - min.y));
            fillRenderer.SetPropertyBlock(_block);
        }

        private void HandleMaxTooltip(RelicMaxTooltipEvent evt)
        {
            if (maxTooltip == null) return;

            CancelTooltip();
            _tooltipCts = new CancellationTokenSource();
            ShowTooltipAsync(_tooltipCts.Token).Forget();
        }

        private async UniTaskVoid ShowTooltipAsync(CancellationToken ct)
        {
            maxTooltip.SetActive(true);
            try
            {
                await UniTask.Delay(System.TimeSpan.FromSeconds(tooltipDuration), ignoreTimeScale: true, cancellationToken: ct);
            }
            catch (System.OperationCanceledException)
            {
                return;
            }

            maxTooltip.SetActive(false);
        }

        private void CancelTooltip()
        {
            _tooltipCts?.Cancel();
            _tooltipCts?.Dispose();
            _tooltipCts = null;
        }
    }
}
