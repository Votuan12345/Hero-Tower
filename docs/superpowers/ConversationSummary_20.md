# Conversation Summary 20 — Hero Tower (Relic Giai đoạn 1 + Multi-Phase Level: implemented)

Continuation of `ConversationSummary_19.md` (same folder) and `Hero Tower/Hero Tower/ConversationSummary_1–18.md`, `AI_CONTEXT.md`, `PROJECT_OVERVIEW.md`. Technical shape only, for AI context handoff. Sessions 2026-10-02 → 2026-10-06, branch `relic-system`.

**This session:** finished Multi-Phase design → spec → plan, coded **Relic Giai đoạn 1 (Task 2–16)** and **Multi-Phase Level (Task 1–9)**, plus user-requested UI tweaks and fixes. User Play-tested both: Relic popup / 4 sample relics / reroll / panel OK; Multi-Phase transition OK (after door-collider fix).

## 0. Working rules (unchanged, reconfirmed)

- Reply in Vietnamese. Read real code before proposing; ask when unsure; targeted edits, no unrelated refactor.
- **Never `git commit`/`git add`** — user commits. Each task ends with "Báo file" (list files + `.meta`).
- Flow: brainstorm → spec → plan → code (TDD for pure C#). Execution method chosen by user: **Native** (`superpowers:executing-plans`, inline, no subagents unless user asks; final review = self-review, say so).
- Ledgers (git-ignored, keep until user commits): `.superpowers/sdd/2026-10-02-relic-system-phase1/progress.md`, `.superpowers/sdd/2026-10-05-multi-phase-level/progress.md` — all `Ruling:` lines and deferred minors live there.
- **Line endings:** working copy is mostly CRLF (some files LF, e.g. `GameManager.cs`, `GameEvents.cs`). Use Edit tool; never rewrite whole files via Python with default newline handling (once converted 3 tutorial managers CRLF→LF, had to restore).
- **Unity MCP:** EditMode tests via `run_tests` work. **Play mode freezes at frame 2 when Unity Editor is not focused** → all Play verification = user checklist. After `refresh_unity` timeouts, verify compile with `execute_code` reflection. `execute_code` uses CodeDom (C# 6: no local functions, `UnityEngine.Object` must be fully qualified).
- Unity requires ScriptableObject class name == file name to create assets.

## 1. Docs (all in `docs/superpowers/`)

| File | Status |
|---|---|
| `specs/2026-10-01-relic-system-design.md` | **Rev 6** (Rev 5 + phase contract: tracker per map, `PhaseContentScanner`, `EnterPhase`, Idle gate). No TBD. |
| `specs/2026-10-02-multi-phase-level-design.md` | **Rev 2, approved/final** (ChatGPT review relayed by user: validator Errors, `TryEnterNextPhase` guard, commit phase index only after load, `EnterPhase` before `PhaseStartedEvent`). §6.3 note: camera helper = `PlayerInteractionHandler.RunCameraFocusAsync`. Decisions M1–M12. |
| `plans/2026-10-02-relic-system-phase1.md` | Executed (16/16). |
| `plans/2026-10-05-multi-phase-level.md` | Executed (9/9). |

Build order (agreed): Relic Core (GĐ1) ✅ → Multi-Phase ✅ → **Relic GĐ3: 10 remaining relics (next)**.

## 2. Relic Giai đoạn 1 — implemented

**Pure C# (`Assets/_Game/Scripts/Gameplay/Relic/`, ns `HeroTower.Relic`):** `RelicMath`, `PowerValue`, `RelicRuntime`, `RelicContexts` (`KillContext{Enemy,BaseReward,Tier,PhaseIndex,Source; IsRewarded}`, `ItemContext`, `WeaponContext`, `RelicActionContext`, `RelicPowerChange`, enums `KillSource{Combat,DivineSword,Ambush}`, `WeaponSource{Map,RewardRoom,EndRoom}`), `RelicInterfaces` (`IRelicInstantEffect`, `IKillRewardModifier`, `IItemValueModifier`, `IOnEnemyKilled`, `IOnWeaponReceived`, `IOnPhaseEntered`, `IRelicModifierView`), `RelicRunState` (owned list + per-interface lists, Preview/Commit, Energy gating `GainEnergy→EnergyGainResult{None,PopupPending,MaxRelicTooltip}`, `RerollBudget Reroll`), `RelicEligibility`, `RelicRoller` (ChoiceCount 3, MinEligibleForReroll 4), `RerollBudget` (`RerollOption{None,Coin,CoinFallbackAd,Ad}`), `MapContentTracker` + `RelicMechanicClassifier` (core `Classify(EntityDataSO, ItemType, bool requireRewardedAd)`; entity overload by type), `PhaseContentScanner.Scan(LevelConfigSO)`, `Effects/{PowerBoost,KillCombo,ItemAmplifier,WeaponChain}RelicSO.cs` (SO + runtime in one file named `*RelicSO.cs`).

**Data (`Data/SO/Relic/`):** `RelicDataSO` (+`RelicMechanic` flags, `RelicCategory`, `FormatDescription(power)`, `GetGenericDescription()`), `RelicPoolSO`, `RelicDatabaseSO` (10/5/tiers 1-2-3-4/200/2/`CoinFallbackAdMode.ReplacesCoinSlot`). `EnemyDataSO.energyTier` (`HeroTower.Shared.EnemyEnergyTier I..IV`), `LevelConfigSO.relicPoolOverride`. `PlayerData.discoveredRelicIds` + `DataManager.DiscoverRelic/IsRelicDiscovered/DiscoveredRelicCount`.

**Assets:** `Data/Configs/Relic/{RelicDatabase,PowerBoost,KillCombo,ItemAmplifier,WeaponChain}.asset`; 16 `EnemyDataSO` tiers set (Range/Bomber=II, Boss **and MiniBoss_*** = IV — MiniBoss tier still to check vs GD sheet). `Main.unity` has `RelicManager` GO (database + player assigned).

**`Manager/RelicManager.cs`** (global ns, `Singleton<RelicManager>`, `IRelicModifierView`): `BeginRun`, `EnterPhase`, `EndRun`, `PreviewKillReward/PreviewItemValue`, `ReportEnemyDefeated` (needs `enemy.IsActive`, D25 Ambush base 0), `static UseKillSource(KillSource)` scope, `CountEligible` (= tracker map hiện tại | `_nextPhaseMechanics`), Idle gate `CanOpenPopupNow` (level active, not ended, not reviving, no idle tutorial, **!player.IsTimeUpLocked**, player Idle, **!PhaseRun.IsTransitioning, !IsPhaseExitRevealRunning**, pending), popup open/close (input lock, `PauseCountdown`, `timeScale` via popup), `SelectRelic`, `RequestRerollAsync`, `GetOwnedDescription(runtime)` (description shown at pick time), editor `[Button] DebugAddEnergy`.

**Hooks:** `EnemyEntity.OnDefeated` + `BossEntity`/`BomberEntity` overrides call `ReportRelicKill()` first; Ambush (`ResolveAmbushEnemy`) and Divine Sword (`BoosterManager`, reward via `PreviewKillReward`) wrapped in `UseKillSource`; `InteractionResolver.Resolve/ResolveItem(..., IRelicModifierView relics = null)` (null = 100% old behaviour; DeBuff `IsLethal` after modifiers); `PlayerInteractionHandler` passes `RelicManager.Instance`, multiplier rounding `RelicMath.RoundHalfUp`, raises `WeaponReceivedEvent` (Map, RewardRoom; End Room grants no weapon today); `MapController.ContentTracker`; `GameManager` `IsLevelEnded`, `IsReviveInProgress`, `CurrentConfig`, `IsAnyIdleTutorialRunning`; tutorial managers `IsRunning`.

**UI (`UI/Relic/`, ns `HeroTower.UI`):** `RelicCard` (+`RelicCardData`), `RelicChoosePopup : PopupUI` (timeScale 0, no close, coin/ad reroll buttons), `EnergyRingView` (player child), `RelicTabButton` (shown only when owned ≥1 and panel closed), `CurrentRelicsPanel : PopupUI` (slide in/out via `hidden/shownAnchoredPosition`, deactivates after close, no pause, slots = `RelicCard` with icon+name+desc, component on always-active parent, must be under InGameUI so Win/Lose CanvasGroup locks it), `RelicIconFlyView`, `RelicBookPanel : PopupUI` + `RelicBookSlot` (Home button `HomePanel.relicBookButton`), `UIManager.ShowRelicChoosePopup/HideRelicChoosePopup/ShowRelicBook`. User built these prefabs.

**Tests:** `ToolEditor/Editor/Tests/Relic/` — `RelicMathTests`, `RelicSelectionTests` (database, eligibility, roller, reroll budget), `RelicRunStatePipelineTests`, `SampleRelicTests`, `RelicEnergyTests`, `MapContentTrackerTests` (+scanner), `RelicSaveTests`.

## 3. Multi-Phase Level — implemented

**Model:** level = Run of 1..3 Phases; phase 1 config is the database entry, `LevelConfigSO.nextPhases` (phase 2/3 configs, not in database, each with own `mapGraphSO`; can reuse existing MapGraphs). Normal level = 1 phase → old behaviour.

**Code:**
- `Gameplay/Level/Phase/PhaseRunState.cs` (`TryCompletePhase`, `TryBeginTransition`, `EnterNextPhase` only after load, `CancelTransition`, `NextConfig`, `IsLastPhase`…).
- `Data/SO/Level/LevelPhaseValidator.cs` (Errors: non-last phase ≠1 exit door, last phase has exit, null/self/duplicate/nested, >3 phases; Warning: exit door with triggers) + Odin InfoBox on `LevelConfigSO.nextPhases`.
- `DoorDataSO.isPhaseExit`; `DoorEntity.IsPhaseExit` (no lever subscription), `DisablesNodeSelection => !(IsPhaseExit && IsOpened)`, `Open()` calls `OccupiedNode.RefreshSelectionCollider()` for exit doors (**fix after user test**: `MapNode` only recomputed collider on Add/Remove entity). `MapNode.RefreshSelectionCollider()` extracted from `AddEntity`.
- `RewardRoomKeyTracker` key `levelId:phaseIndex:nodeId:rewardIndex`.
- `LevelLoader.LoadConfigAsync(config, reuseMapInstance, PlayerSpawnMode{FreshRun,KeepState}, ct)`; `LoadLevelAsync` delegates. `PlayerController.ContinueAtNode` shares `ResetForNode(..., resetLoadout)` with `Initialize` (original statement order kept).
- `GameManager`: `_phaseRun`/`PhaseRun`; `StartLevel` (run: PhaseRunState, revive count, pending treasure, `ApplyPhaseState`, `LevelStartedEvent`, Firebase, `RelicManager.BeginRun`, `PhaseStartedEvent` last) vs `StartPhase` (`ApplyPhaseState` → `RelicManager.EnterPhase` → `PhaseStartedEvent`); `TriggerLevelComplete` → `CompletePhase` when not last (stop countdown, `PhaseGoalCompletedEvent`, `PhaseExitRevealFlowAsync`: wait Idle or `_phaseGoalSequenceDone` (set by Princess/EndRoom handlers) with 10s failsafe → `player.RevealPhaseExitAsync(door)` → `ResumeAfterPhaseGoal`); `TryEnterNextPhase` → `EnterNextPhaseFlowAsync` (input off, `ShowAdsInter("Phase_Exit")`, new flow CTS, `LevelTransitionFlow.LoadPhaseWithQuickFadeAsync`, `PhaseLabel.Show`) → `LoadPhaseConfigAsync` (KeepState load, background, then `EnterNextPhase` + `StartPhase`); `EnsureReviveCountdown` skipped when phase completed; `IsPhaseExitRevealRunning`.
- `PlayerInteractionHandler`: lever camera logic extracted to `RunCameraFocusAsync` (shared Skip via `_leverSkipCts`), `RevealPhaseExitAsync`, `PhaseExitReached` case with guard (refused → Idle + input on).
- `InteractionResolver`: `PhaseExitReached` (checked before `!IsBlocked`).
- Events: `PhaseStartedEvent{LevelId,PhaseIndex,PhaseCount,Config}`, `PhaseGoalCompletedEvent`. Subscribers: `InGameUI` (objective from phase `levelType`; `LevelStartedEvent` now only level text), `OffscreenIndicatorController`, `BoosterManager` (phase ≥1: update `_currentConfig`, hide hint, cancel Divine Sword; no `ResetAll` → God Blessing kept).
- `UI/PhaseLabelUI.cs` (CanvasGroup alpha, always active, above FadeUI) → `UIManager.phaseLabel`.
- `RelicManager`: `CurrentPhase` from `PhaseRun`, `RefreshNextPhaseMechanics()` in `BeginRun`/`EnterPhase`.
- Asset: `Data/Configs/Lever,Door/Door_PhaseExit.asset` (copy of Door1, `entityId` "Door_PhaseExit", `isPhaseExit` true).
- Tests: `ToolEditor/Editor/Tests/MultiPhase/` — `PhaseRunStateTests`, `LevelPhaseValidatorTests`, `RewardRoomKeyTrackerTests`. **EditMode total 77/77.**
- Map loading: phase map loads only at door touch (behind quick fade) via `LevelLoader.LoadConfigAsync` → `MapAddressableProvider.LoadMapAsync` into `mapParent`; fast because Editor Addressables + item pools/enemy theme cache kept (`reuseMapInstance: true`); same MapGraph → map not destroyed. Possible later optimisation: preload next phase map when exit door opens.

## 4. Deferred minors / open checks

- MiniBoss `energyTier` = IV (auto) → verify with GD Character sheet.
- Pending Relic popup at door touch opens on first Idle *entry* after intro (usually after first move).
- `UIManager.ShowGameplay` during phase load calls `RewardKeyDisplay.ResetForReuse` (key HUD may reset visually between phases).
- Phase load failure after old map destroyed → only Restart/Home (accepted by spec).
- If a scene lacks `RelicManager`, `Singleton.Instance` does `FindObjectOfType` + editor LogError on hot paths.
- Test level `Level_MP_P1..P3` (if added to `LevelDatabase` for testing) must be removed before store build.

## 5. Next: Relic Giai đoạn 3 (10 remaining relics, spec Rev 6 §4.4)

Remaining: 02 Power Growth, 03 Power Master, 04 Forbidden Power, 05 Power Sacrifice (charged), 07 First Blood, 09 Risk Rebound, 10 Boom Master, 12 Last Resort (charged), 13 Weapon Upgrade, 14 Lucky Step.

Framework pieces still missing (spec §5/§8/§9, not in GĐ1): `KillSource.LastResort`; events `ItemAppliedEvent`, `NodeInteractedEvent` (user-tapped destination, result ≠ Empty), `NodePowerEffectEvent` (Combat/Item/RewardRoom power nodes); `IOnIdleSettled`, `IOnRevived` (+ `RelicManager.NotifyRevived` from revive), `IRelicChargedAction` + targeting flow (Divine-Sword-like, adjacent non-Boss, Cancel only when no target, re-activate at Idle; icon fly `RelicActivatedEvent`); `PreviewRewardRoomPower`; Bomb modifier (`BombHazard` delta via `PreviewBombDelta`, `PlayerPendingDamageQueue` signed delta, power text sign); `EnemyEntity` runtime power reduce + `PowerDisplay` refresh (Power Sacrifice); Forbidden Power debt countdown UI under feet (`RelicDebtCountdownView`). Phase-dependent relics (03, 07, 13) now get real `PhaseEnteredEvent(n)` from Multi-Phase.

**Next step:** in a new chat, read this file + Relic spec Rev 6 (§4–§11) → `superpowers:writing-plans` for Relic GĐ3 (spec already approved, no new brainstorm unless user wants GD changes) → user picks execution method.
