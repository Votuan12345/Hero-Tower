# Hướng dẫn test — User Normal và User TapJoy

Áp dụng cho code Segmentation V4 (spec `docs/superpowers/specs/2026-10-09-tapjoy-segmentation-v4-design.md`).
Nội dung 30 level TapJoy đã test xong → tài liệu này test **luồng**: chọn bộ level, khoá, đổi bộ, kịch bản ads, event.

---

## 0. Chuẩn bị

### 0.1 Bảng kỳ vọng (dùng để đối chiếu mọi bài test)

| Mục | Normal | TapJoy |
|---|---|---|
| Bộ level | `LevelDatabase_Normal` | `LevelDatabase_TapJoy` (Level 1 giống Normal) |
| AOA lần mở đầu tiên sau khi cài | Không | Không (lần cài đầu chưa biết là TJ — đã chấp nhận) |
| AOA mở lại game / quay lại từ app khác | Có | Có |
| Banner | Có, xuyên suốt | Có, xuyên suốt |
| Inter Win / Lose / Hết giờ | Có (từ Level 2) | Có (từ Level 1) |
| Inter khi bấm Home / Replay trong level | Có (từ Level 2) | **Không** |
| Inter khi chọn node (Backup) | **Không**, kể cả bật flag | Chỉ khi `ads_backup_inter_enabled = true` |
| Thời gian chờ inter | `ads_start_delay_sec` (inter đầu), `ads_interstitial_interval_sec` (các lần sau) | Như Normal, giá trị theo condition TJ |
| Video Meter tự hiện | Từ Level 5, 1 lần/ngày, sau inter thứ 3 **trong ngày** | Từ Level 3, 1 lần/session, sau inter thứ 3 **trong session** |
| IAP Remove Ads tự hiện | Từ Level 5, 1 lần/ngày, sau inter thứ 2 trong ngày | Như Normal |
| Event level | `level_start` / `level_complete` / `level_fail` | `level_tj_start` / `level_tj_complete` / `level_tj_fail` |
| `rewarded_ad_complete.level_type` | `normal` | `tapjoy` |

Ghi chú: "Level N" = level hiển thị (bắt đầu từ 1). Lúc chưa xác định (Unresolved) user chạy **kịch bản Normal tạm thời**.

### 0.2 Log cần lọc
Mọi bài test đều đối chiếu log. Prefix:
- `[LevelSet]` — `Startup: Unresolved` / `Startup: Locked X`, `Locked: X (attribution|remote)`, `Switched to X at level N`, `Attribution failed, still unresolved`, `Invalid level_set ...`
- `[AdsSegment]` — `Campaign saved: ...`, `Config: {...}`, `Rewarded closed without reward`, `Rewarded reward arrived after completion, ignored`
- `AppsFlyer onConversionDataSuccess: ...` (in bằng LogError — bình thường, không phải lỗi)

Android:
```bash
adb logcat -s Unity | findstr /R "LevelSet AdsSegment AppsFlyer"
```

### 0.3 Firebase DebugView (xem event + user property realtime)
```bash
adb shell setprop debug.firebase.analytics.app com.count.conquer.hero.power
```
Firebase Console → Analytics → DebugView → chọn thiết bị. Tắt sau khi test:
```bash
adb shell setprop debug.firebase.analytics.app .none.
```

### 0.4 Reset dữ liệu giữa các bài
- **Thiết bị:** gỡ app rồi cài lại (hoặc Settings → Apps → Hero Power → Storage → Clear storage). Bắt buộc với mọi bài "cài mới".
- **Editor:** `Edit → Clear All PlayerPrefs` (xoá cả `LevelSet_Saved`, `AdsSegment_Campaign`, `AdsSegment_Config`, `isFirstOpen`). Nút "Clear Saved Campaign + Config" trong Ads Segment Debug **không** xoá `LevelSet_Saved`.

### 0.5 Build để test ads thật
- `ManagerAds.isMarketing = false` (scene Loading hiện là `0`). Bật `isMarketing` thì **không có ads** và RV luôn thành công → không test được ads.
- QA Panel chỉ bật khi `isMarketing = true`, nên test ads trên máy thì đi level bằng cách chơi thật (hoặc dùng bản QA riêng cho phần level, không cho phần ads).
- Thời gian chờ inter mặc định 90s/120s → test lâu. Nhờ MKT đặt giá trị test nhỏ (ví dụ delay 0, interval 30) trong một condition chỉ áp cho thiết bị test, hoặc chấp nhận chờ.

---

## A. Test nhanh trong Editor (logic, không có attribution thật)

Trong Editor, AppsFlyer không gửi callback và Firebase Analytics không đẩy user property lên RC → **không test được luồng TJ thật**. Dùng override để kiểm kịch bản.
Inter trong Editor: MAX hiện **quảng cáo giả (stub)** toàn màn hình nếu ad unit đã load xong (chờ vài giây sau khi vào game). Nếu không thấy stub, xem cảnh báo `Interstitial ... is not ready` trong Console — khi đó kiểm phần inter trên thiết bị (mục B). Theo dõi thêm `AdsCountDownManager` trong Inspector (nhóm Debug: trạng thái countdown).
Công cụ: `Tools → Level Set Debug` và `Tools → Ads Segment Debug`. Mở scene `Main` (scene `Loading` không có GameManager).

> ⚠️ Đừng dùng "Simulate Conversion Data" với campaign TJ rồi "Fetch Remote Config Now" trong Editor để test TJ: RC không thấy `Campaign_Name` nên trả `normal` và sẽ **khoá Normal** vào PlayerPrefs. Nếu lỡ làm, `Edit → Clear All PlayerPrefs`.

### A1. Kịch bản Normal
1. Level Set Debug → **Dùng bộ Normal**. Ads Segment Debug → Override: `ads_enabled` ✓, `ads_interstitial_enabled` ✓, delay `0`, interval `10`, backup ✓ → **Apply Override** (sau khi Play).
2. Play, chơi Level 1 thắng → **không** có inter.
3. Level 2: bấm **Replay** → có inter (stub MAX). Chờ 10s, bấm **Home** → có inter.
4. Trong level, chọn node → **không** có inter dù backup ✓.
5. Thắng / thua Level 2+ → có inter khi đủ 10s.

### A2. Kịch bản TapJoy
1. Level Set Debug → **Dùng bộ TapJoy**, Play lại. Apply Override như A1.
2. Level 1 thắng → **có** inter.
3. Bấm Home / Replay → **không** có inter.
4. Chọn node (không phải node item xem RV) → có inter khi đủ cooldown. Tắt backup trong override → không còn.

### A3. Trạng thái Unresolved trong Editor
1. Level Set Debug → **Tắt override**. `Edit → Clear All PlayerPrefs`. Play.
2. Log `[LevelSet] Startup: Unresolved`, vào Level 1 ngay (không chờ 5s). Level Set Debug: Locked = `(chưa khoá)`.
3. Bấm Play nhiều lần / về Home rồi Play lại → không lỗi, vẫn bộ Normal.

---

## B. Test trên thiết bị (Android) — luồng thật

### Cách tạo user TapJoy trên máy test
Cần UA/MKT (có quyền AppsFlyer dashboard):
1. Đăng ký máy test trong AppsFlyer (SDK Integration Test / Test devices, bằng GAID).
2. Tạo attribution link có campaign TJ, ví dụ `c=TJ_CPE_TEST_com.count.conquer.hero.power_AND`.
3. **Gỡ app** → mở link trên trình duyệt của máy → cài APK/bản store → mở game.
Kết quả mong đợi: `onConversionDataSuccess` có `"af_status":"Non-organic"` và `"campaign":"TJ_..."`.

User Normal có campaign: làm tương tự với campaign không chứa `TJ` (ví dụ `c=FB_TEST_01`). User organic: cài thẳng không qua link.

### B1. Normal — organic, cài mới
1. Gỡ app, cài APK, mở game.
2. **AOA:** lần mở đầu không có AOA.
3. Log: `Startup: Unresolved` → `AppsFlyer onConversionDataSuccess: {... "af_status":"Organic" ...}` → `[LevelSet] Locked: Normal (attribution)`.
4. Level 1: chơi ngay. Thắng / thua / Home / Replay → **không** inter.
5. Level 2+: khi đủ thời gian chờ → inter ở Win, Lose, Home, Replay. Chọn node → **không** inter.
6. DebugView: event `level_start`, `level_complete` (có `level_id`, `duration`), `level_fail`; **không** có `level_tj_*`; **không** có user property `Campaign_Name`.
7. Xem 1 RV trong level (booster / revive / x2) → `rewarded_ad_complete` với `level_type = normal`.
8. Tắt hẳn app, mở lại → **có AOA**; log `Startup: Locked Normal`.

### B2. TapJoy — campaign TJ, cài mới
1. Cài qua link TJ (mục trên), mở game.
2. Log: `Campaign saved: TJ_...` → `[AdsSegment] Config: {...}` (giá trị condition TJ) → `[LevelSet] Locked: TapJoy (remote)`.
3. DebugView → User properties: `Campaign_Name` = **36 ký tự đầu** của tên campaign (ví dụ `TJ_CPE_DR_com.count.conquer.hero.pow`). Nếu không thấy property → condition TJ sẽ không bao giờ khớp: báo dev.
4. Level 1 vẫn là level chung. Nếu khoá xong trong lúc đang chơi Level 1 → sang Level 2 sau khi thắng: log `[LevelSet] Switched to TapJoy at level 2`, Level 2 là level TJ.
5. Inter: từ Level 1 ở Win / Lose (khi đủ thời gian chờ). Home / Replay → **không**.
6. Backup: MKT bật `ads_backup_inter_enabled = true` trong condition TJ → chọn node có inter; tắt → không.
7. DebugView: `level_tj_start`, `level_tj_complete`, `level_tj_fail`; **không** có `level_start`/`level_complete`/`level_fail` (sau khi đã chuyển sang TJ). `rewarded_ad_complete.level_type = tapjoy`.
8. Tắt app, mở lại → log `Startup: Locked TapJoy`, có AOA, level tiếp tục bộ TJ.

### B3. Normal — campaign không phải TJ
1. Cài qua link `c=FB_TEST_01`.
2. Log `Campaign saved: FB_TEST_01` → `Locked: Normal (remote)`. DebugView có `Campaign_Name = FB_TEST_01`.
3. Hành vi như B1 từ bước 4.

### B4. Attribution về muộn / offline lần đầu
1. Gỡ app, **bật chế độ máy bay**, cài (link TJ đã mở trước đó trong 24h), mở game.
2. Log `Startup: Unresolved`, không có `Locked`. Chơi Level 1, Level 2 → bộ Normal tạm thời, event `level_*` (normal).
3. Tắt máy bay **giữa Level 2** → khi có callback + RC: log `Locked: TapJoy`. Level 2 đang chơi **không đổi**.
4. Thắng Level 2 → Level 3: log `Switched to TapJoy at level 3`, level TJ, event chuyển sang `level_tj_*`.
5. Biến thể: offline cả session → tắt app → mở lại khi có mạng → log vẫn `Startup: Unresolved` rồi `Locked: ...`; level đầu tiên của lần mở này dùng đúng bộ đã khoá.

### B5. Giữ cố định sau khi khoá
1. User đã `Locked TapJoy` (B2). Bật máy bay, mở game → vẫn bộ TJ, log `Startup: Locked TapJoy`.
2. Nếu MKT tạm sửa RC trả `level_set = normal` cho máy test → mở lại game: vẫn TJ, **không** có log `Locked: Normal`.
3. Tương tự user `Locked Normal` không bị chuyển sang TJ.

### B6. Không đổi bộ khi chơi lại / revive
1. Ở B4 bước 3 (khoá TJ giữa Level 2): thua → **Revive** → vẫn level Normal đang chơi.
2. Thua → **Restart** (hoặc Replay) → vẫn Level 2 bản Normal, **không** có log `Switched`.
3. Chỉ khi thắng sang level mới mới đổi.

### B7. RV — xem hết và đóng sớm
1. **Xem hết** RV (booster, revive, x2, item RV trong map, treasure): nhận thưởng; event `rewarded_ad_complete`.
2. **Đóng sớm** RV (bấm X trước khi đủ thời gian):
   - Nút Revive / x2 bấm lại được.
   - Item RV trong map: item bị bỏ qua, player đi tiếp được (không bị khoá input).
   - Log `[AdsSegment] Rewarded closed without reward`; **không** có `rewarded_ad_complete`.
   - Sau đó inter vẫn hiện bình thường ở các lần end level kế tiếp (bộ đếm inter không bị kẹt).
3. Sau khi xem RV xong, inter end level không bị chặn thêm thời gian (bonus cooldown = 0, trừ khi MKT đặt `Inter_Rewarded_Cooldown_Bonus`).

### B8. Offer Video Meter / IAP
Normal (B1/B3):
1. Trước Level 5: không tự hiện Video Meter / IAP.
2. Từ Level 5: sau inter thứ 2 trong ngày → Win popup kế tiếp hiện **IAP Remove Ads** (1 lần/ngày).
3. Sau inter thứ 3 trong ngày → Win popup kế tiếp hiện **Video Meter** (1 lần/ngày). Cùng lúc đủ cả hai → IAP trước, Video Meter ở Win sau.
4. Tắt mở lại game cùng ngày → Video Meter **không** hiện lại. Đổi ngày máy (hoặc clear data) để test lại.

TapJoy (B2):
1. Từ Level 3: sau inter thứ 3 **trong session** → Video Meter tự hiện ở Win popup kế tiếp, 1 lần/session.
2. Tắt mở lại game → đếm lại từ 0, có thể hiện lại trong session mới.
3. IAP như Normal.

### B9. AOA
1. Cài mới (Normal hoặc TJ): lần mở đầu **không** AOA.
2. Mở lại: có AOA (khi `ads_enabled = true`).
3. Đang chơi → về màn hình chính máy / app khác → quay lại → có AOA (không hiện khi đang xem inter/RV).

### B10. `ads_enabled = false` (NOADS) — nếu MKT có condition
1. Máy test thuộc condition NOADS: không AOA, không banner, không inter.
2. **RV vẫn có** (Rewarded độc lập với `ads_enabled`).
3. User TJ + NOADS: vẫn bộ level TapJoy.

---

## C. Checklist nhanh trước khi release

- [ ] B1 Normal organic: khoá Normal, ads đúng bảng 0.1
- [ ] B2 TapJoy: `Campaign_Name` 36 ký tự trên DebugView, khoá TapJoy, Level 2 là TJ, event `level_tj_*`
- [ ] B3 campaign không TJ → Normal
- [ ] B4 attribution muộn → đổi bộ ở level kế tiếp, không giữa level
- [ ] B5 đã khoá không đổi khi offline / RC trả khác
- [ ] B6 Restart / Revive không đổi bộ
- [ ] B7 RV đóng sớm không kẹt nút / input / inter
- [ ] B8 Video Meter Normal theo ngày (L5), TapJoy theo session (L3); IAP từ L5
- [ ] B9 AOA không ở lần mở đầu, có ở lần sau và khi resume
- [ ] Firebase Console đã cấu hình theo spec §9 (default = Normal, condition TJ gán `level_set = tapjoy`, NOADS không gán `level_set`)
