# Native EndCard theo nhịp (interval) — design ngắn

**Ngày:** 2026-12-08 · **Trạng thái:** user đã duyệt

## Vì sao
Native EndCard hiện sau mọi Inter Max / Reward (khi Native sẵn sàng) → quá dày, người chơi khó chịu. Cần giảm tần suất, điều khiển bằng Remote.

## Mục tiêu / không làm
- Mục tiêu: cứ N lần xem quảng cáo thì 1 lần có EndCard (nhịp A: N=2 → Inter 2, 4, 6… có EndCard). Inter và Reward mỗi loại N riêng, bộ đếm riêng.
- Không làm: lưu bộ đếm (mỗi lần mở game đếm lại từ 0), đổi luồng Max → Native, banner, countdown, 2 cờ enabled.
- Anti-goal: màn đen không kèm EndCard; mất EndCard vĩnh viễn khi Native load chậm.

## Phương án
1. **Bộ đếm trong `AdsEndCardFlow` (chọn)** — C# thuần, đã có test, mỗi loại 1 instance.
2. Bộ đếm trong `ManagerAds` — không test được, file vốn đã dày.
3. Class pacer riêng — thừa so với quy mô.

## Thiết kế
- Remote: `ads_inter_endcard_interval`, `ads_reward_endcard_interval` (int, mặc định 2, tối thiểu 1; 0/sai → 2 + log). 1 = hành vi cũ. Đọc qua `Func<int>` mỗi lần → đổi giữa phiên áp dụng ngay.
- Đếm +1 khi Max đóng (Inter Hidden / Reward Hidden kể cả đóng sớm). Lỗi hiển thị (`Cancel`) không đếm.
- Chưa đủ N → bỏ EndCard. Đủ N nhưng Native chưa sẵn sàng → giữ bộ đếm, thử lần sau.
- Reset về 0 khi Native Opened. Timeout 3s không mở → không reset.
- Lớp phủ đen lúc `Arm` chỉ bật khi (bộ đếm + 1 ≥ N) và Native sẵn sàng.
- Inter Native dự phòng (Max chưa có): không gắn EndCard, nhưng tính +1 vào bộ đếm Inter (`CountAdWithoutEndCard`).

## Kiểm tra
EditMode: N=1 như cũ, N=2 nhịp A, Native chưa sẵn sàng giữ bộ đếm, timeout không reset, lớp phủ theo nhịp, dự phòng đếm; `AdsSegmentConfigTests` cho 2 key mới.
