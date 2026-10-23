# Ads Module Test Cases

> **Chú thích Status:** ✅ = Passed (kết quả đúng mong đợi) | ❌ = Failed (kết quả không đúng mong đợi)

## AdOuthouseModelTests

| Name | Param | Expect | Status |
|------|-------|--------|--------|
| Constructor_InitializesEmptyOutHouseControllersList | — | Controllers.Count=0 | ✅ |
| AddOutHouseController_AddsToList | MockController | Controllers[0]=MockController | ✅ |
| AddOutHouseController_DoesNotAddDuplicates | DuplicateMockController | Controllers.Count=1 | ✅ |

## AdOuthousePresenterTests

| Name | Param | Expect | Status |
|------|-------|--------|--------|
| AddAdOutHouseController_AddsToModel | MockController | Model.Controllers.Count=1 | ✅ |
| IsVideoRewardAdsReady_NoControllers_ReturnsFalse | — | Returns false | ✅ |
| IsVideoRewardAdsReady_WithReadyController_ReturnsTrue | ReadyController | Returns true | ✅ |
| ShowVideoAds_WhenReady_CallsShowAndReturnsTrue | ReadyController | Returns true, show logic executes | ✅ |
| ShowVideoAds_WithException_ReturnsFalse | FaultyController | Returns false, exception handled | ✅ |
| IsInterstitialAdsReady_WithReadyController_ReturnsTrue | ReadyController | Returns true | ✅ |
| ShowInterstitial_WhenReady_CallsShowAndReturnsTrue | ReadyController | Returns true, show logic executes | ✅ |
| ShowInterstitial_WithShowException_ReturnsFalse | FaultyController | Returns false, exception handled | ✅ |

## AdInhousePresenterTests

| Name | Param | Expect | Status |
|------|-------|--------|--------|
| Initialize_LoadsDataFromView | EmptyData | Initialization succeeds | ✅ |
| HandleConfigLoaded_UpdatesModelAndRemovesOldFiles | AdsConfig | Limit=5, RemoveOldFiles called | ✅ |
| IsVideoRewardAdsReady_WhenNoNetwork_ReturnsFalse | NoNetwork | Returns false | ✅ |
| ShowVideoAds_OrientationFallback_DetectsAndShows | Ready | Returns true, view triggered | ✅ |
| ShowInterstitial_OrientationFallback_DetectsAndShows | Ready | Returns true, view triggered | ✅ |
| ShowIconAd_ShowsAndReturnsTrue | Ready | Returns true | ✅ |

## AdsCoordinatorTests

| Name | Param | Expect | Status |
|------|-------|--------|--------|
| Bind_SetsPresentersCorrectly | Inhouse, Outhouse | GetInhousePresenter() = Inhouse | ✅ |

---

> **Tổng:** ✅ 20/20 passed
