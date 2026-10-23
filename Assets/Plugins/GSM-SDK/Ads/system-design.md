# System Design Document — Ads Module MVP Refactoring

## 1. Tổng quan kiến trúc

### 1.1 Kiến trúc cũ (Before — God Object)

```mermaid
graph TB
    subgraph "GSMAdManager — God Object"
        AM_Logic["Fallback logic"]
        AM_Source["Ad source selection"]
        AM_Orch["Orchestration"]
    end

    subgraph "AdInhouseController — God Object"
        AI_Data["Data persistence"]
        AI_Net["Network download"]
        AI_Config["Config management"]
        AI_Display["Ad display"]
        AI_Singleton["Singleton"]
    end

    GSMVideoAds -->|"direct coupling"| AI_Singleton
    GSMInterstitialAds -->|"direct coupling"| AI_Singleton
    GSMAdsIcon -->|"direct coupling"| AI_Singleton
    CustomAdsController -->|"inherits"| AM_Logic

    AM_Logic --> AI_Singleton
    AM_Source --> AI_Singleton
```

### 1.2 Kiến trúc mới (After — MVP + Coordinator chuẩn)

```mermaid
graph TB
    subgraph "AdsCoordinator — Nhạc trưởng"
        Coordinator["AdsCoordinator\n(MonoBehaviour)\nLắng nghe AdsEvents\nĐiều phối InHouse ↔ OutHouse"]
    end

    subgraph "AdsEvents — Event Bus"
        Events["AdsEvents\n(Static class)\nOnVideoAdRequested\nOnInterstitialRequested\nOnAdSourceResolved\nOnAdShown / OnAdFailed"]
    end

    subgraph "AdOuthouse Module — MVP"
        GSMAdManager["GSMAdManager\n(abstract MonoBehaviour)\nGiữ nguyên API public\nPhát event qua AdsEvents"]
        AdOuthouseView["AdOuthouseView\n(View - MonoBehaviour tùy chọn)"]
        AdOuthousePresenter["AdOuthousePresenter\n(Pure C# - OutHouse logic)"]
        AdOuthouseModel["AdOuthouseModel\n(Pure C# - OutHouse state)"]
    end

    subgraph "AdInhouse Module — MVP"
        AdInhouseController["AdInhouseController\n(View - MonoBehaviour)\nGiữ nguyên Singleton"]
        AdInhousePresenter["AdInhousePresenter\n(Pure C# - InHouse logic)"]
        AdInhouseModel["AdInhouseModel\n(Pure C# - InHouse data)"]
    end

    subgraph "Ad Display Views"
        GSMVideoAds["GSMVideoAds"]
        GSMInterstitialAds["GSMInterstitialAds"]
        GSMAdsIcon["GSMAdsIcon"]
    end

    subgraph "External — Không thay đổi"
        CustomAdsController["CustomAdsController\n(inherits GSMAdManager)"]
        IAdsInterface["IAdsInterface\n(3rd party SDKs)"]
        GSMAds["GSMAds API"]
    end

    CustomAdsController -->|"inherits"| GSMAdManager
    GSMAdManager -->|"phát event"| Events
    GSMAdManager -->|"delegates"| AdOuthousePresenter
    AdOuthousePresenter --> AdOuthouseModel

    Coordinator -->|"lắng nghe"| Events
    Coordinator -->|"gọi"| AdInhousePresenter
    Coordinator -->|"gọi"| AdOuthousePresenter
    Coordinator -->|"gọi"| GSMAds

    AdInhouseController -->|"delegates"| AdInhousePresenter
    AdInhousePresenter --> AdInhouseModel
    AdInhousePresenter -->|"phát event"| Events

    GSMVideoAds -->|"callbacks"| AdInhousePresenter
    GSMInterstitialAds -->|"callbacks"| AdInhousePresenter
    GSMAdsIcon -->|"callbacks"| AdInhousePresenter

    AdOuthousePresenter -->|"calls"| IAdsInterface
```

---

## 2. Module/Component Design

### 2.1 Cấu trúc thư mục source code

```
Assets/Plugins/GSM-SDK/Ads/
├── IAdsInterface.cs                      ← GIỮ NGUYÊN
│
├── Core/                                 ← COORDINATOR + EVENT BUS
│   ├── AdsEvents.cs                      [NEW] Static event bus
│   └── AdsCoordinator.cs                [NEW] Điều phối InHouse ↔ OutHouse
│
├── AdOuthouse/                            ← MODULE MVP: Ad OutHouse (Network Ads)
│   ├── Model/
│   │   └── AdOuthouseModel.cs             [NEW] State: OutHouse controllers list
│   ├── View/
│   │   ├── IAdOuthouseView.cs             [NEW] Interface cho View
│   │   ├── AdOuthouseView.cs              [NEW] Tùy chọn, Component UI MonoBehaviour
│   │   └── GSMAdManager.cs               [MOVE+REFACTOR] Cung cấp public API kế thừa Component
│   └── Presenter/
│       ├── IAdOuthousePresenter.cs         [NEW] Interface cho Presenter
│       └── AdOuthousePresenter.cs          [NEW] OutHouse ad logic
│
├── AdInhouse/                            ← MODULE MVP: Ad Inhouse
│   ├── Textures/                         [MOVE] Tài nguyên hình ảnh UI
│   ├── Prefabs/
│   │   └── *.prefab                      [MOVE] 6 prefab (GSMAdInhouse, VideoAds, InterstitialAds...)
│   ├── Model/
│   │   └── AdInhouseModel.cs             [NEW] Data: GSMAdsStore, config, cache
│   ├── View/
│   │   ├── IAdInhouseView.cs             [NEW] Interface cho View
│   │   ├── AdInhouseController.cs        [MOVE+REFACTOR] Singleton MonoBehaviour
│   │   ├── GSMInterstitialAds.cs         [MOVE+REFACTOR] Decouple từ singleton
│   │   ├── GSMVideoAds.cs               [MOVE+REFACTOR] Decouple từ singleton
│   │   └── GSMAdsIcon.cs                [MOVE+REFACTOR] Decouple từ singleton
│   └── Presenter/
│       ├── IAdInhousePresenter.cs        [NEW] Interface cho Presenter
│       └── AdInhousePresenter.cs         [NEW] Load/show/click/close logic
│
└── Tests/                                ← UNIT TESTS
    ├── Ads.Tests.asmdef                  [NEW]
    ├── TEST_CASES.md                     [NEW]
    ├── AdOuthouseModelTests.cs            [NEW]
    ├── AdOuthousePresenterTests.cs        [NEW]
    ├── AdInhouseModelTests.cs            [NEW]
    ├── AdInhousePresenterTests.cs        [NEW]
    └── AdsCoordinatorTests.cs            [NEW]
```

> **Lưu ý:** `Utils.cs` sẽ được di chuyển sang `Assets/Plugins/GSM-SDK/Common/Utils.cs`

### 2.2 AdsEvents — Event Bus (Static Class)

```mermaid
classDiagram
    class AdsEvents {
        <<static>>
        +event Action~AdsEventData~ OnVideoAdRequested
        +event Action~AdsEventData~ OnInterstitialRequested
        +event Action~AdSourceType, AdsEventData~ OnAdSourceResolved
        +event Action~GSMAdsData~ OnAdShown
        +event Action~string~ OnAdFailed
        +event Action~GSMAdsData~ OnAdClicked
        +event Action~GSMAdsData~ OnAdClosed
        +RaiseVideoAdRequested(AdsEventData) void
        +RaiseInterstitialRequested(AdsEventData) void
        +RaiseAdSourceResolved(AdSourceType, AdsEventData) void
        +RaiseAdShown(GSMAdsData) void
        +RaiseAdFailed(string) void
    }

    class AdsEventData {
        <<Pure C#>>
        +Action OnUserEarnedReward
        +Action OnAdClosed
        +Action OnShowCompleted
        +int AdType
    }
```

### 2.3 AdsCoordinator — Class Diagram

```mermaid
classDiagram
    class AdsCoordinator {
        <<MonoBehaviour>>
        -IAdOuthousePresenter _adOuthouse
        -IAdInhousePresenter _adInhouse
        +OnEnable() void
        +OnDisable() void
        -HandleVideoAdRequested(AdsEventData) void
        -HandleInterstitialRequested(AdsEventData) void
        -HandleAdSourceResolved(AdSourceType, AdsEventData) void
        -ResolveAdSource(int, AdsEventData) void
        -ShowVideoOutHouse(AdsEventData) bool
        -ShowVideoInHouse(AdsEventData) bool
        -ShowInterstitialOutHouse(AdsEventData) bool
        -ShowInterstitialInHouse(AdsEventData) bool
    }
```

### 2.4 Quan hệ giữa các module

```mermaid
classDiagram
    class GSMAdManager {
        <<abstract, MonoBehaviour>>
        -AdOuthousePresenter _presenter
        +IsRewardVideoAdsReady() bool
        +IsInterstitialReady() bool
        +CanShowAds(string) bool
        +ShowVideoAds(Action, Action) void
        +ShowInterstitial(Action, Action) void
    }

    class AdOuthouseView {
        <<MonoBehaviour>>
    }

    class AdOuthousePresenter {
        <<Pure C#>>
        -IAdOuthouseView _view
        -AdOuthouseModel _model
        +IsRewardVideoAdsReady() bool
        +IsInterstitialReady() bool
        +GetReadyOutHouseVideoAd() IAdsInterface
        +GetReadyOutHouseInterstitialAd() IAdsInterface
    }

    class AdOuthouseModel {
        <<Pure C#, POCO>>
        +OutHouseControllers List~IAdsInterface~
        +AddController(IAdsInterface) void
    }

    class AdInhouseController {
        <<MonoBehaviour, Singleton>>
        -AdInhousePresenter _presenter
        +Instance AdInhouseController$
        +IsVideoRewardAdsReady() bool
        +IsInterstitialAdsReady() bool
    }

    class AdInhousePresenter {
        <<Pure C#>>
        -IAdInhouseView _view
        -AdInhouseModel _model
        +LoadConfig() void
        +LoadAds(GSMAdsType) void
        +ShowVideoAds(Action, Action) void
        +ShowInterstitial(Action) void
        +IsVideoRewardAdsReady() bool
        +IsInterstitialAdsReady() bool
    }

    class AdInhouseModel {
        <<Pure C#, POCO>>
        +AdsStore GSMAdsStore
        +AdsFolder string
        +GetAdsData(GSMAdsType) GSMAdsData
        +UpdateAdsData(...) void
    }

    class AdsCoordinator {
        <<MonoBehaviour>>
        -IAdOuthousePresenter _adOuthouse
        -IAdInhousePresenter _adInhouse
    }

    class AdsEvents {
        <<static>>
    }

    class CustomAdsController {
        <<inherits>>
    }

    CustomAdsController --|> GSMAdManager
    AdOuthouseView ..|> IAdOuthouseView
    GSMAdManager --> AdOuthousePresenter
    AdOuthousePresenter --> AdOuthouseModel

    AdInhouseController ..|> IAdInhouseView
    AdInhouseController ..|> IAdsInterface
    AdInhouseController --> AdInhousePresenter
    AdInhousePresenter --> AdInhouseModel

    GSMAdManager ..> AdsEvents : "phát event"
    AdInhousePresenter ..> AdsEvents : "phát event"
    AdsCoordinator ..> AdsEvents : "lắng nghe"
    AdsCoordinator --> AdOuthousePresenter : "gọi qua interface"
    AdsCoordinator --> AdInhousePresenter : "gọi qua interface"
```

### 2.5 Interface/Contract

| Module | Interface | Methods | Vai trò |
|--------|-----------|---------|---------|
| Core | `AdsEvents` (static) | `RaiseVideoAdRequested()`, `RaiseInterstitialRequested()`, `RaiseAdShown()`, ... | Event bus liên module |
| Core | `AdsCoordinator` | `HandleVideoAdRequested()`, `HandleInterstitialRequested()` | Điều phối fallback |
| AdOuthouse | `IAdOuthouseView` | `IsLandscape()` | View services |
| AdOuthouse | `IAdOuthousePresenter` | `IsRewardVideoAdsReady()`, `IsInterstitialReady()`, `GetReadyOutHouseVideoAd()`, `GetReadyOutHouseInterstitialAd()` | OutHouse logic |
| AdInhouse | `IAdInhouseView` | `StartDownload(...)`, `SaveData(...)`, `LoadData(...)`, `SpawnVideoAd(...)`, `SpawnInterstitialAd(...)`, `RemoveExcessFiles(...)` | View services |
| AdInhouse | `IAdInhousePresenter` | `LoadConfig()`, `LoadAds(type)`, `ShowVideoAds(Action, Action)`, `ShowInterstitial(Action)`, `IsVideoRewardAdsReady()`, `IsInterstitialAdsReady()`, `OnClickAd(data)`, `OnCloseAd(data)` | InHouse logic |
| External | `IAdsInterface` | `LoadRewardedVideo()`, `IsVideoRewardAdsReady()`, `ShowVideoAds(Action, Action)`, ... | 3rd party (GIỮ NGUYÊN) |

---

## 3. Data Flow

### 3.1 Luồng Show Video Ads (Coordinator chuẩn)

```mermaid
sequenceDiagram
    participant Game as Game Code
    participant CC as CustomAdsController
    participant AM as GSMAdManager (View)
    participant Events as AdsEvents (Event Bus)
    participant Coord as AdsCoordinator
    participant API as GSMAds API
    participant AMP as AdOuthousePresenter
    participant AIP as AdInhousePresenter
    participant AIC as AdInhouseController (View)
    participant VA as GSMVideoAds (View)

    Game->>CC: ShowVideoAds(onReward, onClose)
    CC->>AM: base.ShowVideoAds(onReward, onClose)

    Note over AM: Phát event thay vì xử lý logic
    AM->>Events: RaiseVideoAdRequested(eventData)

    Note over Coord: Coordinator lắng nghe và điều phối
    Events->>Coord: HandleVideoAdRequested(eventData)
    Coord->>API: GSMAds.GetAdSource(type, callback)
    API-->>Coord: AdSourceType

    alt AdSourceType == InHouse
        Coord->>AIP: ShowVideoAds(onReward, onClose)
        AIP->>AIC: SpawnVideoAd(adsData, onReward, onClose)
        AIC->>VA: Spawn(adsData, onReward, onClose)
        AIP->>Events: RaiseAdShown(adsData)
    else AdSourceType == OutHouse
        Coord->>AOP: GetReadyOutHouseVideoAd()
        AOP-->>Coord: IAdsInterface
        Coord->>Coord: ads.ShowVideoAds(onReward, onClose)
    end

    alt Fallback: primary source fails
        Note over Coord: Thử source còn lại
        Coord->>Coord: Try alternate source
    end
```

### 3.2 Luồng Load Inhouse Ads

```mermaid
sequenceDiagram
    participant AIC as AdInhouseController (View)
    participant AIP as AdInhousePresenter
    participant AIM as AdInhouseModel
    participant API as GSMAds API

    Note over AIC: Start() → Init Presenter
    AIC->>AIP: new AdInhousePresenter(this)

    Note over AIP: Login success → GetConfig
    AIP->>API: GSMAds.GetConfig(callback)
    API-->>AIP: config

    AIP->>AIC: RemoveExcessFiles(folder, limit)
    AIP->>AIM: LoadSavedData(rawJson)
    AIP->>API: GSMAds.LoadAds(type, callback)
    API-->>AIP: campaign data

    loop Each ad item
        alt Not downloaded
            AIP->>AIC: StartDownload(url, path, callback)
            AIC-->>AIP: download complete
            AIP->>AIM: UpdateAdsData(campaign, ads, folder)
            AIP->>AIC: SaveData(key, json)
        else Already cached
            AIP->>AIM: UpdateAdsData(campaign, ads, folder)
        end
    end
```

### 3.3 Luồng Ready Check (đồng bộ, không qua event)

```mermaid
sequenceDiagram
    participant Game as Game Code
    participant CC as CustomAdsController
    participant AM as GSMAdManager (View)
    participant AMP as AdOuthousePresenter
    participant AMM as AdOuthouseModel
    participant AIC as AdInhouseController

    Game->>CC: IsRewardVideoAdsReady()
    CC->>AM: base.IsRewardVideoAdsReady()
    AM->>AOP: IsRewardVideoAdsReady()
    AOP->>AMM: Check OutHouse controllers
    AOM-->>AOP: bool

    alt OutHouse ready
        AOP-->>AM: true
    else OutHouse not ready
        AM->>AIC: IsVideoRewardAdsReady()
        AIC-->>AM: bool
        AM-->>CC: result
    end
```

---

## 4. Quy ước kỹ thuật

### Coding Standards
- **Namespace:** Giữ nguyên `GSM.Ads` và `GSM` — KHÔNG thêm sub-namespace mới
- **Naming:** Giữ nguyên tất cả tên class, method public. File mới theo PascalCase
- **C# Version:** C# 9 — Không dùng file-scoped namespace, `= null!`
- **Block-scoped namespace:** Dùng `namespace X { ... }` (không dùng `namespace X;`)

### Error Handling
- Giữ nguyên pattern try-catch hiện tại trong View classes
- Presenter KHÔNG catch exception — để View xử lý (giữ tương thích)
- Event invoke luôn dùng `?.Invoke()` pattern

### MVP Rules (theo unity-skills)
- **Model:** Pure C# (POCO), không `using UnityEngine` trừ khi cần `Vector3`, `Color`
- **Presenter:** Pure C# class, nhận `IView` qua constructor
- **View:** MonoBehaviour + implement `IView`, delegate event sang Presenter
- **Giao tiếp qua Interface:** `IView` và `IPresenter` giúp loose coupling

### Coordinator Rules (theo coordinator/SKILL.md)
- **AdsEvents:** Static class, event names dùng past tense (`OnAdShown`, không phải `OnShowAd`)
- **AdsCoordinator:** Đăng ký event trong `OnEnable`, hủy trong `OnDisable`
- **Modules phát event:** Chỉ `RaiseXxx()`, KHÔNG import namespace module khác
- **Coordinator gọi qua interface:** `IAdOuthousePresenter`, `IAdInhousePresenter`

---

## 5. Rủi ro kỹ thuật

| # | Rủi ro | Impact | Likelihood | Mitigation |
|---|--------|--------|------------|------------|
| 1 | Prefab references bị mất khi move file | High | Medium | Move file bằng Unity Editor hoặc giữ nguyên GUID trong .meta |
| 2 | Singleton pattern vỡ sau refactor | High | Low | Giữ `AdInhouseController.Instance` trong View, không thay đổi lifecycle |
| 3 | Async callback chain bị gãy | High | Medium | Giữ nguyên flow callback, chỉ redirect qua Presenter/Coordinator |
| 4 | `CustomAdsController` compile error | High | Low | Test compile sau mỗi task, giữ 100% method signatures |
| 5 | Coroutine không chạy trong Pure C# | Medium | High | Coroutine stays in View (MonoBehaviour), Presenter gọi qua IView |
| 6 | Event bus race condition | Medium | Low | Coordinator xử lý tuần tự, không parallel |

---

## 6. Danh mục Technology Stack

| Layer | Technology | Version | Lý do chọn |
|-------|------------|---------|------------|
| Language | C# | 9.0 | Unity project constraint |
| Engine | Unity | 6000+ | Existing project |
| Pattern | MVP + Coordinator | — | Theo `unity-skills` standard |
| Event System | Static event bus | — | Theo `coordinator/SKILL.md` |
| Testing | NUnit (Unity Test Framework) | — | Built-in Unity test runner |
| Serialization | JsonUtility + Newtonsoft.Json | — | Existing dependencies |

