# Conversation Summary 19 — Hero Tower (Relic System + Multi-Phase Level)

Continuation of ConversationSummary_1–18.md (in `Hero Tower/Hero Tower/`), AI_CONTEXT.md, PROJECT_OVERVIEW.md. Technical shape only, for AI context handoff. This session started the **new system** from `Hero_War_Multi_Phase_Relic_System_GDD_v2.docx` (Downloads): Relic System (spec + plan done, Task 1 coded) and Multi-Phase Level (brainstorm in progress).

**Files of this system (all under `docs/superpowers/`):**
- `specs/2026-10-01-relic-system-design.md` — Relic spec **Rev 5**, approved, **no open TBD**, decisions D1–D25.
- `plans/2026-10-02-relic-system-phase1.md` — Relic Giai đoạn 1 implementation plan, 16 tasks, approved.
- `ConversationSummary_19.md` — this file.
- Multi-Phase spec: **not written yet** (brainstorm at design Part 1, see §3).

**Working rules confirmed this session:**
- User **commits themselves** — never run `git commit`/`git add`; plan "Commit" steps were replaced by "Báo file" (list changed files + `.meta`).
- User switched to a separate branch for this work; repo still has many unrelated uncommitted changes.
- Brainstorm → spec → plan before code; ask one question at a time; user's own decisions override GD unless user later relays a newer GD answer (happened once with Ambush, see D13/D25).
- User wants full docs before coding; coding paused so they can ship the current store build first.

---

## 1. Relic System — design summary (spec Rev 5)

**Patterns:** Strategy (1 `RelicRuntime` class per relic) + ordered **Modifier pipeline** (acquisition order) + `EventBus` triggers. **No Decorator.** Role interfaces instead of fat base class: `IRelicInstantEffect` (sync), `IRelicChargedAction` (Sacrifice/Last Resort), pure `I*Modifier`, `IOn*` event listeners.

**Peek/Commit:** public API split at pipeline level (`Preview…`/`Commit…`); modifiers are pure (read state), listeners only write state. Preview used by `InteractionResolver` (real resolve + projected power), Divine Sword reward, Last Resort, Reward Room power, Boom delta. `GodGuidesPathfinder` is being removed — **out of scope**, no simulation/clone.

**Data:** `RelicDataSO` (abstract, immutable config, one subclass per relic, `relicId` string for save) → `CreateRuntime()` per acquisition; `RelicDatabaseSO` (maxEnergy 10, maxRelics 5, tier energy 1/2/3/4, reroll 200 coin, 2 ad rerolls, `coinFallbackAdMode = ReplacesCoinSlot`); `RelicPoolSO` optional override on `LevelConfigSO`; `EnemyDataSO.energyTier` filled manually by dev from GD Character sheet.

**Key rules:**
- Kill = every defeated enemy (scope: 1 enemy/node, warn otherwise). **All sources count**: combat (Enemy/Range/Bomber/Boss), Divine Sword, Last Resort, **Ambush** (D13, GD re-confirmed, overriding user's earlier "Ambush is not a kill").
- **D25 zero-reward kill:** `BaseReward = 0` (Ambush forced 0) → **Energy only**, no modifiers, no relic state change (Kill Combo doesn't count, Weapon Chain keeps buff). Implemented centrally in `RelicRunState` (`PreviewKillReward` returns base when ≤0; `CommitKill` skips listeners when `!IsRewarded`).
- Kill commit choke point = `EnemyEntity.OnDefeated`. **`BossEntity`/`BomberEntity` override `OnDefeated` without calling base** → each override must call `ReportRelicKill()`. Kill source passed via `RelicManager.UseKillSource(KillSource)` scope.
- Rounding: half away from zero after **each** modifier step. Multiplier items: modifiers multiply the factor (x2·1.5·2 = x6), round once on apply.
- Energy gating derived, no stored Blocked flag: full + eligible ≥3 → pending popup (opens at Idle); eligible ≤2 → ring Full, extra energy shows "MAX RELIC"; re-check on next energy gain. 5 relics owned → ring Full + tooltip, no popup. `TryAdd` guards MaxRelics at logic level.
- Eligibility: all 14 unlocked; override pool replaces base; minus owned; special relics need mechanic in **current or next phase** (Bomb/Weapon/NegativeItem/Item(excl. Ads)/Enemy).
- Reroll: per Run 1 Coin (200) + 2 RV; shown only if eligible ≥4; new set differs ≥1.
- Popup: `Time.timeScale = 0`, no close; Idle gate = Idle && level active && not ended && not reviving && no idle tutorial running. Idle priority (implementation proposal): Tutorial → Relic Popup → Charged targeting; Forbidden Power debt is settled first at Idle.
- Relic Book: `PlayerData.discoveredRelicIds` (string ids), unlock on first appearance in popup (NEW!).
- Lifecycle: StartLevel → `BeginRun` reset; Revive keeps all (Forbidden counter resets); app kill mid-level = restart.

**Per-relic decisions worth remembering:** Power Sacrifice affects **target node only**; Charged relics can't Cancel when a valid target exists; Boom Master flips Boom's power sign (−d → +d), no %; Forbidden Power counts distinct nodes with interaction (resolve ≠ Empty), debt at Idle after 5th, min 1 Power; Lucky Step counts only Combat/Item/RewardRoom power nodes, ×2 of received power; Kill Combo x2; Weapon from any source (map/RewardRoom/EndRoom) → `WeaponReceivedEvent`; Ads items get Amplifier/Lucky only when actually received; Weapon Upgrade consumes on first weapon even if 0 power; icon fly on acquire (all) + when charged relic used.

## 2. Relic Giai đoạn 1 — plan status

Plan: 16 tasks — T1 math/PowerValue, T2 data SOs, T3 run-state pipeline, T4 four sample relics (Power Boost, Kill Combo, Item Amplifier, Weapon Chain), T5 energy gating, T6 eligibility/roller/reroll budget, T7 `MapContentTracker`, T8 save, T9 events + GameManager/tutorial flags, T10 `RelicManager`, T11 kill hooks, T12 resolver/item/weapon hooks, T13 popup, T14 ring/icon fly/current panel, T15 Relic Book, T16 assets + manual tests.

**Done:** Task 1 only — created (untracked, travel with branch):
- `Assets/_Game/Scripts/Gameplay/Relic/RelicMath.cs`, `PowerValue.cs`
- `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Relic/RelicMathTests.cs` — **9/9 EditMode PASS** via Unity MCP `run_tests`.
- Confirmed: tests in an `Editor` folder **without asmdef** compile and see NUnit (UTF 1.6.0). `ToolEditor` itself is NOT an Editor folder (files use `#if UNITY_EDITOR`).

**Plan needs small updates once Multi-Phase spec lands:** `RelicManager.EnterPhase(n)` (raise `PhaseEnteredEvent` for n ≥ 1); `CountEligible` = current-map `MapContentTracker` OR static scan of **next phase `LevelConfigSO.spawnConfigs`** (next map isn't loaded); proposal to simplify `MapContentTracker` to single-phase since a map only ever holds the current phase; Relic popup Idle gate must also block during phase transition.

## 3. Multi-Phase Level — brainstorm (in progress)

Classified architectural. Decisions so far (all approved by user):
1. **Three separate maps chained** (option B): each phase = a normal level (own `LevelConfigSO`/`MapGraphSO`/prefab); after phase N, load phase N+1 like loading a level.
2. **Main Target = the existing `levelType` goal** of that phase map (Boss / End Room chest / Princess). Mental model: *a 3-phase level = 3 normal levels glued together; passing a phase keeps Power + Relics (+Energy)*. Phase 1/2 run their goal flow exactly as today (chest rewards, princess rescue/dance, boss kill); only at the moment Win would trigger: no Win popup / end-level reward / progress save → phase transition instead. Phase 3 = normal Win.
3. **Exit Door = existing `DoorEntity` placed by GD on a node**; stays locked during the phase, opens when the phase goal completes; player walks onto the opened door to transition.
4. **Carry-over table approved:** keep Weapon/Skin, keep boosters (God Blessing state), **reset countdown** to new phase `timerSeconds`, **revive count shared per run**, Coin/Key already persisted, play short intro toward the new phase goal, tutorials run normally per map.
5. **Transition = Quick Fade** (like Restart) + small "Phase 2/3" label on fade-in; **Inter Ads** (`ShowAdsInter`, respects AdsCountDownManager 45s countdown) fired when touching the door, before fade.
6. **Data approach 1 approved:** `LevelConfigSO.nextPhases : List<LevelConfigSO>` only on phase 1 config (the database entry); empty = normal level; database/level numbering unchanged.

**Code facts found (shape the design):**
- All three goals funnel into `GameManager.TriggerLevelComplete` (from `HandleBossDefeated`, `HandlePrincessSaved`, `HandleEndRoomRescued`) → single branch point.
- `PlayerController.Initialize` resets weapon to unarmed, skin to default, God Blessing off, start power → need new `ContinueAtNode(startNode, faceRight)` keeping state.
- `LevelLoader.LoadLevelAsync(levelId, …)` loads by database index → extract `LoadConfigAsync(config, reuseMap, PlayerSpawnMode{FreshRun, KeepState})`.
- `GameManager.StartLevel` mixes run-level resets (`_reviveCount`, `LevelStartedEvent`, Firebase `Level_start`) and map-level resets (`_enemyRemaining`, countdown, booster refresh) → split into `StartLevel` (run) + `StartPhase` (map).
- `DoorEntity` opens via `LeverTriggerGroup`/`requiredTriggerIds`; has `Open()`, `WaitForOpenAsync()`; `DoorDataSO` exists; `EntityEntry.requiredTriggerIds` only shown for doors.
- Restart = `LoadLevelFlowAsync(_currentLevelId, QuickFade)` → reloads database config = phase 1 → naturally "back to phase 1" with full reset.

**Design Part 1 (Data & component map) — PRESENTED, NOT YET APPROVED:**
- `LevelConfigSO.nextPhases`; `DoorDataSO.isPhaseExit` (separate door asset, no lever ids); validation InfoBox (phase 1/2 missing exit door = error, last phase with exit door = warning, nested nextPhases = error, phase 2/3 `playerStartPower` ignored).
- New `PhaseRunState` (pure C#: rootConfig, phases, CurrentPhaseIndex, PhaseCount, IsLastPhase, IsPhaseCompleted, IsTransitioning) owned by GameManager; `StartLevel` (run) vs `StartPhase` (map); `TriggerLevelComplete` branches to `CompletePhase()` when not last; `EnterNextPhaseAsync()` = Inter → QuickFade → load next (KeepState) → intro.
- `InteractionResolver` new result `PhaseExitReached` on node with opened phase-exit door → `PlayerInteractionHandler` → `GameManager.EnterNextPhaseAsync()`.
- UI: `PhaseLabel` "Phase x/3" on fade-in.
- Principle: Run (levelId, revive count, relics, progress save, Level_start/complete analytics) separated from Phase (current map config, timer, enemies, booster context); normal level = Run with 1 Phase.

**Remaining brainstorm sections:** Part 2 transition flow (goal done → door opens → tap → next phase; open questions to settle: pause countdown while walking to door?, player state after princess/end-room goal states must return to Idle with input enabled, `LevelStartedEvent` once per run vs new phase event, booster `SetLevelContext` per phase, `_rewardRoomKeyTracker` per run), Part 3 Restart/Revive/Lose, Part 4 Relic integration (see §2 updates), Part 5 testing → then write `specs/2026-10-0x-multi-phase-level-design.md` → plan.

## Next steps
1. Get user approval on Multi-Phase design Part 1, continue Parts 2–5, write Multi-Phase spec, then its plan.
2. Apply the Multi-Phase–driven updates to the Relic plan (§2).
3. Resume coding Relic Giai đoạn 1 from Task 2 (Task 1 done) when user is back from the store release — native execution in-session, no commits.
