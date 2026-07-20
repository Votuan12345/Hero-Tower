# Project Overview

## Project

- Unity project: `Hero Tower`
- Unity version: `2022.3.62f2`
- Main game code: `Assets/_Game/Scripts`
- Main data/config assets: `Assets/_Game/Data/Configs`
- Main prefab assets: `Assets/_Game/Prefabs`
- Main scenes: `Assets/_Game/Scenes`

## Systems

- Runtime flow is built around managers, ScriptableObject configs, map nodes, pooled entities, player modules, UI modules, and event structs.
- Main runtime entry points:
  - `GameManager`
  - `LevelLoader`
  - `MapController`
  - `PlayerController`
  - `InteractionResolver`
- Cross-system communication uses `EventBus<T>` with struct events from `Assets/_Game/Scripts/Gameplay/GameEvents.cs`.
- Async sequencing uses UniTask and cancellation tokens.
- Runtime object reuse goes through `EntityPoolManager` and `ObjectPool<T>`.
- Most static configuration is data-driven through ScriptableObjects.

## Player

- Main facade: `Assets/_Game/Scripts/Gameplay/Player/PlayerController.cs`
- Movement: `PlayerMovementController`
- Interaction execution: `PlayerInteractionHandler`
- Animation: `PlayerSpineAnimator`
- Appearance and skin/weapon swap: `PlayerAppearanceController`
- Power orb VFX: `PlayerPowerOrbVFXController`
- Weapon attack VFX: `PlayerWeaponVFXController`
- Reachable node rings: `PlayerReachableGroundRingController`
- Input uses Lean Touch and is routed through `PlayerController`.
- Player state machine:
  - `PlayerIdleState`
  - `PlayerMovingState`
  - `PlayerAttackState`
  - `PlayerDeadState`
  - `PlayerEndRoomState`
  - `PlayerSaveTheGirlState`

## Entities

- Base class: `Assets/_Game/Scripts/Gameplay/Entity/BaseEntity.cs`
- Runtime entity interface/type: `IMapEntity`, `EntityType`
- Entity spawn path:
  - `LevelConfigSO`
  - `NodeSpawnConfig`
  - `EntityEntry`
  - `LevelLoader`
  - `EntitySpawner`
  - `MapController.RegisterEntity`
- Entity lifecycle convention:
  - `Initialize(...)`
  - `OnRemoved()`
  - `RequestDespawn()`
  - pool release through `EntityDespawnRequestedEvent`
- Main runtime entity classes:
  - `EnemyEntity`
  - `BossEntity`
  - `ItemEntity`
  - `TrapEntity`
  - `CoinEntity`
  - `RewardRoomEntity`
  - `EndRoomEntity`
  - `PrincessEntity`
  - `TeleportGateEntity`
- Entity display uses `PowerDisplay`, entity sorting helpers, and node-level combined display when needed.

## Map

- Runtime map controller: `MapController`
- Runtime node class: `MapNode`
- Graph data: `MapGraphSO`, `MapNodeData`, `MapConnectionData`
- Layout data: `MapLayoutSO`
- Map prefab loading: `MapAddressableProvider`
- Path drawing: `PathVisualizer`
- Node effects: `NodeEffectController`
- `MapController` initializes node lookup, node neighbors, pathfinding, waypoints, and runtime reset.
- `MapNode` owns registered entities, visited state, collider state, power display, node blocking state, and sorting order helpers.

## Interaction

- Coarse interaction result: `InteractionResolver`
- Interaction execution: `PlayerInteractionHandler`
- Combat sequence: `PlayerAttackState`
- Item/trap/reward/teleport/end-room interaction is handled outside the state machine where longer async sequences are needed.
- Power changes are applied through `PlayerController.SetPower`.
- Projected power is handled through `PlayerController.SetProjectedPower` and `ClearProjectedPower`.

## Reward Room

- Data: `RewardRoomDataSO`
- Runtime entity: `RewardRoomEntity`
- Reward reveal visual: `RewardRoomVisual`, `RewardRoomRewardView`
- Reward execution: `PlayerInteractionHandler`
- Reward room supports multiple content modes through `RewardRoomContentMode`.
- Preview label logic lives on `RewardRoomDataSO`.

## Teleport Gate

- Data: `TeleportGateDataSO`
- Runtime entity: `TeleportGateEntity`
- Pair matching uses `PairId`.
- Pair visuals can be assigned after spawn in `LevelLoader.ApplyTeleportGatePairVisuals`.
- Particle color variants are stored in `TeleportGateColorSet`.

## UI

- Main facade: `UIManager`
- Gameplay HUD: `InGameUI`
- Home screen: `HomePanel`
- Fade overlay: `FadeUI`
- Popups:
  - `WinPopup`
  - `LosePopup`
  - `TreasurePopup`
  - `SettingPopup`
- Common UI:
  - `CurrencyDisplay`
  - `KeyDisplay`
  - `BoosterBar`
  - `BoosterSlot`
  - `TutorialOverlay`
  - `RewardResultPanel`
  - `OffscreenIndicatorController`
  - `OffscreenIndicatorItem`
  - `ItemUnlockProgressUI`
- UI animations mostly use DOTween.
- UI async waits mostly use UniTask.

## Save

- Save owner: `DataManager`
- Runtime save model: `PlayerData`
- Booster inventory entry model: `BoosterInventoryEntry`
- Save utility: `JsonDataHandler`
- Save path uses `Application.persistentDataPath`.
- Data is saved as Base64 JSON with checksum/compression helpers.
- Auto-save occurs on focus loss and application quit.
- Editor save helper: `PlayDataEditorSO`.

## Ads

- External ad access is through `ManagerAds.ins`.
- Interstitial entry point: `GameManager.ShowAdsInter`.
- Rewarded ad usage appears in:
  - revive flow
  - booster activation
  - rewarded item collection
  - win multiplier
  - treasure reveal
- Async rewarded ad wrapper: `RewardedAdsAwaiter`.
- Build-time ad-related switches are handled in `ToolEditor/BuildTool.cs`.

## Managers

- `GameManager`: level lifecycle, load/reload, win/lose/revive, countdown, analytics, event subscriptions.
- `DataManager`: save data, currency, keys, booster inventory.
- `UIManager`: screen switching, popups, fade/loading UI.
- `AudioManager`: music, SFX, player/enemy audio profiles.
- `BoosterManager`: booster activation, free booster state, booster execution.
- `GameplayTutorialManager`: gameplay tutorial flow.
- `BoosterTutorialManager`: booster tutorial flow.
- `VibrationManager`: vibration events and cooldowns.

## Data

- Base entity config: `EntityDataSO`
- Entity configs:
  - `EnemyDataSO`
  - `BossEntityDataSO`
  - `ItemDataSO`
  - `CoinEntityDataSO`
  - `RewardRoomDataSO`
  - `EndRoomDataSO`
  - `PrincessDataSO`
  - `TeleportGateDataSO`
- Level configs:
  - `LevelDatabaseSO`
  - `LevelConfigSO`
  - `NodeSpawnConfig`
  - `EntityEntry`
  - `MapTypeVisualConfigSO`
- Map configs:
  - `MapGraphSO`
  - `MapLayoutSO`
  - `ThemeBlockPaletteSO`
  - `MapBlockDataSO`
- Booster configs:
  - `BoosterDatabaseSO`
  - `BoosterDataSO`
  - `GodBlessingDataSO`
  - `GodGuidesDataSO`
  - `DivineSwordDataSO`
- Other data:
  - `ItemUnlockDatabaseSO`
  - `TreasurePoolSO`
  - `ThemeDatabaseSO`
  - `ThemeDataSO`
  - `TimeUpAmbushDatabaseSO`

## Boosters

- Booster request event: `BoosterRequestedEvent`
- Activation event: `BoosterActivatedEvent`
- Main execution owner: `BoosterManager`
- God Guides pathfinding: `GodGuidesPathfinder`
- God Guides visual path: `HintPathVisualizer`
- Divine Sword target visual/execution support: `DivineSwordTargeting`
- Booster UI entry points: `BoosterBar`, `BoosterSlot`

## Audio

- Main owner: `AudioManager`
- Uses music source, SFX source pool, mixer groups, general SFX clips, player clips, enemy audio profiles, and weapon attack profiles.
- Runtime calls usually go through `AudioManager.Instance`.

## Time And Level Flow

- Countdown UI lives in `InGameUI`.
- Time-up sequence is coordinated by `GameManager` and `LevelTimeUpCutsceneController`.
- Loading scene helper: `Core/LoadingScene/LoadingScene.cs`.
- Level intro camera/tutorial flow: `LevelIntroFlow`.

## Editor Tools

- Level authoring: `LevelAuthoringWindow`
- Level preview: `LevelPreviewEditorWindow`
- Map graph editing: `MapGraphEditorWindow`
- Map composing: `MapComposerEditorWindow`
- Map block definition: `MapBlockDefinitionWindow`
- Addressables helper: `AutoAddressableTool`
- Build helper: `BuildTool`
- Theme sprite audit: `ThemeSpriteUsageAuditWindow`
- Wall sorting/prefab processing: `WallSortingPrefabToolWindow`
- Editor-only code should remain under `Assets/_Game/Scripts/ToolEditor` or be guarded with `#if UNITY_EDITOR`.

## Third-Party Libraries

- UniTask: async flows and async waits.
- DOTween: movement, UI tweening, path movement, fades.
- Spine Unity: character/entity animation.
- Lean Touch: touch input.
- Addressables: runtime prefab loading.
- TextMeshPro: text rendering.
- Odin Inspector: inspector tooling.
- Firebase Analytics: level analytics events.
- EPOOutline: outline/highlight support.
- AppLovin/Google Mobile Ads/Firebase packages exist under project assets/packages.

## Notes

- Keep runtime code and editor tooling separate.
- Prefer modifying ScriptableObject data helpers when logic is derived from config data.
- Prefer extending existing managers/providers over adding parallel systems.
- Avoid scene/prefab churn unless the requested task explicitly requires asset changes.
- Worktree may contain unrelated user changes; do not revert them without explicit instruction.
