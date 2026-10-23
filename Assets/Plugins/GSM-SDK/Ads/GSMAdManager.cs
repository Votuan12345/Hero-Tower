using GSM.Ads.AdOuthouse;
using GSM.Ads.Core;
using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace GSM.Ads
{
    public abstract class GSMAdManager : MonoBehaviour
    {
        [SerializeField] protected AdInhouseController adInhouseController;
        [FormerlySerializedAs("minSecondsBetweenAdShows")]
        [SerializeField, Min(0f)] private float minSecondsBetweenVideoAdShows = 2f;
        [SerializeField, Min(0f)] private float minSecondsBetweenInterstitialAdShows = 2f;
        protected IAdOuthouseView adOuthouseView;

        protected IAdOuthousePresenter _presenter;
        private AdsCoordinator _coordinator;

        private bool _isInitialized;
        private float _lastVideoAdShowRequestRealtime = float.NegativeInfinity;
        private float _lastInterstitialAdShowRequestRealtime = float.NegativeInfinity;

        protected void EnsureInitialized()
        {
            if (_isInitialized) return;

            try
            {
                // Set up MVP
                var model = new AdOuthouseModel();

                // If view is missing on the same object, try to get or add it
                if (adOuthouseView == null)
                {
                    adOuthouseView = GetComponent<AdOuthouseView>();
                    if (adOuthouseView == null)
                    {
                        adOuthouseView = gameObject.AddComponent<AdOuthouseView>();
                    }
                }

                _presenter = new AdOuthousePresenter(adOuthouseView, model);

                // Setup or bind Coordinator
                _coordinator = gameObject.GetComponent<AdsCoordinator>();
                if (_coordinator == null)
                {
                    _coordinator = gameObject.AddComponent<AdsCoordinator>();
                }

                // Bind Presenters to Coordinator
                _coordinator.Bind(
                    adInhouseController != null ? adInhouseController.Presenter : null,
                    _presenter
                );

                _presenter.Initialize();

                // Setup OutHouse dynamically
                IAdsInterface[] adsChildComponents = transform.GetComponentsInChildren<IAdsInterface>();
                foreach (var component in adsChildComponents)
                {
                    if (component != null && !(component is AdInhouseController))
                    {
                        _presenter.AddAdOutHouseController(component);
                    }
                }

                _isInitialized = true;
            }
            catch (Exception ex)
            {
                GSMAdManagerTracking.MgrInitEx();
                Debug.LogError("[GSMAdManager] EnsureInitialized: " + ex);
                throw;
            }
        }

        protected virtual void Awake()
        {
            EnsureInitialized();
        }

        protected virtual void Start()
        {
            EnsureInitialized();
        }

        public void AddAdOutHouseController(IAdsInterface adController)
        {
            EnsureInitialized();
            _presenter.AddAdOutHouseController(adController);
        }

        public virtual bool IsRewardVideoAdsReady()
        {
            EnsureInitialized();
            try
            {
                if (_coordinator != null)
                {
                    return (_coordinator.GetInhousePresenter()?.IsVideoRewardAdsReady() ?? false) ||
                           _presenter.IsVideoRewardAdsReady();
                }
            }
            catch (Exception ex)
            {
                GSMAdManagerTracking.MgrIsRewardVideoReadyEx();
                Debug.LogError("[GSMAdManager] IsRewardVideoAdsReady: " + ex);
            }
            return false;
        }

        public virtual bool IsInterstitialReady()
        {
            EnsureInitialized();
            try
            {
                if (_coordinator != null)
                {
                    return (_coordinator.GetInhousePresenter()?.IsInterstitialAdsReady() ?? false) ||
                           _presenter.IsInterstitialAdsReady();
                }
            }
            catch (Exception ex)
            {
                GSMAdManagerTracking.MgrIsInterstitialReadyEx();
                Debug.LogError("[GSMAdManager] IsInterstitialReady: " + ex);
            }
            return false;
        }

        public virtual bool CanShowAds(string adsName)
        {
            EnsureInitialized();
            return true;
        }

        public virtual void ShowVideoAds(Action onUserEarnedReward = null, Action onAdClosed = null, Action onShowFail = null, Action onThrottleError = null)
        {
            EnsureInitialized();
            if (!TryConsumeAdShowCooldown(ref _lastVideoAdShowRequestRealtime, minSecondsBetweenVideoAdShows, onThrottleError, "Video reward"))
                return;
            AdsEvents.RaiseVideoAdRequested(onUserEarnedReward, onAdClosed, onShowFail);
        }

        public virtual void ShowInterstitial(Action OnShowCompleted = null, Action onAdClosed = null, Action onShowFail = null, Action onThrottleError = null)
        {
            EnsureInitialized();
            if (!TryConsumeAdShowCooldown(ref _lastInterstitialAdShowRequestRealtime, minSecondsBetweenInterstitialAdShows, onThrottleError, "Interstitial"))
                return;
            AdsEvents.RaiseInterstitialRequested(OnShowCompleted, onAdClosed, onShowFail);
        }

        private static bool TryConsumeAdShowCooldown(ref float lastRequestRealtime, float minSeconds, Action onThrottleError, string adKindLabel)
        {
            float now = Time.realtimeSinceStartup;
            if (now - lastRequestRealtime < minSeconds)
            {
                Debug.LogWarning(
                    $"Spam click blocked! Vui lòng đợi {minSeconds} giây để thao tác tiếp. [{adKindLabel}]");
                onThrottleError?.Invoke();
                return false;
            }

            lastRequestRealtime = now;
            return true;
        }
    }
}
