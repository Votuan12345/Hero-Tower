# Pet Follow Trail Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax.

**Goal:** Pet đi theo dấu chân player, giữ khoảng D, đuổi nhanh khi xa, nhảy ra sau lưng khi player quay đầu đứng yên.

**Architecture:** Thuật toán trong `PetFollowLogic` (C# thuần) + `PetFollowMath.BehindSpot` (hàm tĩnh); `PetController.LateUpdate` chỉ đưa vị trí player vào, đặt vị trí/hướng/anim theo kết quả; nhảy quay đầu là 1 tác vụ busy dùng `PetArc`.

**Tech Stack:** Unity 6, C#, UniTask, NUnit EditMode.

**Spec:** `docs/superpowers/specs/2026-11-23-pet-follow-trail-design.md`

## Global Constraints

- Player không biết pet; không sửa `Gameplay/Player/*`.
- Giữ tên field `followOffset`, `followSmoothTime` trong `PetDataSO` (asset cũ không vỡ).
- Không comment kể lại code; không commit.

## Review Focus

- Player đi ngược lại qua pet rồi đi tiếp → pet không đi vào người player, sau đó theo đường mới (test `Retrace_ErasesTrail_PetWaits`).
- Đường chữ L → pet không cắt góc (test `LShape_PetStaysOnTrail`).
- Talent kéo pet ra xa (Reaper) → hết bận pet về theo đường, không snap giữa chừng (test `Resume_PrunesToNearestTrailPoint`).
- Không có đường sau lưng → không nhảy lặp mỗi frame (test `TurnHop_HandledUntilPlayerMoves`).
- Teleport → reset, không đi bộ xuyên map (test `Teleport_Snaps`).

---

### Task 1: PetFollowLogic + PetFollowMath (C# thuần)

**Files:** Create `Assets/_Game/Scripts/Gameplay/Pet/PetFollowLogic.cs`; Test `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Pet/PetFollowLogicTests.cs`

**Interfaces (Produces):**
- `struct PetFollowSettings { Distance, Hysteresis=0.3, RecordStep=0.2, Speed, MaxSpeed, CatchUpGain=3, AccelTime, TeleportDistance, TurnWait=0.3 }`
- `class PetFollowLogic(PetFollowSettings)`: `Ground`, `Speed`, `FacingRight`, `IsMoving`, `WantsTurnHop`; `Reset(Vector3 ground, Vector3 player, bool facingRight)`; `Resume(Vector3 ground)`; `Tick(Vector3 player, bool playerFacingRight, float dt) → bool teleported`; `MarkTurnHandled()`; `RestSpot(Vector3 player) → Vector3`.
- `static PetFollowMath.BehindSpot(Vector3 player, bool facingRight, float distance, IReadOnlyList<Vector3[]> roads) → Vector3?`

- [ ] Tests: idle within D; moves after D+hyst; speed clamps MaxSpeed; L-shape stays on trail; retrace erases/pet waits; facing while moving vs idle; teleport snap; TurnHop wait/handled; BehindSpot picks behind side / null when none; Resume prunes.
- [ ] Implement, run EditMode → PASS.

### Task 2: Nối vào PetController + PetDataSO

**Files:** Modify `Gameplay/Pet/PetController.cs` (LateUpdate, SnapToPlayer, FollowTarget, UpdateTrail/UpdateSteps facing, `_velocity` → logic speed), `Data/SO/Pet/PetDataSO.cs` [Follow].

- [ ] PetDataSO: thêm `followSpeed=7.75`, `maxFollowSpeed=16`, `turnHopHeight=1.2`, `turnHopDuration=0.35`; tooltip `followOffset` (x = khoảng cách, y = độ cao bay); `followSmoothTime` = thời gian tăng tốc.
- [ ] LateUpdate: không bận → `Tick`; teleport → snap; `WantsTurnHop` → tìm đường (`MapController.Current.GetWaypoints` CurrentNode→neighbors) → `BehindSpot` → `TurnHopAsync` (busy) hoặc `MarkTurnHandled`; vị trí = `Ground + up*followOffset.y`. Hết bận → `Resume(transform.position − H)`.
- [ ] `FollowTarget()` → `RestSpot(player) + H`.
- [ ] Recompile, chạy toàn bộ EditMode.
