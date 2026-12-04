using System;
using DG.Tweening;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace HeroTower.UI
{
    public enum ShopTab
    {
        Pet,
        Coins,
        Skin
    }

    public class ShopPopup : PopupUI
    {
        private const float FadeDuration = 0.12f;

        [Serializable]
        private class TabEntry
        {
            public ShopTab tab;
            public Button button;
            public Image image;
            public GameObject panel;
        }

        [SerializeField] private ShopTab defaultTab = ShopTab.Pet;
        [SerializeField] private TabEntry[] tabs;
        [Tooltip("Ẩn khi mở shop chỉ một tab (vd. trong màn chơi)")]
        [SerializeField] private GameObject tabBar;
        [SerializeField] private Sprite activeTabSprite;
        [SerializeField] private Sprite inactiveTabSprite;
        [SerializeField] private ShopPetTab petTab;
        [SerializeField] private ShopSkinTab skinTab;

        private CanvasGroup _fadeGroup;
        private bool _isOpen;
        private bool _isClosing;
        private float _prevTimeScale = 1f;

        protected override void Awake()
        {
            base.Awake();
            if (!panel.TryGetComponent(out _fadeGroup))
                _fadeGroup = panel.AddComponent<CanvasGroup>();
            _fadeGroup.alpha = 0f;

            foreach (var entry in tabs)
            {
                var tab = entry.tab;
                entry.button.onClick.AddListener(() => HandleTabClicked(tab));
            }

            if (petTab != null)
            {
                var petFadeMaterial = Resources.Load<Material>("HeroTowerShopPetFade");
                foreach (var graphic in petTab.GetComponentsInChildren<SkeletonGraphic>(true))
                {
                    graphic.material = petFadeMaterial;
                    graphic.MeshGenerator.settings.canvasGroupCompatible = true;
                    graphic.MeshGenerator.settings.pmaVertexColors = false;
                }

                petTab.SetNotEnoughCoinsHandler(() => SelectTab(ShopTab.Coins));
            }

            if (skinTab != null)
                skinTab.SetNotEnoughCoinsHandler(() => SelectTab(ShopTab.Coins));
        }

        public override void Show(Action callback = null) => ShowTab(defaultTab, true, callback);

        public void ShowTab(ShopTab tab, bool allowTabSwitch = true, Action callback = null)
        {
            if (tabBar != null) tabBar.SetActive(allowTabSwitch);
            SelectTab(tab);
            if (_isOpen && !_isClosing) return;

            if (!_isOpen)
            {
                _isOpen = true;
                _prevTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }

            _isClosing = false;
            base.Show(callback);
            ResetScrolls();
        }

        private void ResetScrolls()
        {
            Canvas.ForceUpdateCanvases();
            foreach (var scroll in GetComponentsInChildren<ScrollRect>(true))
            {
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        public override void Hide(Action callback = null)
        {
            if (!_isOpen)
            {
                callback?.Invoke();
                return;
            }

            _isClosing = true;
            AnimateHide(callback);
        }

        protected override void AnimateShow(Action callback = null) => FadeTo(1f, () =>
        {
            _fadeGroup.interactable = true;
            OnShowComplete();
            callback?.Invoke();
        });

        protected override void AnimateHide(Action callback = null) => FadeTo(0f, () =>
        {
            _fadeGroup.blocksRaycasts = false;
            RestoreTimeScale();
            OnHideComplete();
            callback?.Invoke();
        });

        private void FadeTo(float alpha, Action onComplete)
        {
            StopAnimation();
            _canClick = false;
            _fadeGroup.interactable = false;
            _fadeGroup.blocksRaycasts = true;
            _mainTween = _fadeGroup.DOFade(alpha, FadeDuration)
                .SetEase(Ease.OutSine)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    _mainTween = null;
                    onComplete();
                });
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (_fadeGroup != null)
            {
                _fadeGroup.alpha = 0f;
                _fadeGroup.interactable = false;
                _fadeGroup.blocksRaycasts = false;
            }
            RestoreTimeScale();
        }

        private void RestoreTimeScale()
        {
            if (!_isOpen) return;

            _isOpen = false;
            _isClosing = false;
            Time.timeScale = _prevTimeScale;
        }

        private void HandleTabClicked(ShopTab tab)
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            SelectTab(tab);
        }

        private void SelectTab(ShopTab tab)
        {
            if (petTab != null) petTab.CloseInfo();

            foreach (var entry in tabs)
            {
                var active = entry.tab == tab;
                if (entry.panel != null) entry.panel.SetActive(active);
                if (entry.image != null) entry.image.sprite = active ? activeTabSprite : inactiveTabSprite;
            }
        }
    }
}
