# Bước 5c — `CombatHitFeel`: gom cảm giác từng đòn

Ngày 2026-11-11, branch `relic-system`. Tiếp 5b. Gom phần "cảm giác đòn" (preset → hitstop / shake / rung / knockback) đang chép ở `PlayerAttackState` và ambush của `RewardRoomInteraction`.

## 1. Hiện trạng — so sánh

**Player đánh trúng quái**

| | `PlayerAttackState.TriggerPlayerHitAsync` | Ambush `PlayRewardRoomAmbushCounterAsync.OnHitAsync` |
|---|---|---|
| Preset | `PlayerAttackFeelDatabase.GetPreset(feel, comboIndex, isKilling)` | giống |
| Thứ tự | hitstop → shake → VFX → rung Light → knockback / death launch | giống |
| Hitstop đóng băng | player + **mọi** quái node | player + 1 quái |
| VFX trúng | `enemy.GetAttackTargetPosition()` | `enemy.position + (0,3,0)` |
| Sau đòn | power drain quái; chết → bắt đầu task chết, chờ sau | không drain (quái hiển thị penalty "-N"); chết → `await PlayDieAsync` ngay |

**Quái đánh trúng player**

| | `PlayerAttackState.PlayMergedEnemyHitsAsync` | Ambush `PlayRewardRoomAmbushEnemyHitsAsync` |
|---|---|---|
| Preset | `EnemyAttackFeelDatabase.GetPreset(feel, i, isFinal)` | giống |
| Thứ tự | **knockback → hitstop → shake** | **hitstop → shake → knockback** |
| Nguồn knockback | vị trí node | vị trí quái |
| Sau đòn | power drain player; đòn cuối → chết | không drain; đòn cuối → `SetPower(final)`, chết hoặc sống |

`PlayRangedEnemyHitsAsync` (thua cung vs quái Range): không có hitstop → **không gom** ở 5c.

## 2. Hướng phụ thuộc đích

```
PlayerAttackState ──┐
RewardRoomInteraction ┴─► CombatHitFeel (static) ──► PlayerController, EnemyEntity, HitStopUtility, EventBus
```

## 3. Thiết kế

File mới `Gameplay/Player/CombatHitFeel.cs`:

```csharp
internal static class CombatHitFeel
{
    // Đòn gây sát thương của player: preset → hitstop → shake → rung Light → knockback / death launch từng mục tiêu.
    public static UniTask<CombatFeelPreset> PlayPlayerStrikeAsync(PlayerController player, IReadOnlyList<EnemyEntity> targets,
        AttackHitEvent hitEvent, int comboIndex, bool isKillingHit, CancellationToken ct);

    // Đòn quái trúng player: preset → knockback player → hitstop → shake.
    public static UniTask<CombatFeelPreset> PlayEnemyStrikeAsync(PlayerController player, IReadOnlyList<EnemyEntity> attackers,
        Vector3 knockbackSource, AttackHitEvent hitEvent, int hitIndex, bool isFinalHit, CancellationToken ct);

    public static UniTask PlayHitStopAsync(PlayerController player, IReadOnlyList<EnemyEntity> enemies, float duration, CancellationToken ct);
}
```

- `PlayerAttackState`:
  - `TriggerPlayerHitAsync`: phần preset/hitstop/shake/rung/knockback → `PlayPlayerStrikeAsync(player, enemies, …)`; giữ VFX trúng, power drain, đếm hit, chết/hurt.
  - `PlayMergedEnemyHitsAsync`: phần preset/knockback/hitstop/shake → `PlayEnemyStrikeAsync(player, enemies, nodePosition, hit.Source, i, isFinal, ct)`; giữ SFX hurt, drain, chết/hurt.
  - Xoá `PlayHitStopAsync` riêng (chuyển vào helper).
- `RewardRoomInteraction`:
  - `OnHitAsync` phản đòn → `PlayPlayerStrikeAsync(_player, new[] { enemy }, …)`; giữ kiểm tra `canDamage`, VFX `+(0,3,0)`, chết `await`.
  - `PlayRewardRoomAmbushEnemyHitsAsync` → `PlayEnemyStrikeAsync(_player, new[] { enemy }, enemy.position, …)`; giữ SFX, `SetPower(final)`, chết/sống.

## 4. Quyết định cần bạn duyệt

- **D1 — thứ tự đòn quái trong ambush:** theo AttackState (knockback **trước** hitstop) cho thống nhất. Khác biệt nhìn thấy: khi bị ambush đánh, player bắt đầu bị đẩy lùi ngay lúc khựng (trước đây khựng xong mới lùi). *(đề xuất: thống nhất theo AttackState)*
- **D2 — power drain trong ambush:** giữ **không drain** (theo quyết định trước của bạn ở chat tính năng: chỉ combat thường). Quái ambush hiển thị penalty "-N" nên không drain phía quái.

## 5. Giữ nguyên hành vi — khác biệt có chủ đích

- D1 như trên.
- Trong `TriggerPlayerHitAsync`, VFX trúng chạy sau knockback thay vì trước — cùng frame (không có `await` giữa), không thấy khác.
- Ngoài ra không đổi preset, thời lượng, đối tượng đóng băng.

## 6. Kiểm tra

- Compile + toàn bộ EditMode.
- Play test:
  1. Combat thường: thắng 1 quái / nhiều quái / boss — hitstop, shake, rung, quái bị đẩy / văng khi chết, số trừ dần như trước.
  2. Combat thua (cận chiến): player khựng + lùi + shake từng đòn, chết đòn cuối.
  3. Ambush có kiếm: phản đòn C như trước.
  4. Ambush không kiếm: bị đánh (D1: lùi ngay khi khựng), sống / chết đúng.
  5. Thua cung vs node toàn Range: không đổi.
