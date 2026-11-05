# Native Ads — Summary 4 (2026-10-26 → 11-04)

Chat này gồm: hai key Remote mới cho ads, EndCard sau Reward, đổi tên event Firebase, merge `main` vào `relic-system`, và sửa model boss mới (event roar, time chém). Thêm hai việc chạy ở **session riêng**: hiệu ứng màn Win, và rà soát level / Addressables.

Đọc file này trước khi làm tiếp về ads. Summary 3 vẫn đúng cho luồng ads chung (U1–U9).

## 1. Ads: key Remote mới

| Key | Kiểu / mặc định | Tác dụng | Spec / plan |
|---|---|---|---|
| `ads_inter_native_enabled` | bool / `true` | `false` → không hiện Inter Native ở cả fallback (Max chưa sẵn sàng) lẫn EndCard sau Inter Max. Inter Max không ảnh hưởng. | `specs/2026-10-26-inter-native-remote-toggle-design.md`, `plans/2026-10-26-inter-native-remote-toggle.md` |
| `ads_reward_endcard_enabled` | bool / `true` | `false` → không có EndCard sau Reward. **Độc lập** với key trên. | `specs/2026-11-03-reward-endcard-design.md`, `plans/2026-11-03-reward-endcard.md` |

Quy tắc chung cho cả hai key:
- Giá trị sai, rỗng, hoặc JSON cũ đã lưu thiếu trường → coi là `true` + log warning. `FromJson` dùng `FromJsonOverwrite` lên config mặc định để làm được việc này.
- Khi key `false`: vẫn load ad, chỉ chặn lúc show.
- QA build (`QA_SEGMENT`): overlay có 2 toggle "Inter Native (fallback + EndCard)" và "EndCard Reward".

Gate của Inter Native nằm ở một chỗ duy nhất: `ManagerAds.CanShowInterNative()`. Fallback, EndCard Inter (qua delegate) và `CanShowInter()` đều gọi hàm này.

## 2. EndCard sau Reward

User chốt R1–R7:
- Dùng ID Native riêng: field `adRewardEndCardId`. Hiện `Loading.unity` đã điền `ca-app-pub-9900730300733887/6224429238`. ID rỗng thì không có EndCard.
- Reward bị đóng sớm (không nhận thưởng) vẫn hiện EndCard. Callback thưởng giữ nguyên.
- User Remove Ads → không hiện EndCard.
- Dùng chung màn đen `endCardOverlay` và cùng luật với EndCard Inter, timeout 3 giây.
- Khi EndCard đang hiện thì giữ `isAdsShowing = true` (chặn AOA). Banner hiện lại khi EndCard đóng.

Code (cách A): thêm `InterNativeAd _rewardEndCard` và một instance thứ hai `AdsEndCardFlow _rewardEndCardFlow`. Không sửa lớp `AdsEndCardFlow`. Các điểm nối trong ManagerAds, đều có tag `// [EndCard]`:
- `Awake`: tạo flow.
- `Update`: gọi `Tick`.
- `InitBridges`: tạo object Native và gắn event.
- Init MobileAds: `LoadRewardEndCard`.
- `ShowRewarded`: `Arm`.
- `OnRewardedAdHiddenEvent`: `TryShowAfterMax` (đang hiện thì giữ `isAdsShowing`, chưa `ShowBanner`).
- `OnRewardedAdFailedToDisplayEvent`: `Cancel`.
- `OnDestroy`: `Dispose`.

Không đụng tới `CompleteRewardedVideo` và `CompleteRewardedIfNoReward`.

## 3. Firebase event (2026-11-04, **chỉ ở `relic-system`, chưa commit, chưa áp sang `main`**)

- EndCard Reward mở: bắn `SHOW_NATIVE_REWARD` (trước đây là `SHOW_ENDCARD_REWARD`) **và** `SHOW_INTER_NATIVE`.
- `SHOW_INTER_NATIVE` giờ gộp 3 trường hợp: Native Inter thường, EndCard sau Inter Max (đi qua `ShowInterNative()` nên vốn đã bắn), và EndCard sau Reward.
- Thời điểm bắn khác nhau: EndCard Reward bắn khi Native **đã mở** (Opened). Hai trường hợp còn lại bắn lúc gọi show.
- Revenue EndCard Reward gửi với tên `native_endcard_reward`.

## 4. Merge `main` → `relic-system`

Merge commit `a3b3cca7`, user đã commit. Mục đích: build bản có relic + ads EndCard. Hai conflict:
- `Loading.unity`: lấy bản `main` (`adInterId` mới, `adRewardEndCardId`, **`isMarketing: 0`**). Bên `relic-system` đang để `isMarketing: 1`, giá trị này chặn mọi ads. Build marketing thì nhớ bật lại.
- `mainTemplate.gradle.backup56.meta`: giữ GUID bên `relic-system` (nội dung file giống nhau).

Version sau merge: `1.0.14` / code `15`. EditMode 479/479 pass sau merge.

## 5. Model boss mới (2026-11-04, chưa commit)

**Roar.** Code (`BossSpineAnimator`) cần anim `roar` cùng event `roar_start` / `roar_end`.
- Goblin export mới đặt tên event là `road start` / `road end`. Mình đã đổi lại trong `goblin_boss.json` và Unity đã đọc lại đúng. **2D cần sửa tên event ở file gốc**, nếu không lần export sau sẽ ghi đè lại lỗi.
- Boss skeleton: anim roar có 4 cặp start / end và **kết thúc bằng một `roar_start` lẻ**. Hiệu ứng roar có thể bị treo nếu không có code tắt hộ. Đã báo user để nhờ 2D kiểm tra.
- Demon: OK.

**Time chém.** Anim `fight` mới dài hơn (Demon 0.87→1.13s, Goblin 0.83→1.07s, Skeleton 0.83→1.13s). Delay mới được tính bằng cách map keyframe xương `arm_re_1` từ anim cũ sang anim mới.

| Data | VFX chém (`attackVFXs[0].delay`) | Trúng đòn (`attackHitEvents[0].delay`) |
|---|---|---|
| `Boss_Goblin` | 0.25 → 0.38 | 0.35 → 0.48 |
| `Boss_Skeleton` | 0.25 → 0.34 | 0.35 → 0.42 |
| `Boss_Demon` | 0.25 → 0.42 | 0.40 → 0.55 |
| `Enemy_Goblin_Weakened Boss` | 0.25 → 0.38 | 0.33 → 0.46 |
| `Enemy_Skeleton_Weakened Boss` | 0.25 → 0.34 | 0.30 → 0.38 |
| `Enemy_Demon_Weakened Boss` | 0.25 → 0.42 | 0.30 → 0.47 |

Chưa xem bằng mắt trong Play mode; user tự test và chỉnh ±0.03 nếu cần. Miniboss dùng model khác nên không đổi.

**Level có boss lớn (để test):**

| Boss | Normal | TapJoy |
|---|---|---|
| Goblin | 3, 5, 7, 8, 32, 35, 38, 47, 73, 75 | 3, 4, 5, 8, 9, 32, 35, 38, 47, 73, 75 |
| Skeleton | 19, 30, 65, 67, 69 | 19, 22, 30, 65, 67, 69 |
| Demon | 14, 16, 18, 54, 57, 59 | 16, 54, 57, 59 |

Mọi level đều có timer 300 giây; hết giờ thì cutscene cho boss roar. Muốn test thua Goblin thì nên dùng level 32 / 38, vì ở level 7 boss quá yếu nên không thua được.

## 6. Session riêng

| Session | Kết quả |
|---|---|
| Làm lại hiệu ứng UI màn Win (`relic-system`) | Phương án "Đầy đủ" trong `WinPopup.cs` + `MultiplierSliderUI.cs`. User đã commit (`daef44e6`). `multiplierRoot` để trống được. |
| Rà soát level Normal + TapJoy và Addressables | 126 map đang dùng đều có Addressable. Đã gỡ 80 entry thừa; giữ `Map_Level80` và `Map_Level20_TJ Variant`. **Còn 3 map mất sprite chờ user sửa** (chi tiết trong session đó). Chưa commit. |

## 7. Kiểm tra / mẹo Unity CLI

- `unity recompile` bị timeout sau 30 giây khi Editor không được focus. Thay bằng `unity command recompile` rồi poll `unity command recompile_status` tới khi ra `completed`.
- Chạy test: `unity command run_tests --mode EditMode`.
- Bật `QA_SEGMENT` tạm: tạo `Assets/csc.rsp` với nội dung `-define:QA_SEGMENT`, chạy xong phải xoá file và compile lại. Kiểm tra bằng `eval` xem type `QaSegmentOverlay` còn tồn tại không.
- `unity command eval` hay báo "Main thread operation timed out" nhưng lệnh vẫn có thể đã chạy xong. Luôn kiểm tra lại bằng git diff.

## 8. Còn mở / việc của user

1. Commit trên `relic-system`: log Firebase (§3), `goblin_boss.json` (§5), 6 file delay (§5). Áp phần log Firebase sang `main` nếu cần.
2. Firebase Console: tạo `ads_inter_native_enabled` và `ads_reward_endcard_enabled` (Boolean).
3. Test trên máy:
   - EndCard Reward: xem hết, đóng sớm, Remove Ads, key `false`, Native mở chậm hơn 3 giây, banner hiện lại.
   - Inter Native khi key `false`.
4. 2D: sửa tên event roar của goblin ở file gốc; kiểm tra event roar của boss skeleton.
5. Sửa 3 map mất sprite (session rà soát level).
6. Test time chém 3 boss trong Play mode.
