# Bước 4b — PlayerController: tách `PlayerAttackPipeline`

Ngày 2026-11-11, branch `relic-system` (gốc `a159f83e`). Phương án A (user chọn): **chỉ tách tầng "phát đòn"**. `PlayerAttackState` (luật trận đấu, power drain, nhánh thua cung) **giữ nguyên**, chỉ xoá code chết. Gom "cảm giác từng đòn" dùng chung với ambush → để bước 5.

## 1. Mục đích

PlayerController bớt ~300 dòng logic tấn công; logic này nằm trong class C# thuần, có EditMode test cho phần không cần Spine.

## 2. Hiện trạng

- `PlayerController` dòng ~704–1020: `PlayAttackAsync` → `PlayAttackCoreAsync` (public, trùng) → nhánh Bow `ResolveBowAttackAsync` / cận chiến; `ResolveNextAttackVariant` / `PeekNextAttackVariant` (state `_lastAttackWasA`); `CountArrowReleases`, `CountUpcomingAttackHitEvents`; 8 hàm static xếp lịch hit / audio / world VFX / bow hit.
- Phụ thuộc: `spineAnimator`, `_weaponVFXController`, `CurrentWeaponData`, `playerAttackDuration` (fallback khi không có Spine), `AudioManager.Instance`, `Object.Instantiate/Destroy`.
- Nơi gọi: `PlayerAttackState` (Play + Count), `PlayerInteractionHandler` (bắn bẫy: Play; phản đòn ambush: Play + Count).
- Code chết: `PlayerController.ForceNextAttackVariant`, `LastAttackWasA`; `PlayerAttackState.BuildMergedEnemyHitDelays` (đã grep `.cs` + scene/prefab).

## 3. Hướng phụ thuộc đích

```
PlayerAttackState ─┐
InteractionHandler ┴─► PlayerController (facade 1 dòng) ──► PlayerAttackPipeline ──► PlayerSpineAnimator
                                                                              └──► PlayerWeaponVFXController
```
Pipeline không biết PlayerController, state machine, enemy hay feel DB — chỉ phát anim + gọi `onHit` đúng lúc.

## 4. Thiết kế

File mới `Gameplay/Player/PlayerAttackPipeline.cs`:

```csharp
public sealed class PlayerAttackPipeline
{
    public PlayerAttackPipeline(PlayerSpineAnimator spine, PlayerWeaponVFXController weaponVfx, float fallbackAttackDuration);

    public void ResetVariant();                                   // _lastAttackWasA = false
    public AttackVariant PeekNextVariant(AttackVariant? forced);
    public AttackVariant NextVariant(AttackVariant? forced);      // = ResolveNextAttackVariant cũ

    public UniTask PlayAsync(WeaponDataSO weapon, CancellationToken ct,
        IReadOnlyList<Vector3> targetPositions, Vector3 nodePosition,
        ProjectileTrajectoryType arrowType,
        Func<AttackHitEvent, CancellationToken, UniTask> onHit,
        AttackVariant? forcedVariant);                            // = PlayAttackCoreAsync cũ

    public int CountUpcomingHitEvents(WeaponDataSO weapon, AttackVariant? forcedVariant);

    // Thuần, để test: đếm hit của 1 sequence (bow dùng số event arrow_release).
    public static int CountHitEvents(WeaponAttackSequence sequence, bool isBow, Func<string, int> countArrowReleases);
}
```

- Chuyển nguyên văn thân các hàm cũ, chỉ đổi `CurrentWeaponData`/`CurrentWeapon` → tham số `weapon` (và `weapon?.weaponType ?? WeaponType.Unarmed`), `spineAnimator` → `_spine`, `Instantiate/Destroy` → `Object.Instantiate/Destroy`.
- `PlayerController`:
  - field `_attackPipeline`, tạo trong `Awake` sau `_weaponVFXController`.
  - `PlayAttackAsync(...)` giữ signature, thân = `_attackPipeline.PlayAsync(CurrentWeaponData, ...)`; `CountUpcomingAttackHitEvents(forced)` = `_attackPipeline.CountUpcomingHitEvents(CurrentWeaponData, forced)` → **nơi gọi không đổi**.
  - `ResetForNode`: `_lastAttackWasA = false` → `_attackPipeline.ResetVariant()`.
  - Xoá: `PlayAttackCoreAsync`, toàn bộ hàm private/static tấn công, `_lastAttackWasA`, `LastAttackWasA`, `ForceNextAttackVariant`. Field `playerAttackDuration` giữ (truyền vào pipeline, giữ giá trị Inspector).
- `PlayerAttackState`: xoá `BuildMergedEnemyHitDelays`.
- Test mới `ToolEditor/Editor/Tests/Combat/PlayerAttackPipelineTests.cs` (pipeline tạo với `spine = null`, `weaponVfx = null`):
  - variant: mặc định A → B → A; forced C không làm lệch vòng; `ResetVariant` về A; `Peek` không đổi state.
  - `CountHitEvents`: cận chiến chỉ đếm hit `playTargetHurt` (hit `null` cũng tính); ConvergingVolley đếm `multiShotCount`; bow đếm theo `countArrowReleases`; sequence null/rỗng → 0.
  - `CountUpcomingHitEvents` khi `spine == null` → 1 (giữ hành vi cũ).

## 5. Giữ nguyên hành vi — khác biệt có chủ đích

- Vũ khí được **chụp 1 lần lúc bắt đầu đòn** (trước đây nhánh bow đọc `CurrentWeapon`/`CurrentWeaponData` lại lúc từng hit). Đổi vũ khí chỉ xảy ra khi resolve node, không xảy ra giữa đòn → không thấy khác.
- Không đổi timing, thứ tự gọi `onHit`, audio, VFX.

## 6. Kiểm tra

- Compile + toàn bộ EditMode (CLI `--timeout 600`, hoặc Test Runner nếu CLI lỗi).
- Play test:
  1. Tay không / kiếm: đánh quái thường, combo A/B xen kẽ, hitstop + số trừ dần như trước.
  2. Boss: đòn C, roar, quái chết đúng đòn cuối.
  3. Cung: bắn xa thắng (1 quái, nhiều quái, ConvergingVolley nếu có), hit khớp lúc tên tới; thua trước node toàn Range quái → bị bắn từ xa.
  4. Bắn bẫy bằng cung.
  5. RewardRoom ambush có kiếm (phản đòn C).
  6. Sang level mới / phase mới: đòn đầu là A.
