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
        
        private void Start()
        {
            if (textRenderer != null)
            {
                textRenderer.sortingLayerName = GameConst.TextSortingLayer;
                textRenderer.sortingOrder = bgSpriteRenderer.sortingOrder + 3;
            }
        }        

        public void SetLocalPosition(Vector3 localPosition)
        {
            transform.localPosition = localPosition;
        }
        
        public void SetSpriteBlue() => bgSpriteRenderer.sprite = blueSprite;
        public void SetSpriteRed() => bgSpriteRenderer.sprite = redSprite;
        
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

        public void Hide()
        {
            if (text == null) return;
            gameObject.SetActive(false);
        }
    }
}
