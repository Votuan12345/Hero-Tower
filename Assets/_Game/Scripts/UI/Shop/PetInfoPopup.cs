using HeroTower.Pet;
using TMPro;
using UnityEngine;

namespace HeroTower.UI
{
    // Tooltip mô tả talent: bám cạnh nút "!" của thẻ, viền sáng bao thẻ; bấm ra ngoài (exitButton phủ toàn màn) để đóng.
    public class PetInfoPopup : PopupUI
    {
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private RectTransform highlight;
        [SerializeField] private Vector2 highlightPadding = new(8f, 8f);
        [Tooltip("Lệch của góc trên-trái tooltip so với góc trên-phải nút \"!\"")]
        [SerializeField] private Vector2 anchorOffset = new(8f, 10f);
        [SerializeField] private Vector2 textPadding = new(40f, 36f);
        [SerializeField] private float minHeight = 140f;
        [SerializeField] private float screenMargin = 16f;

        private readonly Vector3[] _corners = new Vector3[4];

        public void Show(PetDataSO pet, RectTransform card, RectTransform infoAnchor)
        {
            if (pet == null || card == null) return;

            panel.SetActive(true);
            descriptionText.SetText(pet.talentDescription);

            var area = (RectTransform)main.parent;
            GetLocalRect(card, area, out var cardMin, out var cardMax);
            if (highlight != null)
            {
                highlight.localPosition = (cardMin + cardMax) * 0.5f;
                highlight.sizeDelta = cardMax - cardMin + highlightPadding * 2f;
            }

            LayoutTooltip(area, infoAnchor != null ? infoAnchor : card, pet.talentDescription);
            Show();
        }

        private void LayoutTooltip(RectTransform area, RectTransform anchor, string text)
        {
            var width = main.sizeDelta.x;
            var textSize = descriptionText.GetPreferredValues(text, width - textPadding.x, 0f);
            var height = Mathf.Max(minHeight, textSize.y + textPadding.y);
            main.pivot = new Vector2(0f, 1f);
            main.sizeDelta = new Vector2(width, height);

            GetLocalRect(anchor, area, out var anchorMin, out var anchorMax);
            var pos = new Vector2(anchorMax.x + anchorOffset.x, anchorMax.y + anchorOffset.y);

            var bounds = area.rect;
            pos.x = Mathf.Clamp(pos.x, bounds.xMin + screenMargin, bounds.xMax - screenMargin - width);
            pos.y = Mathf.Clamp(pos.y, bounds.yMin + screenMargin + height, bounds.yMax - screenMargin);
            main.localPosition = pos;
        }

        private void GetLocalRect(RectTransform target, RectTransform space, out Vector2 min, out Vector2 max)
        {
            target.GetWorldCorners(_corners);
            min = space.InverseTransformPoint(_corners[0]);
            max = space.InverseTransformPoint(_corners[2]);
        }
    }
}
