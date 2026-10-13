# TapJoy / Normal Segmentation — Summary 6 (EndCard chỉ load cho TapJoy, Cooldown Bonus theo bộ, sửa test, thảo luận ads bản MKT)

Chat 2026-10-13, nhánh `main`. Nối tiếp `TapJoyLevelSet_Summary_5.md` (rule TJ, Native EndCard, sửa AOA show 2 lần).

**Trạng thái:**
- Toàn bộ thay đổi chat này **chưa commit** (user tự commit).
- Unity compile sạch, EditMode **79/79** pass.
- Chưa test thiết bị.
- Từ Summary 5 vẫn chưa commit: sửa AOA show 2 lần + mặc định 45/45 của user.

---

## 1. EndCard chỉ load khi user là TapJoy

Chốt câu hỏi treo ở Summary 5 §5.3: **chỉ user TapJoy mới load EndCard** (Normal load mà không show → request thừa, kéo show rate AdMob).

**Code cũ:** load cả 2 EndCard lúc ManagerAds init cho **mọi user**. Sau đó `NativeInterstitialObject` tự load lại 5s sau mỗi lần đóng, và load lỗi thì retry mỗi 5s không giới hạn. Với Normal, load thành công = 1 request thừa / phiên; lỗi = retry mãi.

**Luồng mới:**
| Lúc | Hành vi | Log |
|---|---|---|
| Mở game đã khoá TapJoy (kể cả khoá từ campaign đã lưu lúc khởi động) | Init + load ngay | `[EndCard] Init + load (locked TapJoy at startup)` |
| Mở game đã khoá Normal | Không bao giờ load | `[EndCard] Not loading (locked Normal)` |
| Mở game chưa xác định | Không load, đăng ký `LevelSetService.OnLocked` | `[EndCard] Not loading (unresolved, waiting for lock)` |
| AF trả campaign "TJ" trong phiên | `OnLocked(TapJoy)` → init + load ngay | `[EndCard] Init + load (locked TapJoy)` |
| Dự phòng: kịch bản TapJoy (QA / Editor override) mà chưa init | `Arm` init + load; lần ads đó không có EndCard, lần sau có | `[EndCard] Init + load (TapJoy scenario at Arm)` |

- Khoá lưu ngay nhưng bộ level / kịch bản chỉ đổi ở checkpoint kế tiếp → EndCard thường đã load xong trước ads TapJoy đầu tiên.
- AF lỗi trong phiên → vẫn chờ event cả phiên; lần mở sau có campaign đã lưu → khoá + load lúc khởi động.
- Điều kiện load **chỉ xét TapJoy**. User TapJoy đã mua Remove Ads / `ads_enabled=false` vẫn load nhưng không show (`Arm` vẫn chặn bằng `AllowsEndCard`). Muốn chặn load luôn → báo.
- `ApplyConfig` (`rocket_native_config`) gọi trước khi init vẫn ổn: `NativeInterstitialObject` lưu `_pendingConfig` và áp dụng lúc `Init`.
- `NativeInterstitialObject.LoadAd()` không làm gì khi chưa init → các chỗ gọi `LoadAd` cũ an toàn với Normal.

**Code:**
| File | Thay đổi |
|---|---|
| `Scripts/Gameplay/Level/LevelSetService.cs` | `public static event Action<LevelSet> OnLocked`, bắn 1 lần trong `TryLock` ngay sau khi khoá. |
| `Ads/AdsEndCardFlow.cs` | `Init()` chỉ lưu Ad Unit ID; `InitObjects(reason)` (1 lần); `OnLevelSetLocked` / `StopWaitingForLock`; `Dispose()`; nhánh dự phòng trong `Arm`. Đầu file thêm mô tả luồng load. |
| `Ads/ManagerAds.cs` | 1 dòng `// [EndCard]` trong `OnDestroy`: `_endCardFlow?.Dispose();` (bỏ đăng ký event static). |

## 2. Inter_Rewarded_Cooldown_Bonus: Normal theo RC, TapJoy = 0

- Normal: giữ như cũ, lấy `Inter_Rewarded_Cooldown_Bonus` trên Firebase.
- TapJoy: bonus luôn **0**.
- Quyết định **lúc cộng bonus** (reward thành công) theo `AdsScenario.Current` → user đổi bộ giữa phiên vẫn đúng, không phụ thuộc lần fetch RC.
- `ManagerAds.InterRewardedCooldownBonus` / `GetInterRewardedCooldownBonus` **không đổi** (vẫn log giá trị RC).

**Code:**
| File | Thay đổi |
|---|---|
| `Ads/AdsScenario.cs` | `InterRewardedCooldownBonus(type, remoteBonus)`: Normal → remote, TapJoy → 0. |
| `Ads/AdsCounDownManager.cs` | `NotifyRewardedFinished`: 1 dòng tag `// [AdsSegment]` (có `was:`), cộng bonus qua hàm trên. |
| `Tests/AdsSegment/AdsScenarioTests.cs` | +1 test `InterRewardedCooldownBonus_NormalUsesRemote_TapJoyZero`. |

## 3. Sửa test theo mặc định 45/45

`AdsSegmentConfigTests` (`Default_Values`, `Parse_InvalidNumbers_UseDefault`, `RemoteDefaults_Types`) bỏ số cứng 90/120, so với `AdsSegmentConfig.DefaultStartDelaySec` / `DefaultIntervalSec` → đổi mặc định sau này không vỡ test. EditMode **79/79**.

## 4. Thảo luận: bản MKT bật/tắt được ads (TẠM HOÃN)

GD cần build bản MKT (có tool MKT) nhưng bật/tắt được ads.

**Hiện trạng:** `ManagerAds.isMarketing` (bool Inspector, `BuildTool` set lúc build) làm 2 việc:
1. Bật tool MKT: `QaToolController.IsEnabled`, `HideUI` / `SetMarketingCleanMode`, `QaCoin`.
2. Chặn ads: Banner, MREC, Inter (`ShowInterside` + `AdsCounDownManager.ShowInterAds`), AOA Max + Native; Rewarded **không show mà `callback(true)`** (thưởng miễn phí).

Init / load ads **không** check `isMarketing` → bản MKT vẫn load ads, bật lúc chạy là có ads ngay.

**Đề xuất (chưa làm):** tách 2 việc — giữ `isMarketing` cho tool; thêm công tắc runtime "MKT Ads" (PlayerPrefs); property `BlockAdsForMarketing => isMarketing && !MarketingAdsOn` thay 9 chỗ check trong ManagerAds + 1 chỗ trong AdsCounDownManager (tag + `was:`). Tắt giữa chừng → ẩn Banner/MREC ngay. Bản store không ảnh hưởng.

**Câu hỏi chờ chốt:**
1. Nút đặt ở đâu: `QaSegmentOverlay` (chỉ có với define `QA_SEGMENT`) hay QA tool / Home "Marketing QA" (theo `isMarketing`)? Mình nghiêng về cái sau.
2. Mặc định khi mở: tắt (như hiện tại) hay bật?
3. Bật ads thì Rewarded show thật hay vẫn thưởng miễn phí?
4. Lưu trạng thái qua các lần mở game hay không?

**Lưu ý:** bật ads = quảng cáo thật trên Ad Unit thật → nên đăng ký máy test là test device trên MAX/AdMob (tránh invalid traffic). Việc của MO/MKT trên dashboard.

## 5. Việc còn lại
1. Test thiết bị:
   - EndCard: log `Not loading` / `Init + load`; Normal không request EndCard; TJ khoá giữa phiên → load ngay.
   - Cooldown: TJ xem Reward không cộng bonus; Normal cộng theo RC.
   - Cộng các mục của Summary 5 §5.2 (AOA chỉ 1 lần, EndCard Inter/Reward, rule TJ trên khung debug).
2. Ads bản MKT: chờ GD trả lời 4 câu §4.
3. Cập nhật `docs/superpowers/testing/TapJoy_Normal_TestGuide.md` (còn nhắc RC `level_set`; thêm EndCard, AOA, cooldown bonus TJ = 0).
4. MKT: kiểm tra condition `SEGMENT_TJ_ADS_ON`; key `level_set` có thể xoá.
5. Còn lại từ Summary 3 §7 / Summary 4 §6.
