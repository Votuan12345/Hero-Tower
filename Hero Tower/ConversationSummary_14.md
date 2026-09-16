# Conversation Summary 14 — Hero Tower

Continuation of ConversationSummary_1–13.md and HeroWar_NewMechanics.md. Technical shape only, no gameplay narrative — for AI context handoff to future sessions. Covers Phase 1 of the new mechanics doc: **Lever, Locked Door, Fog** — all three implemented and confirmed working by the user in Unity by end of session.

## 1. Lever (new mechanic — fully implemented)

- New `EntityType.Lever` value (enum file itself never shared this session — added by instruction only, not verified against source).
- `LeverDataSO : EntityDataSO` — intentionally empty (no SFX/animator fields; spec explicitly wants code to expose state/action only, animation wiring deferred).
- `LeverEntity : BaseEntity` — `TriggerId` (int, set at spawn), `IsActivated` (bool), `Activate()` (idempotent, raises `LeverActivatedEvent{TriggerId, NodeId}`), `PlayActivateVisualAsync(ct)` (virtual UniTask hook, no-op default).
- `LeverEntity.IsBlocked` override: `base.IsBlocked && !IsActivated` — this is the mechanism that lets the node behind a Lever re-open once activated, with zero changes needed in `MapReachability`/`GodGuidesPathfinder`. This override was the reason `BaseEntity.IsBlocked` had to become `virtual` (was non-virtual before; single shared-file change, non-breaking, no other class overrides it yet).
- New interface `ILeverTriggerable { void OnLeverActivated(int triggerId); }` and helper class `LeverTriggerGroup` (HashSet-based, `RegisterActivation(id)` returns true only on the call that satisfies the group — supports both 1:N (one Lever, many targets) and N:1 (AND-gate, multiple Levers required for one target) with zero extra logic on the Lever side; all counting/AND-logic lives entirely in the target's own `LeverTriggerGroup` instance).
- `EntityEntry` gained `leverTriggerId` (int, `-1` = unset) + `GetEffectiveLeverTriggerId()`. Deliberately **no SO-level default** (unlike `teleportPairId`, which does have one) — user's explicit choice: a shared default across Lever instances of the same SO risks silent id collisions (two independent Levers accidentally sharing one id), so it's always hand-set per placement.
- `EntitySpawner.SpawnLever(...)` + `LevelLoader.SpawnEntry` case, mirroring `SpawnTeleportGate`.
- `PlayerInteractionHandler`: new `InteractionResultType.LeverActivated`, `InteractionResolver` branch (placed before the `ItemEntity` branch), `CollectLever`/`ActivateLeverAsync` (same try/catch/finally shape as `CollectRewardRoomAsync`).
- `LevelConfigSO.Validate()` / `OnInspectorGUI()`: duplicate-`leverTriggerId` check added as **errors** (not warnings) — mirrors the existing `gatePairCounts` pattern for teleport gates.
- `GameEvents.cs`: `LeverActivatedEvent { int TriggerId; string NodeId; }`.

## 2. Locked Door (fully implemented)

- Key finding that shaped the whole design: existing `IsBlocked` semantics let a player select/walk onto a blocked node directly (used by Enemy/Item/Lever so the player can walk up to interact) — `MapController.FindPath`'s `if (neighbor == to)` branch bypasses `IsBlocked` entirely. This is wrong for Door: user confirmed Door must be **fully non-selectable while Closed** (its own node included, not just nodes behind it), and fully passable while Opened, with **no interaction of its own in either state**.
- New parallel blocking concept, separate from `IsBlocked`:
  - `IMapEntity`/`BaseEntity`: new `bool IsHardBlocking` (virtual, default `false` — zero behavior change for all existing entities).
  - `MapNode.IsHardBlocked => IsFogged || _entities.Any(e => e.IsHardBlocking)` (the `IsFogged ||` part was added later, in the Fog pass — see §3).
  - `MapController.FindPath`: added `if (neighbor.IsHardBlocked) continue;` inside the `neighbor == to` branch (the exact spot that used to skip `IsBlocked`).
  - `MapReachability.Build`: `reachableDistanceByNode` now gated by `neighbor.CanVisit && !neighbor.IsHardBlocked`.
  - `GodGuidesPathfinder.SearchPath`: added `if (neighbor.IsHardBlocked) continue;` as the first neighbor-loop check — booster hint now correctly refuses to route through a closed Door/active Fog. No other change needed in that file.
- `DoorEntity : BaseEntity, ILeverTriggerable` — `IsOpened` (bool), `IsBlocked` override (`base.IsBlocked && !IsOpened`), `IsHardBlocking => IsBlocked`, `Open()`, `PlayOpenVisualAsync(ct)` hook. `LeverTriggerGroup` built and `EventBus<LeverActivatedEvent>` subscribed in `Initialize()` (**not** `OnEnable()`) with unsubscribe in `OnDisable()` — deliberate, because Door is pooled and `OnEnable` could fire before `Initialize()` on reuse, leaving `_triggerGroup` stale/null.
- `DoorDataSO` — empty, same as `LeverDataSO`.
- `EntityEntry` gained `requiredTriggerIds` (`List<int>`, `HideIf(data is not DoorDataSO)`) + `GetEffectiveRequiredTriggerIds()` — first list-type override field in `EntityEntry`.
- `EntitySpawner.SpawnDoor(...)` + `LevelLoader.SpawnEntry` case.
- `LevelConfigSO` validate (both `Validate()` and `OnInspectorGUI()`): Door with empty `requiredTriggerIds` → error ("will never open"); Door referencing a trigger id with no matching Lever anywhere in the level → error (orphaned reference). Both cross-reference against the same `leverTriggerCounts` dictionary already built for the Lever duplicate-id check.
- **Zero changes to `InteractionResolver`/`PlayerInteractionHandler`** — confirmed correct by design: a Closed Door's node is never reachable/selectable, so `ResolveDestinationInteraction` is never invoked for it; once Opened, `IsBlocked=false` and the node behaves like an empty node. Side benefit noted: the existing "invalid tap" bump (`NodeEffectController.ShowInvalidTapEffect`, triggered via `HasValidPath()==null`) already fires for free when tapping a node behind a closed Door — no Door-specific feedback code needed.

## 3. Fog (fully implemented — most extensive change, both runtime and editor tool)

### Architectural decision
Fog is **not** an `IMapEntity`/`EntityDataSO`-pipeline object like Lever/Door — it is not spawned via `LevelConfigSO`/`EntityEntry`/`EntitySpawner`. It lives as standalone `FogArea` MonoBehaviour(s) authored directly in the Map prefab scene via a new `LevelAuthoringWindow` tab, because per-node data-driven spawning doesn't fit "one Fog visually covers an arbitrary, scalable area of possibly many nodes."

### Design pivots during the session (recorded because early proposals differ substantially from the final)
- Coverage detection: bounds-overlap of the whole Fog sprite → exact grid-cell match → **final: per-tile radius check** (`MapBlockDataSO.fogCoverageRadius`, scaled by each tile's own paint-time scale).
- Visual tile: prefab-per-tile (based on a misunderstanding that 1 prefab = 1 `FogArea`) → **final: plain sprite tiles**, painted exactly like Terrain.
- Structure: **not** "1 sprite = 1 `FogArea`" — one empty "group" GameObject holds the `FogArea` logic component; every painted tile underneath is pure visual + a `FogCellMarker`, so erasing one tile never destroys the group's state/logic.
- Lever linking: **not** a separate bake/"Sync" step — coverage is recomputed live on every Paint/Erase, same as Terrain never needing an "Apply" button.

### `LevelAuthoringWindow` — new "Fog" tab
- Lever multi-select checkboxes, sourced live from every `leverTriggerId` found across `LevelConfigSO.spawnConfigs` (requires Lever(s) already placed in the level).
- Paint/Erase toolbar, same interaction pattern as the Terrain tab (click, drag to paint/erase continuously).
- Reuses Terrain's shared fields as-is: `_terrainLayerSlot`, `_terrainSortingLayer`, `_terrainSortingOrder`, `_terrainSortMode` — no Fog-specific sorting fields.
- New Fog-only field: `_fogScale` (independent of Terrain's `_mapScale`).
- Fog block picker filtered from `ThemeBlockPaletteSO.GetByType(MapBlockType.Fog)` — new enum value + new `fogBlocks` list on `ThemeBlockPaletteSO`, wired into `GetByType`/`GetAll`. Fog changes automatically with the selected Theme Palette (same mechanism Terrain already used).
- **Bug found and fixed**: Terrain tab's "Group" dropdown was a raw `EnumPopup(MapBlockType)`, which leaked `Fog` as a selectable option there too — a GD could accidentally paint Fog through the Terrain tool, producing an orphaned sprite with no `FogArea`/coverage logic. Fixed by replacing it with a filtered `TerrainFilterOptions` array that excludes `Fog`; Fog is now only paintable from its own tab.

### Paint/Erase mechanics
- `EnsureFogGroup(leverIds)`: builds a stable, order-independent group name from the sorted selected lever ids (e.g. `Fog_Lever_3_7`), finds-or-creates that GameObject with a `FogArea`, assigns `RequiredTriggerIds` only at creation time.
- `PaintFogCell`: creates a plain-sprite child tile (no prefab) under the group at `CellToWorld(cell) + block.visualOffset`, scaled by `_fogScale`, sorted via the shared Terrain fields/`ComputeTerrainSortingOrder(cell)`. Adds a `FogCellMarker` storing `cell`, `layerSlot`, a reference to the painted `MapBlockDataSO`, and the **scale at paint time** (not read live later — `_fogScale` can change between paint sessions, so each tile must keep the scale it was actually painted with for correct radius math).
- `EraseFogCell`: layer-slot aware (only erases a tile on the currently-selected layer, matching Terrain's erase behavior).
- `RecomputeFogGroupCoverage(fogArea)`: re-scans every `FogCellMarker` under the group after each Paint/Erase. Per marker, effective radius = `blockData.fogCoverageRadius * marker.scale`; every `MapNode` within that radius (`Vector3.Distance`) is added to the group's covered-node list. Also rebuilds a `tileVisuals` list (`SpriteRenderer` + `cell`) — necessary because `FogCellMarker` is editor-only (`#if UNITY_EDITOR`, stripped from builds), so the runtime fade effect cannot rediscover tiles on its own and needs this serialized ahead of time.
- Dead code removed: an earlier `FindNodeAtCell`-by-exact-cell helper, superseded entirely once coverage moved to radius-based checking.

### New/changed data
- `MapBlockDataSO`: new `MapBlockType.Fog` enum value; new `fogCoverageRadius` (float, `ShowIf` Fog-only, "radius at scale = 1" — hand-tuned per Fog block asset in the Theme SO).
- `ThemeBlockPaletteSO`: new `fogBlocks` list.
- `FogCellMarker` (editor-only, alongside `TerrainCellMarker`): `cell`, `layerSlot`, `blockData`, `scale`.

### `FogArea` (runtime, `HeroTower.Entities`)
- Implements `ILeverTriggerable`, holds a `LeverTriggerGroup` (same helper as Door). Subscribes `EventBus<LeverActivatedEvent>` in **`OnEnable`** (unlike `DoorEntity`, this is safe here — `FogArea` is not pooled, it lives fixed in the Map prefab, so `OnEnable`/`OnDisable` only fire once per map load with no reuse-ordering risk).
- Blocks nodes via `MapNode.AddFogBlocker(this)`/`RemoveFogBlocker(this)` against a `HashSet<FogArea>` per node (**not** a bool) — because multiple independent Fog groups (different Lever combos) can legitimately cover the same node at once; the node only becomes unblocked once the last covering `FogArea` clears. `MapNode.IsFogged => _blockingFogAreas.Count > 0`.
- `MapNode` gained a `FogDebugInfo` (Odin `[ShowInInspector, ReadOnly]`) field listing which `FogArea`(s)/required trigger ids are currently blocking it — live debugging aid, no separate tool needed.
- Clear visual: on a satisfying `LeverActivatedEvent`, resolves the origin world position via `MapController.Current.GetNodeById(evt.NodeId)`, then fades each tile with a delay proportional to its distance from that origin (`delayPerUnitDistance`, in Inspector — `0` = all tiles fade simultaneously; `>0` = a ripple-outward effect from the Lever that opened it). Chosen as the default over "all at once"/"random per tile" as the most game-appropriate option, while keeping "all at once" available as the zero-value special case of the same field.
- Fade implemented via `SpriteRenderer.DOFade(0f, duration).SetDelay(...).SetEase(Ease.InQuad)` + `.ToUniTask(cancellationToken: ct)` — confirmed against an existing in-project usage (`PlayDivineSwordAsync`'s `_swordTween.ToUniTask(cancellationToken: token)`) and replaced an earlier hand-rolled `UniTask.Yield` fade loop once the DOTween↔UniTask bridge was confirmed available.
- Active fade tweens tracked in a list, killed in `OnDestroy` and in `ResetRuntimeState()`.
- `ResetRuntimeState()` resets tile alpha back to 1 and re-registers fog blockers — required because **Restart reuses the same map GameObject instance** (`LevelLoader`'s `canReuseCurrentMapInstance` path), so `Awake()` does not re-run on restart; without this, a previously-cleared/faded Fog would incorrectly stay cleared/transparent across a Restart. Wired into `MapController.ResetRuntimeState()` (new loop over `GetComponentsInChildren<FogArea>(true)`, alongside the existing per-node reset loop).
- Calls `GameManager.Instance?.Player?.RefreshReachableGroundRings()` explicitly after clearing — unlike Lever (whose refresh already happens synchronously in `PlayerInteractionHandler`'s `finally`), Fog's state change completes asynchronously well after the triggering Lever's own activation flow has already returned.
- New `GameManager.cs` addition required: `public PlayerController Player => player;` (field was private-only before).

## 4. Deferred / not yet done

- **Level Solvability Validator**: no deadlock detection exists yet (a Lever unreachable behind its own Door/Fog, or a Door/Fog requiring an unreachable Lever combination). Explicitly deferred by the user — this would be a fixed-point reachability simulation (start node → expand through open Doors/cleared Fog → trigger any reached Lever → re-expand → repeat until stable), not a simple static id-existence check like the validations already added for Lever/Door. Planned to be done once, after the whole mechanics phase (including Range Enemy/Bomber) is further along, rather than duplicated per-mechanic.
- **Theme Swap does not auto-convert Fog**: `ConvertThemeBlocks()` only scans `_terrainRoot`; Fog groups live outside it and are untouched by a theme conversion. GD must manually re-paint Fog after switching theme.
- No bulk "re-apply scale" tool for Fog tiles painted before `_fogScale` existed (parallel to Terrain's existing "Apply Scale To Existing Terrain" button) — not built, not requested.

## 5. Status / Next

- Lever, Locked Door, and Fog (Phase 1, all High priority in `HeroWar_NewMechanics.md`) are fully implemented and confirmed working in Unity by the user.
- Booster hint (`GodGuidesPathfinder`) already correctly respects both Door and Fog via the shared `IsHardBlocked` check — no separate follow-up needed there.
- Remaining per the mechanics doc's priority order: **Range Enemy** (Phase 2, Medium) next, then **Bomber** (Phase 3, Low) — neither started.
- Range Enemy will need `EnemyEntity.cs`, `EnemyDataSO.cs`, and the enemy-attacks-player combat/hit-event pathway (none shared this session) before design can start — flagged as the files to request first next time.
