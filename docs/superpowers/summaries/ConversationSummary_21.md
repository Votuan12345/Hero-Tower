# Conversation Summary 21 — Hero Tower (Relic GĐ3 coded, EnergyRing shader, Rev 7 spec + plan)

Tiếp nối `docs/superpowers/ConversationSummary_19.md`, `ConversationSummary_20.md` và `Hero Tower/Hero Tower/ConversationSummary_1–18.md`, `AI_CONTEXT.md`, `PROJECT_OVERVIEW.md`. Session 2026-10-06, branch `relic-system`. Chỉ ghi hình dạng kỹ thuật để AI tiếp tục.

**Session này:** viết plan + code **Relic Giai đoạn 3** (10 relic còn lại), đổi **EnergyRingView** sang SpriteRenderer + Shader Graph, brainstorm → spec **Rev 7** (Power Sacrifice tự động, Last Resort kiếm đỏ, feedback trừ Power) → **plan Rev 7 đã viết, CHƯA code**.

## 0. Quy tắc làm việc (giữ nguyên + mới)

- Trả lời tiếng Việt, **xưng "mình", gọi user là "bạn"** (user yêu cầu 2026-10-06).
- Đọc code thật trước khi đề xuất; hỏi khi chưa chắc; sửa đúng chỗ, không refactor lan.
- **Không `git commit`/`git add`** — user tự commit; cuối mỗi task "Báo file" (kèm `.meta`).
- Flow: brainstorm → spec → plan → code (TDD cho C# thuần). Execution: **Native** (`superpowers:executing-plans`, không spawn subagent trừ khi user yêu cầu; final review = self-review, phải nói rõ).
- Unity MCP: `refresh_unity` (force) → `read_console` error → kiểm compile bằng `execute_code` reflection (CodeDom C# 6, tham số `in` phải truyền `ref`). Play mode treo khi Editor không focus → kiểm Play = checklist cho user.
- Line endings: file cũ CRLF/LF lẫn lộn → Edit tool; file mới tạo bằng Write là LF → convert CRLF nếu thư mục đó CRLF. `BombHazard.cs` có byte non-UTF8 trong comment → sửa byte-safe bằng python, không dùng Edit.
- Path trong git index là `Assets/_Game/Scripts/GamePlay/...` (chữ P hoa) — `git diff` phải dùng đúng casing.

## 1. Docs

| File | Trạng thái |
|---|---|
| `specs/2026-10-01-relic-system-design.md` | **Rev 7, user đã duyệt** (D10 sửa, D26–D30, §4.3, §4.4 dòng 05/12, §6.4, §6.6, §6.7 mới, §11.2, §12, §13). |
| `plans/2026-10-06-relic-system-phase3.md` | GĐ3 — **đã code xong** (9/9). Quyết định P1–P8 + override user (P2, P3). |
| `plans/2026-10-06-relic-rev7-sacrifice-lastresort.md` | **Plan Rev 7 — chờ user review + chọn cách chạy (lần trước Native). CHƯA code.** |
| Ledger GĐ3 | `.superpowers/sdd/2026-10-06-relic-system-phase3/progress.md` (rulings + deferred minors) |

## 2. Relic Giai đoạn 3 — đã code (EditMode 105/105, chưa commit)

**Framework (`Gameplay/Relic/`):**
- `RelicContexts.cs`: `KillSource.LastResort` (thêm cuối enum); `NodeContext{NodeId, PhaseIndex, Key => "phase:nodeId"}`, `RewardRoomContext{Item, IsWeapon, PhaseIndex}`, `ItemAppliedContext{ItemData, AppliedDelta, IsNegative}`, `ChargedOutcome{PlayerCost, NewTargetPower, KillsTarget}`.
- `RelicInterfaces.cs`: `IRewardRoomPowerModifier`, `IBombValueModifier{int ModifyBombDelta(int)}`, `IRelicChargedAction{Charges; Resolve(playerPower, targetPower); ConsumeCharge()}`, `IRelicCountdown{IsCountdownActive; CountdownRemaining}`, `IOnItemApplied`, `IOnNodePowerEffect`, `IOnNodeInteracted`, `IOnIdleSettled{RelicPowerChange OnIdleSettled(in RelicActionContext)}`, `IOnRevived`.
- `RelicRunState.cs`: `PreviewRewardRoomPower`, `PreviewBombDelta`, `CommitItemApplied/NodePowerEffect/NodeInteracted`, `NotifyRevived`, `int NotifyIdleSettled(currentPower)` (Power chạy nối tiếp giữa relic), `FindPendingCharged()`, `FindActiveCountdown()`.

**10 relic (`Effects/<Name>RelicSO.cs`, SO + runtime):** PowerGrowth (+10·2^(n−1), 5 kill có điểm trong **cả Run**, không reset phase), PowerMaster (10/20/30% kill 1–3 mỗi phase), FirstBlood (x2 kill đầu phase), RiskRebound (Negative item trừ Power thật → kill sau x2), WeaponUpgrade (Weapon đầu phase x2, map + Reward Room, D24), LuckyStep (node Power thứ 5 x2; đếm kill có điểm mọi nguồn + `NodePowerEffectEvent`), BoomMaster (đảo dấu delta bom), ForbiddenPower (vay 100%, 5 node khác nhau theo `phase:nodeId`, trả Borrowed×3 ở Idle, min 1, revive reset), PowerSacrifice (**hiện vẫn là charged — Rev 7 sẽ đổi**), LastResort (charged, cost 50%).

**Events (`GameEvents.cs`):** `ItemAppliedEvent`, `NodeInteractedEvent`, `NodePowerEffectEvent`, `RelicActivatedEvent{Relic}`, `RelicDebtChangedEvent{Active, RemainingNodes}`.

**Hook gameplay:**
- `PlayerController.ResolveCurrentNode(bool userInitiated = false)`; tap lại node hiện tại + đến đích từ movement = `true`; revive (GameManager) = `false`. `PlayerInteractionHandler.ResolveDestinationInteraction(bool)` raise `NodeInteractedEvent` khi result ≠ Empty.
- `CollectItemsAsync`: gom `ItemAppliedEvent`, `WeaponReceivedEvent` (dời sau vòng lặp — P6), `NodePowerEffectEvent` (chỉ item Power ≠ 0 hoặc Weapon; Armor/Skin value 0 không đếm) raise sau `SetPower` cuối.
- Reward Room: `ApplyRewardRoomPower` (preview relic, chỉ truyền itemData khi rewardType Item) tính **trước** `ApplyRewardRoomEntry`; `NodePowerEffectEvent` sau `Collect`.
- `PlayerPendingDamageQueue.EnqueueDelta(int)` (dương = cộng Power); `BombHazard` text `+d`/`-d` + delta tính lại lúc nổ.
- `EnemyEntity.SetRuntimePower(int)` (min 1, refresh text/node display).
- `GameManager`: `RelicManager.NotifyRevived()` ở cả 2 luồng revive.
- `RelicManager`: subscribe 3 event mới; `PreviewRewardRoomPower(ItemDataSO, PowerValue)`, `PreviewBombDelta`; `IsIdleGateOpen()` (+ `!IsDivineSwordActive`, `!IsTargeting`); `RunIdleQueue()` (Idle settled → popup → charged targeting); `RaiseDebtChanged()`.
- **Targeting cũ (sẽ bị Rev 7 gỡ):** `Manager/RelicTargetingController.cs` (đã add vào GO RelicManager trong `Main.unity`), `UI/Relic/RelicTargetingView.cs`, `UIManager.relicTargetingView`, nhánh input `IsRelicTargetingMode` trong `PlayerController`.
- UI: `RelicDebtCountdownView` (con Player), `RelicIconFlyView` bay cả khi `RelicActivatedEvent`.

**Assets:** 10 asset `Data/Configs/Relic/*.asset` (relicId snake_case, mô tả tiếng Anh tạm, icon trống), `RelicDatabase` = 14 relic.

**Tests mới:** `RelicFrameworkPhase3Tests`, `KillRelicTests`, `NodeRelicTests`, `RiskRelicTests` (Tests/Relic).

**Deferred minors:** text bom không đổi nếu nhận Boom Master giữa countdown; ô Reward Room hiện giá trị gốc; `IsRelicTargetingMode` gọi `RelicManager.Instance` mỗi finger event (sẽ hết khi Rev 7 gỡ).

## 3. EnergyRingView — đã code

- `UI/Relic/EnergyRingView.cs`: `SpriteRenderer fillRenderer` + `MaterialPropertyBlock` (`_Fill`, `_UVRect` từ min/max `sprite.uv` — chạy được với Sprite Atlas), tween fill 0.25s (về 0 reset ngay), tooltip MAX RELIC giữ nguyên.
- `Assets/_Game/Shaders/EnergyRing/EnergyRingFill.hlsl`: Custom Function `EnergyRingFill_float(UV, UVRect, Fill, StartAngle, Clockwise, out Mask)` — sprite elip khít khung = tròn trong UV local.
- `EnergyRing.shadergraph` (user tự tạo, đã kiểm: Sprite Unlit, 5 property `_MainTex/_Fill/_UVRect/_StartAngle(90)/_Clockwise(1)`, Custom Function, Vertex Color, **Alpha = Split.A × Mask** — user đã nối và xác nhận đúng). Nhắc user: xoá block Custom Interpolator thừa ở Vertex; tắt Allow Rotation nếu sprite trong atlas.

## 4. Rev 7 — quyết định đã chốt (spec duyệt, plan chờ duyệt)

- **D26 Power Sacrifice:** tự động khi nhận; player `−Round(P×20%)` (≥1) **luôn trừ** kể cả không có enemy; mọi `EnemyEntity` active (gồm Boss) trên node `MapReachability.Build(player.CurrentNode)` (node có vòng sáng, bỏ node hiện tại, `IsInteractable`) → `max(1, Round(×50%))`. Không charge, không targeting.
- **D27 Last Resort = kiếm đỏ:** Hướng 1 — chế độ kiếm relic trong `BoosterManager` (dùng chung hover/tap/execute Divine Sword; object `DivineSwordTargeting` thứ 2 art đỏ do artist; `KillSource.LastResort`; không tiêu booster, không raise booster event). Mở đầu: trừ cost 50% (≥1) + feedback, hạt (orb của `PlayerPowerOrbVFXController`) bay từ số Power player → kiếm, kiếm fade 0→1 trong 1s; sau đó y hệt booster kiếm (player vào node, reward, defeat event trễ, Princess). Không có target → giữ charge, tự kích hoạt ở Idle có target. Không có Cancel.
- **D28:** target kiếm (booster + relic) = node kề, **mọi loại enemy** — sửa lỗi booster kiếm bỏ sót RangeEnemy (`HasCombatEntities`).
- **D29:** feedback trừ Power **chỉ cho relic** (`RelicPowerFeedback`: VFX debuff + chữ `−số`; player dùng `ShowDamagePopup`, enemy dùng pool `DamagePopupView`); cộng và trừ tách 2 nhịp (Debt Forbidden ở Idle sau node 5).
- **D30:** Last Resort huỷ giữa chừng (Restart/Home/đổi phase/chết) → không hoàn charge/Power.
- Hàng đợi Idle có khoá: Debt (await feedback) → Popup → Last Resort; gate đóng khi kiếm/trình tự relic chạy.

**Plan Rev 7 (4 task):** T1 Power Sacrifice thuần (`IRelicInstantEffect` + `IRelicEnemyPowerEffect`, test → 109); T2 `RelicPowerFeedback` + `PlayerController.PowerDisplayAnchor`; T3 BoosterManager (RangeEnemy, `_activeSword`/`_swordKillSource`, `RunRelicSwordAsync`, `CancelRelicSword`, `IsRelicSwordActive`; `DivineSwordTargeting.SwordWorldPosition/SetSwordAlpha/FadeInAsync`; `PlayerPowerOrbVFXController.PlayTransferAsync`; `PlayerController.PlayPowerTransferAsync`); T4 RelicManager (khoá queue, Sacrifice/Debt/Last Resort sequence, gỡ targeting cũ + scene component, add `RelicPowerFeedback`).

## 5. Việc user còn phải làm

- Commit GĐ3 + Multi-Phase (vẫn uncommitted) khi sẵn sàng.
- Gán icon/text 10 asset relic; gắn `RelicDebtCountdownView`; EnergyRing: material từ shader graph, gán `fillRenderer`.
- (Sau Rev 7) nhân bản object kiếm → art/VFX đỏ → gán `BoosterManager.relicSwordTargeting`; gán `RelicPowerFeedback.popupPrefab` / `debuffVfxPrefab`. **Không cần dựng `RelicTargetingView`** nữa.
- Test Play theo checklist plan GĐ3 (Task 6–9) + Rev 7.
- Còn treo: MiniBoss `energyTier` (IV) đối chiếu sheet GD; gỡ `Level_MP_*` khỏi `LevelDatabase` trước build store; hỏi GD Power Growth có reset theo phase không (hiện: không).

## 6. Bước tiếp theo

Chat mới: đọc file này + spec Rev 7 (§6.4, §6.6, §6.7, D26–D30) + plan `2026-10-06-relic-rev7-sacrifice-lastresort.md` → user review plan + chọn cách chạy (đề xuất Native) → `superpowers:executing-plans`, ledger mới `.superpowers/sdd/2026-10-06-relic-rev7-sacrifice-lastresort/progress.md`.
