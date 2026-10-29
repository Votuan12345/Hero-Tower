# Yêu cầu PLA Hero War (bản text để đọc nhanh)

Bản gốc nằm cùng thư mục:
- `Kịch bản PLA W50.xlsx`: kịch bản 3 bản PLA
- `2026_FINAL YÊU CẦU PLA CHO DEV NỘI BỘ.docx`: yêu cầu kỹ thuật Luna

Đoạn này được trích nguyên từ 2 file trên. Các link Google Doc (LunaNote.md, "Một số lưu ý khác khi tích hợp Luna") không truy cập được.

## 1. Kịch bản (xlsx, sheet 1)

**Chung:**
- Thời lượng **30s** (xlsx ghi 30–40s, docx ghi 20–30s; user chốt **30s**).
- Luôn có nút **Download** trên màn chơi, bấm vào là chuyển thẳng tới store.
- Người chơi **không tương tác trong 5s** → hiện icon ngón tay nhắc thao tác.
- Một file HTML chạy được cả **ngang và dọc** (responsive).
- Chỉ xuất bản **Unity Ads** bằng Luna.
- **Không dùng nhạc nền**, file build **< 5MB**, bỏ hết UI không cần thiết.

**PLA 1:**
- Mở đầu: quái gào thét, kèm âm thanh gào.
- Giao diện như ingame, bàn tay hướng dẫn tap vào quái để di chuyển tới đánh. Text: **"Tap to defeat monster"**.
- Người chơi đánh bại quái → popup **"Next boss"** → tap thì sang store.

**PLA 2:**
- Mở đầu: 2 boss cho chọn. Text: **"Choose Boss to fight"**.
  - User chốt: 2 boss nữ là **boss xương (Skeleton)** và **demon**, kèm 2 map tương ứng. User tự chọn level.
- Tap 1 boss → vào màn chơi của boss đó. Chơi như ingame, có bàn tay và text "Tap to defeat monster".
- Chọn level ít bước, chỉ **4–5 lần tap** là xong.
- Win → popup **"Next level"**, có bàn tay mời tap → store.

**PLA 3:**
- **Level 6 (id = 5)**.
- Cảnh đầu: cô gái khóc, quái gào. Nhân vật đứng cạnh, bàn tay hướng dẫn tap vào cô gái. Text: **"Could you save her"**.
- Nhân vật lao tới thì bị quái đánh bại → popup **"Let's restart"**.
- Bấm vào → màn chơi ingame, bàn tay hướng dẫn tap quái nhỏ ("Tap to defeat monster") → đánh quái nhỏ → đánh BOSS → cứu cô gái.
- Win → popup **"Next boss"** → store.

Cả 3 bản: luôn có icon Download; 5s không tương tác thì hiện bàn tay.

## 2. Yêu cầu kỹ thuật (docx), các điểm chính

**Đầu ra:**
- Build bằng **Luna Plugin bản Lite**, không nâng Pro.
- Chỉ cho **Unity Ads**, file **< 5MB** (bắt buộc).
- Responsive dọc và ngang. Hình không vỡ, không nhoè.
- Có nút CTA tải game. CTA hiện trong 3–5s cuối.

**Gameplay:**
- 20–30s, chỉ thể hiện mechanic chính.
- Có điểm bắt đầu và kết thúc rõ ràng, có Win hoặc Lose.
- **Bấm Play trong Editor phải chạy hết luồng tới popup Win/Lose.**

**Source:**
- Scene riêng, chạy độc lập, không phụ thuộc flow game.
- KHÔNG có: Login, Home, Loading, Shop, Collection, Save, Notification, Analytics, IAP, Network.
- Khuyến khích thiết kế để dễ tái sử dụng cho các PLA sau.

**Tối ưu:**
- Chỉ giữ asset đang dùng. Nén PNG, giảm resolution, sprite sheet nhỏ.
- Font chỉ giữ ký tự cần.
- Bỏ audio, script, prefab, SDK không dùng (Firebase, AppsFlyer, Adjust, MAX, IronSource, FB, AdMob…).

**Tránh hoặc phải kiểm tra tương thích:**
- Odin, UniTask, UniRx, NavMesh, Vibration, HDRP, URP (nếu không cần), Reflection Probe, Addressables, Runtime Asset Loading.
- Physics phức tạp, Post Processing, shader phức tạp, Reflection.
- Hạn chế `Update()`, ưu tiên event, coroutine, timer.
- Pool thay cho Instantiate/Destroy liên tục.
- Không để lại `Debug.Log` hay code test trong bản cuối.

**Bàn giao:**
- File PLA + source Unity + ghi chú.
- Không tự sửa gameplay để giảm dung lượng nếu chưa có xác nhận của MKT/UA.

**Checklist hoàn thành:**
- Đúng gameplay.
- Build Luna Lite OK, < 5MB, upload Unity Ads OK.
- Không có compile error, console error, missing reference.
- Mượt, không crash, không lag.
- Chạy **Project Diagnostics** của Luna, không còn lỗi nghiêm trọng.

**Khi vượt 5MB, kiểm tra theo thứ tự:** asset không dùng vẫn bị bundle → sprite sheet lớn → texture resolution → PNG chưa nén → font → audio → plugin/SDK → library → script → asset trùng.

**Tài liệu Luna:** https://docs.lunalabs.io/docs/playable/getting-started/limitations
