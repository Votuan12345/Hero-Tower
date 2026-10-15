using System;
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
            transform.localPosition = localPosition;
            
            if(!gameObject.activeSelf) gameObject.SetActive(true);
            text.SetText(value);
        }
        
        public void Show(string value)
        {
            if (text == null) return;
            
            if(!gameObject.activeSelf) gameObject.SetActive(true);
            text.SetText(value);
        }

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
            if(gameObject.activeSelf) gameObject.SetActive(false);
        }
    }
}
