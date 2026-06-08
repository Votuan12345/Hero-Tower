using System.Collections.Generic;
using Cysharp.Text;
using DG.Tweening;
using HeroTower.Core;
using HeroTower.Events;
using TMPro;
using UnityEngine;

namespace HeroTower.UI
{
    [System.Serializable]
    public struct KeyItem
    {
        public GameObject keyOn;
        public GameObject keyOff;
    }
    
    public class KeyDisplay : MonoBehaviour
    {
        [SerializeField] private List<KeyItem> keyItems;

        private void OnEnable()
        {
            EventBus<KeyCountChangedEvent>.Subscribe(OnKeyCountChanged);
            Refresh();
        }

        private void OnDisable()
        {
            EventBus<KeyCountChangedEvent>.Unsubscribe(OnKeyCountChanged);
        }

        private void OnKeyCountChanged(KeyCountChangedEvent evt)
        {
            UpdateUI(evt.NewValue);
        }

        private void Refresh()
        {
            if (DataManager.Instance == null) return;
            UpdateUI(DataManager.Instance.GetKeyCollected());
        }

        private void UpdateUI(int value)
        {
            for (int i = 0; i < keyItems.Count; i++)
            {
                bool isOn = i < value;
                keyItems[i].keyOn.SetActive(isOn);
                keyItems[i].keyOff.SetActive(!isOn);
            }
        }
    }
}