# Conversation Summary 5 — Hero Tower

Continuation of ConversationSummary_1–3.md. Technical shape only, no gameplay narrative — for AI context handoff to future sessions.

## 1. RewardRoomEntity — Ambush "Bridge Orb" Effect

- Problem: ambush enemy spawn position (`ambushSpawnOffset`) can be far from the chest, making the smoke reveal feel visually disconnected.
- Solution: a pre-placed (non-pooled) `orbVisual` Transform child per chest prefab. When `Vector3.Distance(chest.transform.position, spawnPosition) >= orbMinDistanceToSpawn`, plays: rise (`orbLiftOffsetY`, `DOMove`) → hold delay (`orbHoldDelay`) → curved fly (`DOPath`, `PathType.CatmullRom`, `orbCurveDropY`/`orbCurveSideOffset`, mirrors `PlayerPowerOrbVFXController.BuildFlyPath`) → hides.
- New `RewardRoomEntity` members: `ShouldPlayOrbToSpawn`, `PlayOrbToSpawnAsync`, `BuildOrbFlyPath`, `HideOrb`, `KillOrbTween`, `CacheOrbInitialLocalPosition`. New `OnDisable` override added (previously inherited `BaseEntity`'s directly).
- Call site: `PlayerInteractionHandler.CollectRewardRoomAmbushAsync`. When orb should play: `await PlayOpenAsync` (lid fully opens first) → orb → `ShowAmbushVfx`. When not triggered (short distance): unchanged `UniTask.WhenAll(PlayOpenAsync, PlayAmbushOpenVFXAsync)` — 100% backward compatible. Runs only on first open (`!AmbushChestOpened`), never on revive.
- Editor setup pending: `orbVisual` needs assigning per reward-room prefab that should use the effect; unassigned prefabs behave exactly as before (field defaults null → `ShouldPlayOrbToSpawn` always false).

## 2. BaseEntity — Layered Outline System (reachable-dim vs hover-override)

- Problem: reachable nodes need a persistent dim outline (driven by ground-ring visibility) that hover feedback can temporarily override, then correctly fall back to (not fully clear) on release.
- `BaseEntity` now tracks `_reachableOutlineActive` + `_hoverOutlineActive`/`_hoverOutlineColor`. `RefreshOutlineVisual()` resolves priority (hover > reachable-dim > off) and calls `ApplyOutlineVisual` (renamed from the old `SetOutline` body).
- New: `SetReachableOutline(bool)`; `ResetOutlineState()` (force-off regardless of layer state — now used in `Initialize`/`OnDisable` for pooling resets instead of `SetOutline(false)`).
- `SetOutline(bool, Color)` kept its exact signature (`NodeEffectController` unchanged, zero edits there) but now routes through the priority system — calling it with `false` no longer means "fully off," it means "hover override off, reveal reachable-dim if still active."
- New field `reachableOutlineAlpha` (0–1, default 0.5) scales `defaultOutlineColor.a` for the dim state.
- Wired into `PlayerReachableGroundRingController`: `ShowNode`/`HideNodeAnimatedInternal`/`HideNodeImmediate` now also call `entity.SetReachableOutline(true/false)` alongside the existing ground-ring calls.
- Flagged for user: any other unseen caller of `BaseEntity.SetOutline(false)` that expects a hard "off" should be switched to `ResetOutlineState()`.

## 3. BoosterSlot — Dimmable Graphics List

- User asked about repointing `SetAlpha(Image, float)` at `visualCanvasGroup.alpha` instead of `iconImage`. Flagged a real conflict: `visualCanvasGroup.alpha` is already driven unconditionally by the enter/exit tween system (`ShowImmediate`, `PrepareEnterTweenHidden`, `PlayUsedHideTween`) in places not followed by `RefreshView()` (e.g. `BoosterBar.PrepareEnterTweenHidden`/`ShowImmediate` loops) — would silently clear disabled-state alpha back to 1 after any HUD show/hide.
- Final direction (user's, cleaner than the alternative first proposed): new `[SerializeField] List<Graphic> dimmableGraphics` (Image and TMP both derive from `Graphic`), dimmed via each entry's `.color.a` directly, fully independent of `visualCanvasGroup`. `SetAlpha(Image, float)` replaced with `SetDimmableAlpha(float)`. All 3 call sites updated: `RefreshVisualAlpha`, `ApplyUsedState`, `ClearView`.
- Editor setup pending: designers must manually add whichever Image/TMP objects should dim (e.g. `iconImage`) into `dimmableGraphics` — no longer automatic.

## 4. Marketing "Hack" Debug Panel (Settings)

Gated at **runtime** via `ManagerAds.ins.isMarketing` (explicitly not a compile-time define, per the user's stated preference).

- **`HackDebugController.cs`** (new, static): `IsEnabled`, `AddCurrency(delta)`, `SetKeyCollected(0–3)`, `GoToLevel`/`SkipLevel`/`RestartLevel` (delegate to `GameManager`), and a `ForceUnlockAll` flag. Deliberately **independent of `currentLevelId`** — an earlier draft mistakenly unlocked everything by pushing `currentLevelId` to `LevelDatabase.TotalLevels`; user caught that this also forces progress state, blocking "test at low level with everything unlocked." Persisted via `PlayerPrefs` (`Hack_ForceUnlockAll`) through a static constructor read + `PlayerPrefs.Save()` on write, fully separate from real save data (so `DataManager`'s existing "Delete Save Data" debug button does not clear it).
- **`GameManager.cs`** additions: `IsLevelActive`; `HackGoToLevel(levelId)` (ForceStop + cleanup + `LoadLevel(..., playIntro:false)`, mirrors the `RestartLevel`/`GoHome` cleanup pattern); `HackSkipLevel()` — deliberately lightweight, `SaveNextLevelProgress()` + `LoadLevel(_currentLevelId+1)` only, **not** the real `TriggerLevelComplete` win flow, because that fires a real `ShowAdsInter("Win_Level")` interstitial on every skip.
- **`BoosterSlot.IsUnlocked()`** and **`ItemUnlockDatabaseSO.IsUnlocked()`** both short-circuit true on `HackDebugController.IsForceUnlockAllActive` before the normal `currentLevel >= unlockAtLevel` check. `BoosterSlot` also subscribes to new `HackUnlockAllChangedEvent` so its UI refreshes immediately on toggle, not just on next level load.
- **`DataManager.cs`**: `MaxReceivableKeyCount` made `public` (was private); added `SetKeyCollectedDebug(int amount)` (clamped 0–3, raises `KeyCountChangedEvent`).
- **`PlayerData.cs`**: added `SetKeyCollected(int)` (floor-clamp only; ceiling clamp stays `DataManager`'s job, matching existing layering).
- **`HackPanel.cs`** (new, self-contained — designed to drop into the `SettingPopup` prefab without needing `SettingPopup.cs` itself, which was never shared): currency add/subtract input; Unlock-All `Toggle`; key set buttons 0/1/2/3 (chosen over +/− given the tiny 0–3 range); two mutually-exclusive level-control groups switched via `GameManager.IsLevelActive` — Home mode (input/skip/turn-back only change the *selection*, user still presses the existing Start button) vs. Game mode (input/skip/restart act immediately mid-level).
- **`HomePanel.cs` / `InGameUI.cs`**: both get `SetMarketingCleanMode(bool hidden)` (Home: hide a `cleanModeHideRoots` list, always keep `startButton`; GameUI: hide absolutely everything including home/replay) plus a small always-visible `hackReentryButton` (`UIManager.Instance?.ShowSettingPopup()`) — required because once everything is hidden there would otherwise be no way back into Settings to toggle it off.
- New `GameEvents.cs` structs: `MarketingCleanModeChangedEvent { bool Hidden }`, `HackUnlockAllChangedEvent { bool Active }`.
- **Still blocked**: the actual hide-all-UI toggle button needs `UIManager.cs` (or wherever the active `HomePanel`/`InGameUI` instance is exposed) to call the right panel's `SetMarketingCleanMode` — not yet provided.

## 5. AspectRatioAutoScaler (new, HeroTower.UI)

- Shrinks a popup's `localScale` on screens narrower than a reference 9:16 aspect ratio (`currentAspect < referenceAspect ? currentAspect/referenceAspect : 1`); never scales up on wider/equal screens.
- Caches `_baseScale` once (mirrors `BaseEntity`'s initial-local-position caching pattern) so repeated `OnEnable` calls don't compound the shrink.
- `[ExecuteAlways]` added for Editor-time (Edit Mode + Play Mode) live testing via Game view resolution changes, without needing Play. Two safeguards that came with it:
  - `_baseScale`/`_hasCachedBaseScale` marked `[SerializeField, HideInInspector]` so the cache survives script recompiles/domain reloads (otherwise a reload re-reads `transform.localScale` *after* it was already shrunk, compounding on every recompile).
  - `IsSafeToApply()` skips prefab assets (Project window) and Prefab Mode editing, to avoid baking a shrunk scale into the prefab default.
- On device builds, only recalculates on `OnEnable` unless `watchForResolutionChange` is explicitly enabled (cheap per-frame int comparison otherwise).

## 6. LevelIntroFlow — 2s Hold at Intro Objective

- Added `ObjectiveHoldDelay = 2f` + `HoldOnObjectiveAsync(token)` (`UniTask.Delay`, `ignoreTimeScale: true`, mirrors `LevelTransitionFlow.DelayRealtimeIfNeeded`), inserted in `PlayIntroSegmentsAsync` right after each `PlayIntroPathAsync` call (both the Boss-roar branch and the trailing EndRoom/Princess branch).
- Uses the intro `CancellationToken` so Skip Intro still cancels immediately; no local try/catch added — `PlayIntroAsync`'s existing `catch (OperationCanceledException) when (!flowToken.IsCancellationRequested)` already handles it.
- Clarified in passing: `InGameUI.SetIntroMode(true)` always returns `null` (the Tween-returning path only exists in the `active:false` branch) — ignoring the return value on `true` is correct, not a bug.

## 7. TeleportTutorialManager (new)

- Third tutorial manager alongside `GameplayTutorialManager` (permanent save flag — matched here) and `BoosterTutorialManager` (session-only). Gated by `tutorialLevelId` + new permanent `PlayerData.IsTeleportTutorialDone`.
- Reachability check reuses `MapReachability.Build` + `TryGetPathLength`, exactly like `GameplayTutorialManager.TryGetTapEnemyTarget`, filtering `Entities.OfType<TeleportGateEntity>().Any()` instead of `HasCombatEntity()`.
- If no reachable teleport gate exists at level start: logs an error and skips, does **not** mark done — retries (and keeps logging) every time the level is entered until the layout is fixed. User was offered a log-once alternative if this gets noisy during testing.
- Wired into `LevelIntroFlow.CompleteIntroForGameplay`/`CompleteIntroWithTutorialsAsync` as a third parallel check, sequenced after `GameplayTutorialManager`, before `BoosterTutorialManager`.
- `GameManager.cs` gained `teleportTutorialManager` field + `TeleportTutorialManager` property alongside the existing two.

## 8. In progress: Item idle bob (weapon items) — not yet delivered

- Goal: looping up/down bob on item entities (specifically weapons) while sitting on the map, toggleable via a bool.
- Key resolution: `BaseEntity.PlayTapShake` calls `t.DOKill()` on `model.transform` — if the bob tween also targets `model` directly (not a separate child object), `PlayTapShake` automatically kills it with zero extra coordination code. This answers the user's stated conflict concern.
- Timing consequence: since `PlayTapShake` fires at tap-confirm (before movement starts), bob stops at tap-confirm and stays stopped through the walk-over and the interaction — earlier than "stops during interaction," reasoned through as the more natural feel.
- Proposed (not yet applied, waiting on `ItemEntity.cs`): `StartIdleBob()`/`StopIdleBob()` using `model.DOLocalMoveY(...).SetLoops(-1, LoopType.Yoyo)`; `enableIdleBob`/`idleBobOffsetY`/`idleBobDuration`/`idleBobEase` fields. Must call `StartIdleBob()` **after** `base.Initialize(...)` (base's `KillTween()` + local-position reset would otherwise kill/desync it). Also flagged: `BaseEntity.OnDisable()` only kills `_knockbackTween`/`_groundRingTween`, not arbitrary `model` tweens — an `ItemEntity.OnDisable()` override calling `StopIdleBob()` is needed to respect the project's "no tweens running across disable" rule.
- **Blocked on**: `ItemEntity.cs`, not yet shared — needed to place the calls correctly (Initialize/OnDisable/any separate collect-animation path).
