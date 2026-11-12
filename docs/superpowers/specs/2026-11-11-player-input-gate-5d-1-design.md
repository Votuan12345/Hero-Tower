# Bước 5d-1 — `PlayerInputGate` (khung, không đổi hành vi)

Ngày 2026-11-11, branch `relic-system`. Phương án A: 5d-1 (khung) → 5d-2a (LevelFlow / Relic / Booster) → 5d-2b (Tutorial).

## 1. Mục đích

Thay 2 cờ rời (`_inputEnabled`, `_lockedForTimeUp`) bằng một gate khoá theo lý do, giống `GameplayHudGate`. Ở 5d-1 **mọi nơi gọi giữ nguyên** → hành vi y hệt; 5d-2 mới chuyển từng hệ thống bên ngoài sang lý do riêng.

## 2. Hiện trạng

- `PlayerController`: `_inputEnabled` (ghi qua `SetInputEnabled(bool)`, ~75 lời gọi / ~25 file), `_lockedForTimeUp` (ghi qua `SetTimeUpLock(bool)`: LevelTimeUpFlow, ReviveFlow, GameManager ×2; reset trong `ResetForNode`).
- Đọc: `PlayerTapInput.IsBlocked => !IsInputEnabled || IsTimeUpLocked`; `RelicManager` đọc `IsTimeUpLocked`. `IsInputEnabled` chỉ TapInput dùng.

## 3. Hướng phụ thuộc đích

```
(mọi nơi gọi hiện tại) ──► PlayerController.SetInputEnabled / SetTimeUpLock ──► PlayerInputGate (C# thuần)
PlayerTapInput, RelicManager ──► PlayerController (đọc) ──► PlayerInputGate
```

## 4. Thiết kế

File mới `Gameplay/Player/PlayerInputGate.cs`:

```csharp
[Flags]
public enum PlayerInputLock
{
    None      = 0,
    Busy      = 1 << 0,   // player tự bận: state, luồng tương tác, di chuyển, nhận sát thương chờ
    TimeUp    = 1 << 1,
    LevelFlow = 1 << 2,   // 5d-2a: vào level / intro / chuyển phase / về Home
    Relic     = 1 << 3,   // 5d-2a
    Booster   = 1 << 4,   // 5d-2a
    Tutorial  = 1 << 5,   // 5d-2b
}

public sealed class PlayerInputGate
{
    public PlayerInputLock Locks { get; private set; }
    public bool IsOpen => Locks == PlayerInputLock.None;
    public bool IsLocked(PlayerInputLock reason) => (Locks & reason) != 0;
    public void Lock(PlayerInputLock reason)   => Locks |= reason;
    public void Unlock(PlayerInputLock reason) => Locks &= ~reason;
    public void Set(PlayerInputLock reason, bool locked) { if (locked) Lock(reason); else Unlock(reason); }
}
```

`PlayerController`:
- Field `_inputGate = new PlayerInputGate()`; xoá `_inputEnabled`, `_lockedForTimeUp`.
- `SetInputEnabled(bool enabled) => _inputGate.Set(PlayerInputLock.Busy, !enabled)`.
- `SetTimeUpLock(bool locked) => _inputGate.Set(PlayerInputLock.TimeUp, locked)`; `IsTimeUpLocked => _inputGate.IsLocked(PlayerInputLock.TimeUp)`.
- `IsInputEnabled` → đổi thành `IsInputOpen => _inputGate.IsOpen` (TapInput: `IsBlocked => !_player.IsInputOpen`).
- `ResetForNode`: `SetInputEnabled(true)` + `_lockedForTimeUp = false` → `SetInputEnabled(true)` + `SetTimeUpLock(false)` (giữ y nghĩa cũ; 5d-2 quyết định reset lý do khác).
- Chưa mở `InputGate` ra ngoài (5d-2 mới cần).

Test mới `ToolEditor/Editor/Tests/Player/PlayerInputGateTests.cs`: mặc định mở; khoá 1 lý do → đóng; nhiều lý do độc lập (mở 1 vẫn đóng); `Set`; `Unlock` lý do chưa khoá không ảnh hưởng; `IsLocked` theo từng lý do.

## 5. Giữ nguyên hành vi

Không khác biệt: chỉ dùng `Busy` (= `_inputEnabled` cũ) và `TimeUp` (= `_lockedForTimeUp` cũ); điều kiện chặn input `!Busy-open || TimeUp` ≡ `!IsOpen`.

## 6. Kiểm tra

- Compile + toàn bộ EditMode.
- Play test nhanh: vào level, đi / đánh / nhặt đồ, Time Up khi đang chạy rồi revive, mở popup relic, tutorial màn đầu — input như trước.
