using System;
using TMPro;
using UnityEngine;

namespace HeroTower.Map
{
    public class PowerDisplay : MonoBehaviour
    {
        [SerializeField] private TextMeshPro text;
        [SerializeField] private MeshRenderer textRenderer;
        
        private void Start()
        {
            if (textRenderer != null)
            {
                textRenderer.sortingLayerName = "Text";
                textRenderer.sortingOrder = 3;
            }
        }        

        public void SetPosition(Vector3 position)
        {
            transform.position = position;
        }
        
        public void Show(string value, Vector3 position)
        {
            if (text == null) return;
            transform.position = position;
            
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
