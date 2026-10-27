# Bật / tắt Inter Native bằng Remote Config (2026-10-26)

Thay đổi nhỏ trên luồng ads chung (xem `NativeAds_Summary_3.md`).

## Mục tiêu

MO / MKT bật hoặc tắt Inter Native (CSCMobi `InterNativeAd`) từ Firebase, không cần ra bản build mới.

## User đã chốt

| # | Quyết định |
|---|---|
| N1 | Key Remote: **`ads_inter_native_enabled`** (bool). |
| N2 | `false` → **không bao giờ hiện Inter Native**, ở cả hai vai trò: fallback khi Max chưa sẵn sàng **và** EndCard sau Max. Inter Max không bị ảnh hưởng. |

## Quyết định của Claude (user chưa phản đối, cần xác nhận khi duyệt)

| # | Quyết định | Lý do |
|---|---|---|
| C1 | Mặc định trong app = `true`. | Console chưa tạo key thì app vẫn chạy như hiện tại. |
| C2 | Khi `false` vẫn load Native, chỉ chặn lúc show. | Remote bật lại là có ad dùng ngay. |
| C3 | Có hiệu lực ngay khi fetch xong. Native đang hiện dở thì cho chạy hết. | Không cần chờ level mới như `level_set`. |
| C4 | Giá trị Remote sai (không phải true / false) → `true` + warning `[AdsSegment]`, giống cách parse các key khác. | Đồng bộ với `ParseInt` / `ParseLevelSet`. |
| C5 | QA build (`QA_SEGMENT`): thêm toggle "Inter Native" vào phần CONFIG ADS của `QaSegmentOverlay`. Nó đi chung config QA, nên thắng Remote khi bật config QA. | QA test được trên máy mà không cần sửa Console. |
| C6 | Đọc JSON cũ trong PlayerPrefs (chưa có trường mới) → trường mới = `true`. | Không đổi hành vi với user đã lưu config cũ. |

## Các cách làm

- **A (chọn): chặn ở một chỗ, `ManagerAds.CanShowInterNative()`**: thêm điều kiện `AdsSegmentService.Current.InterNativeEnabled`. Hàm này được cả fallback trong `ShowInterside` lẫn `AdsEndCardFlow` dùng (flow nhận nó qua delegate `isNativeReady`). Vì vậy một dòng chặn được cả hai vai trò. Hệ quả: khi tắt, `Arm` không bật màn đen, `TryShowAfterMax` bỏ qua, `CanShowInter()` chỉ còn tính Max.
- B: chặn riêng ở `ShowInterside` và trong `AdsEndCardFlow`. Nhiều chỗ sửa hơn, dễ sót, không được gì thêm.
- C: không load Native khi tắt. Tiết kiệm request, nhưng phải xử lý load lại khi Remote bật lên giữa phiên. Không cần thiết lúc này (C2).

## Phạm vi sửa

- `AdsSegmentConfig`: hằng `KeyInterNativeEnabled`, `DefaultInterNativeEnabled = true`, trường `InterNativeEnabled`, parse bool, thêm vào `ToRemoteDefaults`. `FromJson` giữ mặc định cho trường thiếu (C6).
- `ManagerAds.CanShowInterNative()`: thêm gate, tag `// [AdsSegment]`.
- `QaSegmentOverlay`: toggle và hiển thị giá trị đang hiệu lực. Log RC trong `AdsSegmentService` in thêm giá trị này.
- Test EditMode (`AdsSegmentConfigTests`): parse true / false / rỗng / sai, JSON cũ, `ToRemoteDefaults`.

## Ngoài phạm vi

Inter Max, Reward, AOA, Banner / MREC; không đổi thứ tự Max → Native.

## Việc của user

Tạo key `ads_inter_native_enabled` (Boolean) trên Firebase Console. Test trên máy: key `false` → Max không sẵn sàng thì không có Inter nào hiện; Max đóng xong không có EndCard / màn đen.
