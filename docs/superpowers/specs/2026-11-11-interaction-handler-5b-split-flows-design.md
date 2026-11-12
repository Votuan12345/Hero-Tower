# Bước 5b — PlayerInteractionHandler: tách theo luồng

Ngày 2026-11-11, branch `relic-system`. Tiếp 5a. **Chỉ chuyển code**, không đổi logic; cảm giác đòn ambush (5c) và khoá input (5d) giữ nguyên chỗ cũ trong code được chuyển.

## 1. Mục đích

Handler 1440 dòng → còn phần điều phối + dự đoán (~250 dòng). Mỗi luồng tương tác dài nằm trong một class C# thuần riêng, các luồng **không biết nhau**; handler (lớp quản lý) giữ và điều phối.

## 2. Hiện trạng (khối → dòng hiện tại)

| Khối | Dòng | Gọi từ ngoài |
|---|---|---|
| Điều phối `ResolveDestinationInteraction`, `EnterPhaseExit`, dự đoán, `CollectAllCoins`, `IsItemResult` | 30–205, 1309 | PlayerController |
| Nhặt item: `CollectItems`, `CollectItemsAsync`, `PlayLethalItemInteractionAsync`, item xem quảng cáo (`TryGetRewardedAdItem`, `CollectRewardedAdItemAsync`, `RemoveSkippedRewardedAdItem`), `LogItemCollect` | 214–383, 651, 1329–1401 | — |
| Lever + camera focus: `CollectLever`, `ActivateLeverAsync`, `SkipLeverCameraFocus`, `RevealPhaseExitAsync`, `RunCameraFocusAsync`, `RunLeverActivationSequenceAsync`, `ResolveSingleLeverCameraTarget`, struct `LeverCameraTarget`, `_leverSkipCts` | 406–557, 1403 | PlayerController (Skip, RevealPhaseExit) |
| Bắn bẫy: `TryBuildBowTrapApproach`, `FireBowAtTrap(Async)` | 559–649 | PlayerController |
| RewardRoom: `CollectRewardRoom`, thường, ambush (+ phản đòn, quái đánh, `BuildAmbushEnemyHitEvents`, `ResolveAmbushEnemy`), `BuildVisibleRewardRoomRewards`, `ApplyRewardRoomPower`, `ApplyRewardRoomEntry`, struct `VisibleRewardRoomReward` | 227–242, 662–1183, 1231–1307 | — |
| Teleport: `HandleTeleportGate`, `TeleportWithEffectAsync` | 1185–1229 | — |

Hàm dùng chung giữa nhiều luồng: `ReturnToIdleIfAlive` (lever, bẫy, RewardRoom ×2, item quảng cáo), `RaiseItemNodeCommitEvents` (item, bẫy), `RaiseNodePowerEffect` (item, RewardRoom), `PlayClaimItemSfx` (item, RewardRoom), `PlayGetPointSfx` (RewardRoom), `Relics` (tất cả).

## 3. Hướng phụ thuộc đích

```
PlayerController ──► PlayerInteractionHandler (điều phối + dự đoán + teleport, API public giữ nguyên)
                          ├─► ItemCollectInteraction ─┐
                          ├─► LeverInteraction        ├─► PlayerController (API public/internal hiện có)
                          ├─► BowTrapInteraction      ├─► PlayerInteractionCommon (static)
                          └─► RewardRoomInteraction  ─┘
```
4 class luồng không tham chiếu nhau. Handler không còn chứa chi tiết luồng.

## 4. Thiết kế

Thư mục mới `Gameplay/Player/Interaction/` (namespace giữ `HeroTower.Player`):

1. **`PlayerInteractionCommon`** (static): `Relics`, `ReturnToIdleIfAlive(PlayerController)`, `RaiseItemNodeCommitEvents(PlayerController, …)`, `RaiseNodePowerEffect(PlayerController)`, `PlayClaimItemSfx()`, `PlayGetPointSfx()`.
2. **`ItemCollectInteraction`** (ctor `PlayerController`): `Collect(MapNode)` (= `CollectItems`), `TryCollectRewardedAd(MapNode)` (= kiểm tra + chạy `CollectRewardedAdItemAsync`, trả `bool`), các hàm private còn lại + `LogItemCollect`.
3. **`LeverInteraction`**: `Collect(MapNode)` (= `CollectLever`), `SkipCameraFocus()`, `RevealPhaseExitAsync(door, ct)`; private: activation, `RunCameraFocusAsync`, target resolve, struct `LeverCameraTarget`, `_skipCts`.
4. **`BowTrapInteraction`**: `TryBuildApproach(...)`, `Fire(trap, node)`; private `FireAsync`.
5. **`RewardRoomInteraction`**: `Collect(MapNode)` (= `CollectRewardRoom`); toàn bộ phần RewardRoom thường + ambush + reward build/apply + struct `VisibleRewardRoomReward`.
6. **`PlayerInteractionHandler`** còn: ctor tạo 4 luồng; `ResolveDestinationInteraction` (switch gọi sang luồng), `EnterPhaseExit`, `PredictsCombatWin`, `PredictsBowRangedCombat`, `CalculateProjectedPower`, `CollectAllCoins`, `IsItemResult`, teleport; facade 1 dòng cho `SkipLeverCameraFocus`, `RevealPhaseExitAsync`, `TryBuildBowTrapApproach`, `FireBowAtTrap` → **PlayerController không đổi**.

Quy tắc chuyển: thân hàm giữ nguyên văn; chỉ đổi lời gọi helper chung sang `PlayerInteractionCommon.X(_player…)`. File mới viết CRLF như file gốc. `using Firebase.Analytics` / `HeroTower.Ads` chỉ còn ở `ItemCollectInteraction`.

## 5. Giữ nguyên hành vi

Không khác biệt có chủ đích. Không thêm test (chỉ chuyển code, các phần này cần scene/singleton); dựa vào EditMode hiện có + Play test.

## 6. Kiểm tra

- Compile + toàn bộ EditMode.
- Play test (mỗi lần xong player về Idle, đi tiếp được):
  1. Node buff / debuff / multiplier / key / weapon / skin; bẫy thường đi vào; item gây chết.
  2. Item cần xem quảng cáo: xem hết / bỏ qua.
  3. Lever có camera lia + nút Skip; lever không lia; cửa thoát phase mở (Multi-Phase).
  4. Bắn bẫy bằng cung (cả bẫy bom).
  5. RewardRoom thường (coin / key / power / item); RewardRoom ambush: có kiếm (phản đòn) / không kiếm (bị đánh, sống / chết).
  6. Teleport gate; node trống; phase exit.
