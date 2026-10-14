using System;
using HeroTower.Relic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public readonly struct RelicCardData
    {
        public readonly RelicDataSO Relic;
        public readonly bool IsNew;
        public readonly string Description;

        public RelicCardData(RelicDataSO relic, bool isNew, string description)
        {
            Relic = relic;
            IsNew = isNew;
            Description = description;
        }
    }

    public class RelicCard : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private GameObject newBadge;
        [SerializeField] private Button button;

        private Action _onClick;

        private void Awake()
        {
            if (button != null)
                button.onClick.AddListener(HandleClick);
        }

        private void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(HandleClick);
        }

        public void Bind(RelicCardData data, Action onClick)
        {
            _onClick = onClick;

            var relic = data.Relic;
            if (icon != null)
            {
                icon.sprite = relic != null ? relic.icon : null;
                icon.enabled = icon.sprite != null;
            }

            if (nameText != null) nameText.SetText(relic != null ? relic.displayName : string.Empty);
            if (descriptionText != null) descriptionText.SetText(data.Description ?? string.Empty);
            if (newBadge != null) newBadge.SetActive(data.IsNew);
        }

        public void SetInteractable(bool interactable)
        {
            if (button != null)
                button.interactable = interactable;
        }

        private void HandleClick() => _onClick?.Invoke();
    }
}
