using System;
using System.Collections.Generic;
using HeroTower.Relic;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    // Không có nút Close, tap ngoài không đóng (spec §11.2). Game dừng (timeScale 0) khi mở.
    public class RelicChoosePopup : PopupUI
    {
        [Header("Cards")]
        [RequiredListLength(RelicRoller.ChoiceCount)]
        [SerializeField] private RelicCard[] cards = new RelicCard[RelicRoller.ChoiceCount];

        [Header("Reroll")]
        [SerializeField] private Button coinRerollButton;
        [SerializeField] private TextMeshProUGUI coinCostText;
        [SerializeField] private Button adRerollButton;

        private Action<int> _onPick;
        private Action _onReroll;
        private bool _isBusy;

        protected override void Awake()
        {
            base.Awake();

            if (coinRerollButton != null) coinRerollButton.onClick.AddListener(HandleRerollClicked);
            if (adRerollButton != null) adRerollButton.onClick.AddListener(HandleRerollClicked);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();

            if (coinRerollButton != null) coinRerollButton.onClick.RemoveListener(HandleRerollClicked);
            if (adRerollButton != null) adRerollButton.onClick.RemoveListener(HandleRerollClicked);
        }

        public void Setup(IReadOnlyList<RelicCardData> cardData, RerollOption reroll, int coinCost,
            Action<int> onPick, Action onReroll)
        {
            _onPick = onPick;
            _onReroll = onReroll;

            if (coinCostText != null)
                coinCostText.SetText(coinCost.ToString());

            Refresh(cardData, reroll);
        }

        public void Refresh(IReadOnlyList<RelicCardData> cardData, RerollOption reroll)
        {
            _isBusy = false;

            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                if (card == null) continue;

                bool hasData = cardData != null && i < cardData.Count;
                card.gameObject.SetActive(hasData);
                if (!hasData) continue;

                int index = i;
                card.Bind(cardData[i], () => HandlePick(index));
                card.SetInteractable(true);
            }

            if (coinRerollButton != null)
            {
                coinRerollButton.gameObject.SetActive(reroll == RerollOption.Coin);
                coinRerollButton.interactable = true;
            }

            if (adRerollButton != null)
            {
                adRerollButton.gameObject.SetActive(reroll is RerollOption.CoinFallbackAd or RerollOption.Ad);
                adRerollButton.interactable = true;
            }
        }

        public override void Show(Action callback = null)
        {
            Time.timeScale = 0f;
            base.Show(callback);
        }

        public override void Hide(Action callback = null)
        {
            _isBusy = false;
            base.Hide(callback);
            Time.timeScale = 1f;
        }

        private void HandlePick(int index)
        {
            if (!_canClick || _isBusy) return;
            _isBusy = true;

            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            _onPick?.Invoke(index);
        }

        private void HandleRerollClicked()
        {
            if (!_canClick || _isBusy) return;
            _isBusy = true;

            SetAllInteractable(false);
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            _onReroll?.Invoke();
        }

        private void SetAllInteractable(bool interactable)
        {
            for (int i = 0; i < cards.Length; i++)
                cards[i]?.SetInteractable(interactable);

            if (coinRerollButton != null) coinRerollButton.interactable = interactable;
            if (adRerollButton != null) adRerollButton.interactable = interactable;
        }
    }
}
