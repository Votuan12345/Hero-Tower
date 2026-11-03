# EndCard sau Reward (2026-11-03)

Nhánh `main`. Đây là phần mở rộng của EndCard Inter (`NativeAds_Summary_3.md` U7) và của key `ads_inter_native_enabled` (`2026-10-26-inter-native-remote-toggle-design.md`).

## Mục tiêu

Reward Max đóng xong thì hiện tiếp một Native toàn màn hình (EndCard) để tăng doanh thu. Native này dùng ad unit ID **riêng, mới**, và hoạt động giống EndCard Inter hiện có. Bản TapJoy cũ (commit `537c3633`) đã từng có tính năng này. Lần này chỉ làm lại phần Reward, không mang lại việc chia user.

## User đã chốt

| # | Quyết định |
|---|---|
| R1 | Có EndCard sau Reward Max, dùng ID Native riêng (field Inspector mới). |
| R2 | Bật / tắt bằng một key Remote **riêng**: `ads_reward_endcard_enabled` (bool). Key này không phụ thuộc `ads_inter_native_enabled`. |
| R3 | Đóng Reward sớm, không nhận thưởng: vẫn hiện EndCard. Callback thưởng giữ nguyên, vẫn chạy lúc nhận thưởng. |
| R4 | User đã mua Remove Ads: không hiện EndCard Reward. Bản thân Reward vẫn chạy như cũ. |
| R5 | Dùng chung màn đen `endCardOverlay` và luật của EndCard Inter: bật lúc show Reward nếu Native đã sẵn sàng; tắt khi Native đóng, show lỗi, hoặc quá 3 giây không mở. |
| R6 | Khi EndCard đang hiện: giữ `isAdsShowing = true` (chặn AOA), banner hiện lại khi EndCard đóng. |
| R7 | Firebase: event `SHOW_ENDCARD_REWARD`; revenue gửi với tên `native_endcard_reward`. |

## Quyết định của Claude (xác nhận khi duyệt)

| # | Quyết định | Lý do |
|---|---|---|
| C1 | Key mặc định trong app = `true`. Giá trị sai → `true` + warning. JSON cũ thiếu trường này → `true`. | Giống `ads_inter_native_enabled`. |
| C2 | ID rỗng → không load, không bao giờ hiện EndCard Reward. | Chưa có ID thật thì game vẫn chạy như hiện tại. |
| C3 | Khi key `false` vẫn load Native, chỉ chặn lúc show. | Giống C2 của Inter Native. |
| C4 | QA overlay: thêm toggle "EndCard Reward" vào phần CONFIG ADS. | QA test được trên máy. |
| C5 | Reward không có Native fallback: Reward Max chưa sẵn sàng thì trả `callback(false)` như cũ. | Native không trả thưởng được. |

## Các cách làm

- **A (chọn):** tạo thêm một object `InterNativeAd` (ID mới) và một **instance thứ hai** của `AdsEndCardFlow`. Flow đã nhận hàm ready / show / abort từ ngoài, nên không phải sửa lớp này. Hai flow dùng chung màn đen. Vì mỗi lúc chỉ có một ad fullscreen chạy (`isAdsShowing`), hai flow không chạy chồng lên nhau.
- B: tổng quát hoá `AdsEndCardFlow` theo `AdsEndCardType` như bản cũ. Phải sửa lớp và 9 test đang có mà không được gì thêm.
- C: dùng chung object Native của Inter cho Reward. Như vậy trái với R1 (ID riêng), và hai luồng sẽ tranh nhau cùng một ad.

## Phạm vi sửa

- `AdsSegmentConfig`: key / hằng / trường `RewardEndCardEnabled`, parse, `ToRemoteDefaults`. Kèm test.
- `ManagerAds` (tag `// [EndCard]`):
  - Field `adRewardEndCardId`; object `_rewardEndCard` và các callback load / retry / open / close / fail / paid.
  - `CanShowRewardEndCard()` = key bật && `!IsRemoveAds` && đã load.
  - `_rewardEndCardFlow` dùng chung overlay.
  - `ShowRewarded` gọi `Arm`; `OnRewardedAdHiddenEvent` gọi `TryShowAfterMax` (đang hiện thì giữ `isAdsShowing`, chưa `ShowBanner`); `OnRewardedAdFailedToDisplayEvent` gọi `Cancel`.
  - `Update` gọi `Tick`, `OnDestroy` gọi `Dispose`.
- `AdsSegmentService` log và `QaSegmentOverlay` toggle.
- Không đổi luồng hoàn thành Reward (`CompleteRewardedVideo`, `CompleteRewardedIfNoReward`).

## Ngoài phạm vi

EndCard Inter, Inter Native fallback, AOA, Banner / MREC.

## Việc của user

1. Tạo ad unit Native Advanced mới và điền vào `adRewardEndCardId` trong `Loading.unity`.
2. Tạo key `ads_reward_endcard_enabled` (Boolean) trên Firebase Console.
3. Test trên máy:
   - xem hết Reward → có EndCard;
   - đóng sớm → vẫn có EndCard;
   - user Remove Ads → không có EndCard;
   - key `false` → không có EndCard;
   - Native chậm mở hơn 3 giây → huỷ, game không bị kẹt;
   - banner hiện lại sau EndCard.
