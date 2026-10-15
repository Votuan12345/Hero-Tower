# TapJoy Level Set — Design

Ngày: 2026-10-09 · Nhánh: `main` (đã merge `Dev_TapJoy`) · Trạng thái: đã duyệt thiết kế, chưa commit

## 1. Mục tiêu

Một bản game duy nhất, không build TapJoy riêng. User được chia thành hai nhóm theo `Campaign_Name` (AppsFlyer → User Property → Remote Config):

- **Nhóm thường:** chơi bộ level hiện đang phát hành (80 level của `main`).
- **Nhóm TapJoy:** chơi bộ level TJ (80 level, nằm trong `Data/Configs/TapJoy/`).

Remote Config trả về cả ads config (đã có, xem [[2026-10-08-ads-campaign-segment-design]]) và lựa chọn bộ level.

## 2. Quyết định đã chốt

| # | Vấn đề | Quyết định |
|---|---|---|
| D1 | Key Remote Config chọn bộ | `level_set` = `normal` \| `tapjoy`, mặc định `normal`, điều kiện theo `Campaign_Name` |
| D2 | Lần cài đầu chưa có campaign | Chờ tối đa **5 giây** để có campaign và config. Hết giờ → dùng `normal`. Lần mở sau áp dụng kết quả thật |
| D3 | Đã có lựa chọn lưu sẵn | Dùng ngay lúc khởi động (PlayerPrefs, cùng cơ chế với ads config) |
| D4 | Tiến độ khi đổi bộ | Giữ nguyên số level (`CurrentProgressLevelId`), không reset, không lưu riêng từng bộ |
| D5 | Event TapJoy | `level_tj_start`, `level_tj_complete`, `level_tj_fail` — **chỉ** nhóm TapJoy |
| D6 | Event thường | `level_start`, `level_complete`, `level_fail` — **chỉ** nhóm thường, cùng parameter |
| D7 | `rewarded_ad_complete` | Bắn cho cả hai nhóm: `level_id`, `level_type`, `placement` |
| D8 | Timeout | Tính là fail cho cả hai nhóm |
| D9 | Event `Level_*_N` hiện có | Giữ nguyên cho mọi nhóm, không đổi tên |

## 3. Kiến trúc

### 3.1 Hai database

- Hai asset `LevelDatabaseSO` riêng:
  - `LevelDatabase_Normal` — 80 entry, lấy đúng thứ tự từ `main` (`levelId` 0..79).
  - `LevelDatabase_TapJoy` — 80 entry TJ, giữ nguyên thứ tự hiện tại.
- Mỗi database có `loopStartLevel` riêng (mặc định trong code là 20). Phải set lại cho đúng từng bộ trong Inspector, vì hai bộ có số level bằng nhau nhưng nội dung khác nhau.
- `Level_F51M` không đưa vào database thường (không dùng).

### 3.2 Chọn bộ level

- `GameManager` giữ hai trường Inspector: `levelDatabaseNormal`, `levelDatabaseTapJoy`. Trường `levelDatabase` hiện tại được thay bằng hàm chọn theo nhóm.
- `LevelLoader` được tạo **sau khi** đã chọn database, không còn tạo ngay trong `Awake` với database cố định (hiện tại tạo tại dòng 117 và 253 của `GameManager.cs`).
- Lựa chọn hiện tại lưu trong một class nhỏ (ví dụ `LevelSetSelector`), gồm: giá trị đang dùng, hàm đọc/ghi PlayerPrefs, và hàm áp dụng khi Remote Config trả về.

### 3.3 Luồng khởi động

```
Khởi động
 ├─ Có lựa chọn lưu sẵn? ── Có ──► dùng ngay (D3)
 └─ Không (lần đầu)
      └─ Chờ tối đa 5s để có campaign + Remote Config (D2)
           ├─ Có kết quả  ──► lưu lựa chọn, dùng bộ tương ứng
           └─ Hết giờ      ──► dùng `normal`, lưu lại lựa chọn mặc định
Lần mở sau: nếu Remote Config trả về bộ khác với bộ đang lưu → cập nhật lưu, áp dụng ở lần mở kế tiếp (D4: tiến độ không đổi)
```

Ghi chú: thời gian chờ chỉ áp dụng khi chưa có lựa chọn lưu sẵn. Không chặn các lần mở sau.

### 3.4 Event

- `GameManager` đã có các điểm bắn event: `StartLevel`, `HandleLevelFailed`, `HandleLevelTimeUp`, `TriggerLevelComplete`.
- Thêm điều kiện theo nhóm:
  - Nhóm TapJoy → bắn `level_tj_*` (D5).
  - Nhóm thường → bắn `level_*` (D6).
  - Luôn giữ các event `Level_*_N` hiện có (D9).
- `rewarded_ad_complete` không đổi điều kiện (D7). Hook trong `ManagerAds` giữ nguyên (`// [TapJoyEvent]`).
- Hàm `GetLevelPlayDurationSec` và `_levelPlayStartTime` giữ nguyên logic đã làm.

## 4. Dữ liệu

- Hai database như mục 3.1.
- **Chia sẻ MapGraph:** đang chờ quyết định. Hiện có 11 cặp map TJ trùng nội dung với map thường (TJ 15, 17, 18, 41–45, 51–53). Prefab của các cặp này không giống nhau ở cấp file. Chưa làm bước này cho đến khi bạn quyết định (xem mục 7).
- Không xoá các file TJ hiện có trong bước này.

## 5. Kiểm thử

- **EditMode:** logic chọn bộ (`LevelSetSelector`) — trường hợp có lưu sẵn, lần đầu có campaign, lần đầu hết giờ, Remote Config đổi bộ giữa hai lần mở.
- **Thủ công trên thiết bị:**
  - User TJ (campaign hợp lệ) → vào đúng bộ TJ, bắn `level_tj_*`.
  - User thường (organic hoặc không campaign) → bộ thường, bắn `level_*`.
  - Lần cài đầu mạng chậm → sau 5 giây vào bộ thường, lần mở sau đúng bộ.
  - Đổi bộ giữa chừng → tiến độ giữ nguyên số level.
- Log tiền tố `[LevelSet]` để kiểm tra.

## 6. Ngoài phạm vi

- Không đổi cấu trúc `LevelConfigSO`, `MapGraphSO` hay prefab.
- Không đổi Remote Config của ads (đã có).
- Không tự động gộp hay xoá map trùng (làm sau khi có quyết định ở mục 7).

## 7. Việc còn mở

1. **Map trùng (11 cặp):** dùng chung MapGraph hay giữ bản riêng? Và prefab: có chấp nhận dùng prefab của bộ thường không?
2. **Entry lệch của database `main`:** database có 81 entry, 80 khớp với `Levels/`. Cần xác định entry còn lại trỏ tới asset nào trước khi nhập vào `LevelDatabase_Normal`.
3. **Số level trong Inspector:** bạn sẽ tự set. Mình sẽ kiểm tra lại sau khi bạn xong.
