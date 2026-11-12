# Bước 5d-2a — Khoá input theo lý do: LevelFlow + Relic

Ngày 2026-11-12, branch `relic-system`. Sau 5d-1 (`PlayerInputGate`, mọi nơi vẫn ghi `Busy`). Bước sau: 5d-2b (Tutorial).

## 1. Mục đích

Các luồng ngoài player (vào level / intro / sang phase / về Home, relic) hiện ghi chung cờ `Busy` với state của player → khoá của luồng này bị state/luồng khác mở đè. Chuyển chúng sang lý do riêng để khoá chỉ được mở bởi chính nơi đã khoá.

## 2. Hiện trạng (vị trí → nguyên nhân → hậu quả)

| Vị trí | Hiện tại | Vấn đề |
|---|---|---|
| `LevelTransitionFlow.PrepareLevelTransition:156` | `SetInputEnabled(false)` | Load map → `ResetForNode` mở lại `Busy` → khi màn đang fade-out lộ map, input đã mở tới khi intro khoá lại (`LevelIntroFlow:71`) hoặc hold khoá lại (`:244`) |
| `LevelIntroFlow:244` | khoá lại `Busy` | Comment chữa cháy cho đúng race trên |
| `GameManager.EnterNextPhaseFlowAsync:744`, `GoHomeFlowAsync:427` | `SetInputEnabled(false)` | Cùng race (phase load cũng gọi `ResetForNode`) |
| `RelicManager` 336/394/450 (trình tự relic), 588 (popup) | khoá `Busy`, mở bằng `RestorePlayerInput` / `ClosePopupIfOpen` | State Idle / `finally` tương tác mở `Busy` → có thể mở giữa trình tự relic; ngược lại relic mở `Busy` có thể mở đè khoá của luồng khác |

## 3. Hướng phụ thuộc đích

```
LevelTransitionFlow, LevelIntroFlow, GameManager ──► PlayerController.LockInput/UnlockInput(LevelFlow)
RelicManager ──────────────────────────────────────► PlayerController.LockInput/UnlockInput(Relic)
PlayerController ──► PlayerInputGate (private)
```

Không đổi chiều nào; không có lớp mới.

## 4. Thiết kế

### 4.1 PlayerController / PlayerInputGate
- Thêm `public void LockInput(PlayerInputLock reason)` / `public void UnlockInput(PlayerInputLock reason)` (gate vẫn private — không cho bên ngoài ghi tuỳ ý `Busy`/`TimeUp` qua object gate).
- Bỏ giá trị `Booster` khỏi enum (xem §4.4). Còn: `Busy, TimeUp, LevelFlow, Relic, Tutorial`.
- `ResetForNode` **không** đụng `LevelFlow` / `Relic` (chỉ `Busy` + `TimeUp` như cũ): lý do nào thì chủ của nó nhả.

### 4.2 LevelFlow
| Chỗ | Đổi thành |
|---|---|
| `LevelTransitionFlow.PrepareLevelTransition` | `LockInput(LevelFlow)` (thay `SetInputEnabled(false)`) |
| `LevelTransitionFlow.FinishTransitionAsync` load fail | `UnlockInput(LevelFlow)` + giữ `SetInputEnabled(true)` |
| `GameManager.EnterNextPhaseFlowAsync` | `LockInput(LevelFlow)` |
| `GameManager.GoHomeFlowAsync` | `LockInput(LevelFlow)` (giữ tới level sau) |
| `LevelIntroFlow.PlayIntroAsync:71` | `LockInput(LevelFlow)` (đã khoá từ transition; giữ cho rõ, vô hại) |
| `LevelIntroFlow:244` + comment | **Xoá** (LevelFlow đã giữ suốt từ transition) |
| `LevelIntroFlow.EnableGameplayInput` | `UnlockInput(LevelFlow)` + giữ `SetInputEnabled(true)` |
| `LevelIntroFlow.CompleteIntroWithTutorialsAsync` | Đầu hàm: `LockInput(LevelFlow)` + **giữ** `SetInputEnabled(false)` (tutorial 5d-2b vẫn điều khiển `Busy`). Sau banner, **trước** Gameplay/Booster tutorial: `UnlockInput(LevelFlow)` (tutorial cần mở input cho bước "tap đúng node"). Cuối: `EnablePlayerInputIfIdle` giữ nguyên |

Giữ `SetInputEnabled(true)` ở các điểm mở để hành vi cuối intro y như cũ (vd. sang phase: player có thể còn `Busy` từ tương tác cửa).

### 4.3 Relic
- Trình tự relic (`WaitPowerFeedbackAsync`, `ApplyIdleSettledAsync`, `RunAcquireLossSequenceAsync`): `LockInput(Relic)`; `RestorePlayerInput` → `UnlockInput(Relic)` (bỏ kiểm tra Dead — Dead tự khoá `Busy`).
- Popup chọn relic: `OpenChoosePopup` → `LockInput(Relic)`; `ClosePopupIfOpen` → `UnlockInput(Relic)`. Thứ tự trong `SelectRelic` là đóng popup rồi mới chạy trình tự → không chồng nhau.
- `CancelSequences` (BeginRun / EndRun = Restart / Home / vào level) thêm `UnlockInput(Relic)` — trình tự bị huỷ không tự nhả (`EndSequence` false), thiếu dòng này lý do sẽ rò sang level sau.
- `RunLastResortAsync:540` **giữ `Busy`** (§4.4).

### 4.4 Booster + kiếm Relic giữ `Busy`
Luồng kiếm (Divine Sword / Relic Sword — `BoosterManager` 325, 423, 527 và `RelicManager:540`) phải **mở input giữa luồng** để người chơi chọn mục tiêu, và khi chém thì player di chuyển như một hành động của chính nó → bản chất là "player bận", không phải khoá từ bên ngoài. Tách lý do riêng sẽ cần Booster nhả khoá của Relic → các hệ thống phải biết nhau. Vì vậy giữ `Busy`, bỏ enum `Booster`.

## 5. Hành vi

Giữ nguyên, trừ các khác biệt **có chủ đích**:
1. Từ lúc bắt đầu chuyển level/phase tới khi intro/banner xong, input player luôn khoá (trước đây mở thoáng qua khi fade-out lộ map, sau `ResetForNode`). Tap trong lúc fade-out lộ map (≈0.12–0.15 s) bị bỏ qua.
2. Trong trình tự relic / popup relic, state Idle hay `finally` của tương tác không còn mở input được.
3. Relic mở khoá không còn mở đè khoá `Busy` của player (vd. player chết giữa trình tự — đã chặn bằng kiểm Dead, nay tự nhiên).
4. Sau Home, input khoá `LevelFlow` tới khi vào level mới xong intro (trước: `Busy` false nhưng load mở lại sớm).

## 6. Kiểm tra

- Compile + toàn bộ EditMode (không thêm test: logic gate đã có test 5d-1, các thay đổi là điểm gọi trong MonoBehaviour/flow).
- Play test:
  - Vào level từ Home (có camera intro, Skip intro), Next level, Restart (không intro), level multi-phase (Relic Intro + banner) — tap liên tục trong lúc fade/intro/banner không đi được; xong thì đi được ngay.
  - Sang phase 2/3 qua cửa; Restart / Home giữa lúc sang phase.
  - Màn có Gameplay tutorial (màn đầu) và Booster unlock tutorial: các bước tap vẫn nhận, xong tutorial chơi bình thường.
  - Popup chọn relic: chọn card có trừ Power (trình tự loss), reroll; Debt Forbidden trừ ở Idle; Last Resort (kiếm đỏ) chọn mục tiêu + huỷ.
  - Restart / Home khi popup relic đang mở hoặc trình tự đang chạy → level sau input bình thường.
  - Divine Sword booster: chọn mục tiêu, chém, cứu công chúa.
  - Time Up + revive, chết + revive.
