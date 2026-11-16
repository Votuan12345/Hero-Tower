# Bước 5d-2b — Khoá input theo lý do: Tutorial

Ngày 2026-11-12, branch `relic-system`. Sau 5d-2a (LevelFlow + Relic). Bước cuối của 5d.

## 1. Mục đích

Tutorial khoá/mở input player bằng lý do riêng `Tutorial` thay vì ghi chung `Busy` với state player → tutorial không còn mở đè khoá của player, và state/luồng khác không mở được khoá của tutorial.

## 2. Hiện trạng (vị trí → nguyên nhân → hậu quả)

Mẫu chung của 7 tutorial: đầu bước `SetInputEnabled(false)` → `TutorialTargetingUtility.FocusHighlightWaitSelectionAsync` mở `SetInputEnabled(true)` cho người chơi tap đúng node → `finally` `SetInputEnabled(true)`.

| Vị trí | Vấn đề |
|---|---|
| `finally` của Ambush:95, Lever:96, Teleport:98, WeaponTrap:126, PhaseDoor:93 | Mở `Busy` vô điều kiện. Lúc đó player vừa tap → đang `Moving`/đánh (state đã khoá `Busy`) → tutorial **mở đè** khoá của state |
| `PhaseDoorTutorialManager:65` (comment chữa cháy) | `ResumeAfterPhaseGoal` vừa mở `Busy` → tutorial phải khoá lại |
| `LevelIntroFlow.CompleteIntroWithTutorialsAsync` khoá `Busy` (dòng ~182) | Giữ player không đi được trong lúc Gameplay/Booster tutorial; tutorial mở `Busy` khi chờ tap. Nếu tutorial chuyển sang lý do riêng mà dòng này còn → `Busy` khoá mãi, tap bị chặn |
| `GameplayTutorialManager:74` `finally` **khoá** `Busy` | Để intro mở lại bằng `EnablePlayerInputIfIdle` |
| `BoosterTutorialManager` bước nút booster | Không tự khoá player — dựa vào khoá `Busy` của intro |

## 3. Hướng phụ thuộc đích

```
7 TutorialManager, TutorialTargetingUtility ──► PlayerController.LockInput/UnlockInput(Tutorial)
```

Không đổi chiều; không thêm lớp.

## 4. Thiết kế

Quy tắc: tutorial **khoá `Tutorial` suốt thời gian chạy**, `finally` nhả. Cửa sổ "tap đúng node" = `UnlockInput(Tutorial)` trong utility (overlay chặn tap chỗ khác như cũ).

| File | Đổi |
|---|---|
| `TutorialTargetingUtility:100` | `SetInputEnabled(true)` → `UnlockInput(Tutorial)` |
| `GameplayTutorialManager` | Sau `_isRunning = true`: `LockInput(Tutorial)`. Swipe/Zoom/TapEnemy: `SetInputEnabled(false)` → `LockInput(Tutorial)`; TapEnemy mở chờ tap (193) → `UnlockInput(Tutorial)`. `finally` (74) `SetInputEnabled(false)` → `UnlockInput(Tutorial)` |
| `BoosterTutorialManager` | Sau `_isRunning = true`: `LockInput(Tutorial)` (thay khoá `Busy` của intro cho bước nút booster). Bước Divine Sword: 143 → `LockInput(Tutorial)`, 147 → `UnlockInput(Tutorial)`. `finally` thêm `UnlockInput(Tutorial)` |
| `AmbushTutorialManager` 79 / 95 | `LockInput(Tutorial)` / `UnlockInput(Tutorial)` |
| `LeverTutorialManager` 105 / 96 | như trên |
| `TeleportTutorialManager` 107 / 98 | như trên |
| `WeaponTrapTutorialManager` 135, 174 / 126 | như trên (174: khoá lại cho bước trap sau cửa sổ tap cung) |
| `PhaseDoorTutorialManager` 67 / 93 | như trên; **xoá comment chữa cháy** dòng 65 |
| `LevelIntroFlow.CompleteIntroWithTutorialsAsync` | **Xoá** `_player.SetInputEnabled(false)` đầu hàm (còn `LockInput(LevelFlow)`). Comment trước `UnlockInput(LevelFlow)` sửa lại: "Tutorial tự khoá `Tutorial` + mở khi chờ tap". `EnablePlayerInputIfIdle` cuối hàm giữ nguyên |

Không có khe hở: intro nhả `LevelFlow` rồi gọi tutorial cùng frame, tutorial khoá `Tutorial` ở phần đồng bộ đầu hàm (trước `await` đầu tiên). Tutorial bị huỷ (Restart/Home) → `finally` nhả.

Camera input, HUD gate: không đổi.

## 5. Hành vi

Giữ nguyên, trừ khác biệt **có chủ đích**:
1. Tutorial kết thúc không còn mở đè `Busy` khi player đang di chuyển/đánh sau cú tap hướng dẫn (trước: input mở sớm giữa lúc player bận; tap thường vẫn bị TapInput chặn vì không ở Idle, nên khác biệt thấy được rất nhỏ).
2. Bước nút booster: player bị khoá bởi chính Booster tutorial thay vì khoá của intro — kết quả như cũ.
3. Sau Gameplay tutorial: `finally` không khoá `Busy` nữa; player lúc đó đang đi/đánh (state tự khoá) và intro gọi `EnablePlayerInputIfIdle` ngay sau → như cũ.

Sau bước này, nơi ngoài player còn ghi `Busy`: luồng kiếm (BoosterManager 325/423/527, RelicManager Last Resort) — có chủ đích (spec 5d-2a §4.4); các điểm "mở `Busy`" giữ lại cho chắc ở cuối intro / load fail.

## 6. Kiểm tra

- Compile + toàn bộ EditMode.
- Play test (xoá cờ tutorial / dùng QA tool):
  - Level 1: Gameplay tutorial — vuốt, zoom, tap quái → đánh, chơi tiếp bình thường.
  - Level mở Booster (Divine Sword): bấm nút booster, chọn mục tiêu, chém xong chơi tiếp; trong bước nút booster tap node không đi.
  - Lever, Teleport, WeaponTrap (nhặt cung → trap), Ambush: chỉ tap được node khoanh vùng; sau tap player đi/đánh bình thường, xong chơi tiếp.
  - PhaseDoor (level multi-phase đầu): goal phase 1 → cửa mở, chỉ tap được cửa → sang phase.
  - Restart / Home giữa tutorial → level sau input bình thường.
