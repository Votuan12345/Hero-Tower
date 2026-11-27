# Pet đi theo dấu chân player — Design (2026-11-23)

## Mục đích

Hiện pet bám một điểm cố định `player + followOffset` (x lật theo hướng player), `SmoothDamp` tới đó, cách quá 6 thì snap. Hệ quả:
- Player quay đầu → điểm lật sang phía kia → pet bị kéo vụt qua người player (giật).
- Player đi xa → snap tức thời (giật).
- Path player gấp khúc / lên xuống → điểm "sau lưng 3 đơn vị ngang" không nằm trên đường → pet đi bộ đứng trên không.

Muốn: pet đi đúng đường player đã đi, giữ khoảng cách, chỉ đi khi player xa hơn khoảng cho trước, xa thì tăng tốc đuổi; quay đầu theo player; player quay đầu tại chỗ thì pet nhảy ra sau lưng player đúng hướng.

**Non-goals:** không đổi talent/hiệu ứng pet, không đổi cách player di chuyển, không thêm pathfinding.
**Anti-goals:** pet đi xuyên qua người player; pet đi bộ lơ lửng; Player biết về pet.

## Phương án đã cân nhắc

- **A. Pet tự ghi dấu chân player (CHỌN).** Đọc `player.transform.position` mỗi frame, lưu điểm khi player đi thêm ≥ bước ghi. Không sửa Player, bắt được mọi kiểu di chuyển (path, tới node, công chúa, knockback). Pet trễ một nhịp — không sao vì pet vốn đi sau.
- B. Pet đọc `worldPath` sắp đi từ `PlayerMovementController` — chính xác nhưng phải mở API/event ở ~5 kiểu di chuyển, dễ sót, đụng chỗ đang refactor.
- C. Giữ điểm sau lưng, kéo về đường gần nhất + làm mượt — nhanh nhưng không đi đúng đường player, không đúng ý.

## Hướng phụ thuộc

```
PetController (MonoBehaviour, mỏng) ──► PetFollowLogic (C# thuần, test được)
PetController ──đọc──► PlayerController (position, IsFacingRight, CurrentNode.Neighbors)
Player ✗ không biết pet
```

## Hành vi

Ký hiệu: `D` = khoảng nghỉ = `|followOffset.x|` (hiện 3), `H` = độ cao bay = `followOffset.y` (pet đi bộ 0, Dragon/Reaper/Phoenix 2).

1. **Dấu chân:** danh sách điểm chân player, thêm điểm khi player cách điểm cuối ≥ 0.2. Pet đứng tại điểm trên dấu chân (+H cho pet bay) → pet đi bộ không lơ lửng.
2. **Đứng / đi:** khoảng cách thẳng pet–player ≤ D → đứng yên. > D + 0.3 (trễ để không rung) → đi dọc dấu chân về phía player, dừng khi ≤ D. Xoá các điểm dấu chân pet đã đi qua.
3. **Tốc độ:** `followSpeed` (mặc định 7.75 = tốc độ player) khi lệch ít; lệch càng nhiều càng nhanh, tối đa `maxFollowSpeed` (mặc định 16). Tăng/giảm tốc mượt (gia tốc), anim move theo tốc độ như hiện tại.
4. **Hướng mặt:** đang đi → nhìn theo hướng đi (theo x); đứng → nhìn cùng hướng player.
5. **Player đi ngược về phía pet:** pet đứng chờ (không đi ngược vào người player). Khi player đã đi qua pet và lại xa hơn D, dấu chân phía trước pet là đường player vừa đi qua pet → pet đi theo. Cụ thể: khi player đang trong khoảng D của pet thì xoá dấu chân, chỉ giữ từ vị trí player hiện tại (pet và player gần nhau, nối thẳng không lơ lửng đáng kể).
6. **Player quay đầu đứng yên** (thường quay mặt về quái): khi player không di chuyển, pet đứng trước mặt player (cùng phía hướng player nhìn) liên tục ≥ 0.3s:
   - Tìm chỗ sau lưng: các đoạn `CurrentNode → neighbor` (và `CurrentNode` nếu player đứng lệch tâm) — chọn điểm trên đoạn hướng ra phía sau lưng player (dấu x ngược hướng nhìn), cách player ~D (kẹp trong độ dài đoạn).
   - Có chỗ → pet quay mặt về phía chỗ đó, nhảy vòng (`PetArc`), đáp, quay lại cùng hướng player; dấu chân reset về điểm đáp + player.
   - Không có → đứng yên, chỉ quay mặt cùng hướng player. (User chốt.)
   - Pet bay: bay vòng thay vì nhảy (cùng đường cong, cộng H).
7. **Teleport:** player nhảy > `snapDistance` (6) trong 1 frame, hoặc pet cách player > khoảng rất xa (vd. 15) → xoá dấu chân, đặt pet tại điểm sau lưng player (như hiện tại).
8. **Bận (talent/chắn đạn) / thắng:** giữ nguyên — đang bận thì không follow. Hết bận: dấu chân reset về [vị trí player], pet đi về như bước 2.
9. **Điểm nghỉ thay `FollowTarget()`:** các chỗ đang dùng (`PetReviveContext.FollowPosition`, Mushroom hop về sau guard, `SnapToPlayer`) dùng "điểm nghỉ" = điểm trên dấu chân cách player D (không có thì điểm sau lưng như hiện tại).

## Thiết kế code

- `Gameplay/Pet/PetFollowLogic.cs` (C# thuần): giữ dấu chân + trạng thái; `Tick(playerPos, playerFacingRight, playerMoving, dt) → (petPos, facingRight, speed)`; `Reset(...)`, `RestSpot`, kiểm tra cần nhảy. Hàm chọn chỗ sau lưng nhận danh sách đoạn (Vector3 cặp) để test không cần MapNode.
- `PetController`: thay khối follow trong `LateUpdate` bằng gọi logic; phần nhảy dùng `RunBusyAsync` + đường cong `PetArc` như `HopAsync`. `moving` lấy từ tốc độ logic trả về thay cho `_velocity`.
- `PetDataSO` [Header Follow]: giữ `followOffset` (đổi tooltip: x = khoảng cách, y = độ cao bay), thêm `followSpeed`, `maxFollowSpeed`, `hopHeight`, `hopDuration`. `followSmoothTime` dùng làm thời gian tăng tốc (giữ tên, không vỡ asset).
- `PetVfxPreviewer` dùng `followOffset` để đặt vị trí ban đầu — giữ nguyên.

## Kiểm tra

- EditMode test cho `PetFollowLogic`: đứng yên trong D; đi khi > D; tốc độ tăng theo khoảng cách & kẹp max; pet nằm trên dấu chân (đường chữ L không cắt góc lơ lửng); player đi ngược thì pet không đi vào player; chọn chỗ sau lưng đúng hướng / không có đoạn → null; teleport reset.
- Play test: đi xa, quay đầu đi tiếp, quay mặt về quái tại chỗ, đi chéo/lên xuống, teleport pad, talent từng pet xong quay về, pet bay.

## Để builder quyết

Hằng số bước ghi 0.2, trễ 0.3, thời gian chờ nhảy 0.3s, gia tốc — chỉnh số khi Play test; để `[SerializeField]` trên PetController hoặc field PetDataSO tuỳ cái nào gọn.
