using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace HeroTower.Map
{
    public class PowerDisplay : MonoBehaviour
    {
        [SerializeField] private TextMeshPro text;
        [SerializeField] private MeshRenderer textRenderer;
        [SerializeField] private SpriteRenderer bgSpriteRenderer;
        [SerializeField] private Sprite blueSprite;
        [SerializeField] private Sprite redSprite;

        [Header("Drain")]
        [SerializeField, Min(0.01f)] private float drainDuration = 0.15f;
        [SerializeField, Min(0.01f)] private float finalDrainDuration = 0.25f;
        [SerializeField, Min(0f)] private float drainColorReturnDuration = 0.15f;
        [SerializeField] private Color drainFlashColor = new(1f, 0.25f, 0.25f, 1f);
        [SerializeField, Min(0f)] private float drainPunch = 0.15f;
        [SerializeField, Min(0f)] private float finalDrainPunch = 0.3f;

        private Sequence _drainSequence;
        private bool _hasDrainBase;
        private Color _baseTextColor;
        private Vector3 _baseScale;

        public int TextOrderSorting => bgSpriteRenderer != null ? bgSpriteRenderer.sortingOrder + 3 : 3;
        
        private void Start() => ApplyTextSorting();

        // Start() không chạy trong edit mode → LevelPreviewEditorWindow gọi trực tiếp.
        public void ApplyTextSorting()
        {
            if (textRenderer != null)
            {
                textRenderer.sortingLayerName = GameConst.TextSortingLayer;
                textRenderer.sortingOrder = TextOrderSorting;
            }
        }

        public void SetLocalPosition(Vector3 localPosition)
        {
            transform.localPosition = localPosition;
        }

        public void SetSpriteBlue()
        {
            if(bgSpriteRenderer == null) return;
            if(bgSpriteRenderer.sprite == blueSprite) return;
            
            bgSpriteRenderer.sprite = blueSprite;
        }

        public void SetSpriteRed()
        {
            if(bgSpriteRenderer == null) return;
            if(bgSpriteRenderer.sprite == redSprite) return;
            
            bgSpriteRenderer.sprite = redSprite;
        }
        
        public void Show(string value, Vector3 localPosition)
        {
            if (text == null) return;
            StopDrain();
            transform.localPosition = localPosition;
            
            if(!gameObject.activeSelf) gameObject.SetActive(true);
            text.SetText(value);
        }
        
        public void Show(string value)
        {
            if (text == null) return;
            StopDrain();

            if(!gameObject.activeSelf) gameObject.SetActive(true);
            text.SetText(value);
        }

        public void PlayDrain(int fromValue, int toValue, bool isFinal, Func<int, string> format = null)
        {
            if (text == null || !gameObject.activeInHierarchy) return;

            StopDrain();
            if (!_hasDrainBase)
            {
                _baseTextColor = text.color;
                _baseScale = transform.localScale;
                _hasDrainBase = true;
            }

            format ??= DefaultFormat;
            var duration = isFinal ? finalDrainDuration : drainDuration;
            var punch = isFinal ? finalDrainPunch : drainPunch;
            var value = fromValue;
            text.SetText(format(value));
            text.color = drainFlashColor;

            _drainSequence = DOTween.Sequence()
                .Join(DOTween.To(() => value, x =>
                {
                    value = x;
                    text.SetText(format(x));
                }, toValue, duration).SetEase(Ease.OutCubic))
                .Join(transform.DOPunchScale(_baseScale * punch, duration, 6, 0.5f))
                .Append(DOTween.To(() => text.color, c => text.color = c, _baseTextColor, drainColorReturnDuration))
                .OnKill(RestoreDrainBase);
        }

        private static string DefaultFormat(int value) => value.ToString();

        private void StopDrain()
        {
            if (_drainSequence == null) return;

            var sequence = _drainSequence;
            _drainSequence = null;
            sequence.Kill();
        }

        private void RestoreDrainBase()
        {
            _drainSequence = null;
            if (!_hasDrainBase) return;

            text.color = _baseTextColor;
            transform.localScale = _baseScale;
        }

        private void OnDisable() => StopDrain();

        // Ẩn bằng renderer (không SetActive) để Show() cập nhật số giữa chừng không bật lại.
        public void SetRenderersVisible(bool visible)
        {
            _renderers ??= GetComponentsInChildren<Renderer>(true);
            foreach (var r in _renderers)
                if (r != null) r.enabled = visible;
        }

        private Renderer[] _renderers;

        public void Hide()
        {
            if (text == null) return;
            StopDrain();
            if(gameObject.activeSelf) gameObject.SetActive(false);
        }
    }
}
