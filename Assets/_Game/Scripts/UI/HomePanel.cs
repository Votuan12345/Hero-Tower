using Cysharp.Threading.Tasks;
using DG.Tweening;
using Game.Core;
using HeroTower.Core;
using HeroTower.Events;
using Spine;
using Spine.Unity;
using System;
using System.Collections.Generic;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Sequence = DG.Tweening.Sequence;

namespace HeroTower.UI
{
    public class HomePanel : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingButton;
        [SerializeField] private Button relicBookButton;
        [SerializeField] private Button petButton;
        [SerializeField] private Button heroButton;
        [Tooltip("Chấm noti trên nút Book: còn relic đã mở khoá mà chưa xem.")]
        [SerializeField] private GameObject relicBookNoti;
        [SerializeField] private RectTransform parentButton;
        [SerializeField] private TextMeshProUGUI levelTxt;
        [SerializeField] private SkeletonGraphic skeletonAnimation;
        [SerializeField] private ThemeProgressBar themeProgressBar;

        [Header("Ads Offer Buttons")]
        [SerializeField] private Button removeAdsButton;
        [SerializeField] private Button videoMeterButton;

        [Header("Tweening")] 
        [SerializeField] private bool isSantoAnim;
        [SerializeField] private float delaySantoAnim = 10f;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float duration = 0.3f;
        [Tooltip("Các UI trượt ngang khi vào Home (avatar, setting, remove ads, video meter...).")]
        [SerializeField] private List<SlideItem> slideItems = new();

        [Header("Marketing QA")]
        [SerializeField] private Button hiddenUIButton;
        [SerializeField] private List<GameObject> cleanModeHideRoots = new();

        private const string AnimIdle = "idle";
        private const string AnimSanto = "unarmed_attacks_2/unarmed_attacks_2_3";

        private CancellationTokenSource _cts;
        private Sequence _sequence;
        private bool _isSetupDemo;
        private bool _isHiddenUI = false;

        private void Start()
        {
            startButton.onClick.AddListener(OnClickStart);
            settingButton.onClick.AddListener(OnClickSetting);
            relicBookButton?.onClick.AddListener(OnClickRelicBook);
            if (petButton != null) petButton.onClick.AddListener(OnClickPet);
            if (heroButton != null) heroButton.onClick.AddListener(OnClickHero);

            if (hiddenUIButton != null)
            {
                hiddenUIButton.gameObject.SetActive(QaToolController.IsEnabled);
                hiddenUIButton.onClick.AddListener(OnClickHiddenUI);
            }

            removeAdsButton?.onClick.AddListener(OnClickRemoveAdsOffer);
            videoMeterButton?.onClick.AddListener(OnClickVideoMeterOffer);
            RefreshAdsOfferButtons();
        }

        private void OnEnable()
        {
            StartAnimation();
            EventBus<QaChangeLevelEvent>.Subscribe(OnQaChangeLevel);
            EventBus<RemoveAdsPurchasedEvent>.Subscribe(HandleRemoveAdsPurchased);
            EventBus<RelicBookSeenChangedEvent>.Subscribe(HandleRelicBookSeenChanged);
            RefreshRelicBookNoti(DataManager.Instance != null && DataManager.Instance.HasUnseenRelic);

            if (!_isSetupDemo)
            {
                _isSetupDemo = true;
                SetupCharacterDemo();
            }

            if (_isHiddenUI)
            {
                _isHiddenUI = false;
                SetMarketingCleanMode(false);
            }

            if (isSantoAnim) LoopCharacterAnimation();
            else PlayIdle();
        }

        private void OnDisable()
        {
            StopAnimation();
            StopTask();

            EventBus<QaChangeLevelEvent>.Unsubscribe(OnQaChangeLevel);
            EventBus<RemoveAdsPurchasedEvent>.Unsubscribe(HandleRemoveAdsPurchased);
            EventBus<RelicBookSeenChangedEvent>.Unsubscribe(HandleRelicBookSeenChanged);
        }

        private void OnClickStart()
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);

            var levelId = DataManager.Instance != null
                ? DataManager.Instance.PlayerData.CurrentLevelId
                : 0;

            GameManager.Instance?.LoadLevel(levelId);
        }

        private void OnClickSetting()
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            UIManager.Instance?.ShowSettingPopup();
        }

        // Relic Book luôn hiện ở Home (kể cả khi chưa mở khoá relic nào → toàn ô "?").
        private void OnClickRelicBook()
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            UIManager.Instance?.ShowRelicBook();
        }

        private void OnClickHero()
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            UIManager.Instance?.ShowHeroSelectPopup();
        }

        private void OnClickPet()
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            UIManager.Instance?.ShowShop(ShopTab.Coins);
        }

        private void HandleRelicBookSeenChanged(RelicBookSeenChangedEvent evt) => RefreshRelicBookNoti(evt.HasUnseen);

        private void RefreshRelicBookNoti(bool hasUnseen)
        {
            if (relicBookNoti != null) relicBookNoti.SetActive(hasUnseen);
        }

        private void OnClickHiddenUI()
        {
            _isHiddenUI = !_isHiddenUI;
            SetMarketingCleanMode(_isHiddenUI);
        }

        public void SetMarketingCleanMode(bool hidden)
        {
            foreach (var go in cleanModeHideRoots)
            {
                if (go != null) go.SetActive(!hidden);
            }
        }

        private void OnDestroy()
        {
            startButton.onClick.RemoveListener(OnClickStart);
            settingButton.onClick.RemoveListener(OnClickSetting);
            relicBookButton?.onClick.RemoveListener(OnClickRelicBook);
            if (petButton != null) petButton.onClick.RemoveListener(OnClickPet);
            if (heroButton != null) heroButton.onClick.RemoveListener(OnClickHero);
            hiddenUIButton?.onClick.RemoveListener(OnClickHiddenUI);
        }

        public void SetLevelTxt(int levelId)
        {
            levelTxt.SetText("Level " + (levelId + 1));
        }

        private void SetupCharacterDemo()
        {
            SetCharacterSkin("clothes/armor_1", "weapon/unarmed");
        }
        
        private void SetCharacterSkin(string clothesSkin, string weaponSkin)
        {
            var skeleton = skeletonAnimation.Skeleton;
            var data = skeleton.Data;

            var clothes = data.FindSkin(clothesSkin);
            var weapon = data.FindSkin(weaponSkin);

            if (clothes == null)
            {
                GameLogger.LogError($"Skin not found: {clothesSkin}");
                return;
            }

            if (weapon == null)
            {
                GameLogger.LogError($"Skin not found: {weaponSkin}");
                return;
            }

            Skin skin = new Skin("runtime");
            skin.AddSkin(clothes);
            skin.AddSkin(weapon);

            skeleton.SetSkin(skin);
            skeleton.SetSlotsToSetupPose();

            skeletonAnimation.AnimationState.Apply(skeleton);
        }
        
        private void StartAnimation()
        {
            StopAnimation();
            _sequence = DOTween.Sequence();

            canvasGroup.interactable = false;

            parentButton.localScale = Vector3.one * 0.7f;
            themeProgressBar.transform.localScale = new Vector3(0.01f, 1f, 1f);
            themeProgressBar.Refresh(DataManager.Instance != null ? DataManager.Instance.PlayerData.CurrentLevelId : 0);
            
            _sequence.AppendInterval(0.35f)
                .Append(parentButton.DOScale(Vector3.one, duration).SetEase(Ease.OutBack))
                .Join(themeProgressBar.transform.DOScaleX(1f, duration).SetEase(Ease.OutBack));

            foreach (var item in slideItems)
            {
                if (item.target == null || !item.target.gameObject.activeInHierarchy) continue;

                item.target.anchoredPosition = new Vector2(item.startX, item.target.anchoredPosition.y);
                _sequence.Join(item.target.DOAnchorPosX(item.endX, duration).SetEase(Ease.OutSine));
            }

            _sequence.OnComplete(() =>
            {
                themeProgressBar.EnterProgressTween();
                canvasGroup.interactable = true;
            });
        }
        
        private void PlayIdle() => SpineAnimationUtility.TryPlayLoop(skeletonAnimation, AnimIdle);

        private void LoopCharacterAnimation()
        {
            PlayIdle();
            StopTask();

            _cts = new CancellationTokenSource();
            LoopCharacterAnimationAsync(_cts.Token).Forget();
        }

        private async UniTask LoopCharacterAnimationAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(delaySantoAnim), cancellationToken: ct);
                await SpineAnimationUtility.PlayOneShotAsync(skeletonAnimation, AnimSanto, ct);
            }
        }
        
        private void OnQaChangeLevel(QaChangeLevelEvent evt)
        {
            if (!QaToolController.IsEnabled) return;

            themeProgressBar.Refresh(DataManager.Instance != null ? DataManager.Instance.PlayerData.CurrentLevelId : 0);
            themeProgressBar.EnterProgressTween();
        }

        private void OnClickRemoveAdsOffer()
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            UIManager.Instance?.ShowAdsOfferPopup(AdsOfferType.RemoveAds);
        }

        private void OnClickVideoMeterOffer()
        {
            AudioManager.Instance?.PlaySFX(AudioManager.Instance.sfxButton);
            UIManager.Instance?.ShowAdsOfferPopup(AdsOfferType.VideoMeter);
        }

        private void HandleRemoveAdsPurchased(RemoveAdsPurchasedEvent evt) => RefreshAdsOfferButtons();

        private void RefreshAdsOfferButtons()
        {
            var hasRemoveAds = DataManager.Instance?.PlayerData.HasRemoveAds == true;
            if (removeAdsButton != null) removeAdsButton.gameObject.SetActive(!hasRemoveAds);
            if (videoMeterButton != null) videoMeterButton.gameObject.SetActive(!hasRemoveAds);
        }

        private void StopAnimation()
        {
            if (_sequence != null)
            {
                _sequence.Kill(true);
                _sequence = null;
            }
        }

        private void StopTask()
        {
            if (_cts != null)
            {
                _cts.Cancel();
                _cts.Dispose();
                _cts = null;
            }
        }

        [Serializable]
        private struct SlideItem
        {
            public RectTransform target;
            public float startX;
            public float endX;
        }
    }
}
