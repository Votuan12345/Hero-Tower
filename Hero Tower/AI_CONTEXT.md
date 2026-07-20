# AI Context

Do not describe gameplay.

Focus on the technical shape of the project:

- Coding style
- Architecture
- Convention
- Libraries
- Performance rules
- Async rules
- Naming
- Folder structure
- Design patterns

## Project

This is a Unity project using C# runtime scripts under `Assets/_Game/Scripts`.
The Unity version is `2022.3.62f2`.

The codebase prefers small runtime systems connected through serialized references, ScriptableObjects, and event structs. Keep changes scoped to the relevant system and follow existing patterns before introducing new abstractions.

## Folder Structure

- `Assets/_Game/Scripts/Core`: shared infrastructure, bootstrap flow, camera helpers, loading, time utilities, generic patterns.
- `Assets/_Game/Scripts/Data`: save/load helpers, runtime data models, ScriptableObject definitions, editor-only data helpers.
- `Assets/_Game/Scripts/Data/SO`: configuration assets for levels, maps, entities, boosters, themes, and reward data.
- `Assets/_Game/Scripts/Gameplay`: level loading, spawning, interaction resolution, addressable providers, and gameplay runtime orchestration.
- `Assets/_Game/Scripts/Gameplay/Entity`: entity runtime classes, visual handlers, pooled objects, animation wrappers, and entity-specific behavior.
- `Assets/_Game/Scripts/Gameplay/Map`: map nodes, graph lookup, path visualization, power displays, and reachability logic.
- `Assets/_Game/Scripts/Gameplay/Player`: player controller, movement, interaction, appearance, VFX, animation, and input routing.
- `Assets/_Game/Scripts/Gameplay/State`: simple state-machine interfaces and player states.
- `Assets/_Game/Scripts/Manager`: long-lived managers such as data, UI, audio, boosters, vibration, tutorials, and level flow.
- `Assets/_Game/Scripts/UI`: popup, HUD, button, reward, treasure, and display widgets.
- `Assets/_Game/Scripts/ToolEditor`: Unity editor tooling. Keep runtime logic out of this folder.

## Architecture

- `GameManager` owns level lifecycle, win/lose/revive flow, event subscriptions, and high-level orchestration.
- `LevelLoader` loads configs, map prefabs, addressable entity prefabs, and spawns entities through `EntitySpawner`.
- `MapController` owns node lookup, graph initialization, pathfinding, and map-level runtime reset.
- `MapNode` owns registered entities, visit state, node power display, sorting order helpers, and neighbor references.
- `PlayerController` is the facade for player systems. It delegates movement to `PlayerMovementController` and interactions to `PlayerInteractionHandler`.
- Player state classes are thin state wrappers. Complex interaction sequences usually live in `PlayerInteractionHandler` or `PlayerAttackState`.
- Entity classes inherit from `BaseEntity` and register/unregister through `MapController`.
- Data is primarily configured through ScriptableObjects. Prefer adding behavior helpers to the closest relevant SO when the logic is data-derived.

## Design Patterns

- Singleton managers inherit from `Singleton<T>`.
- Cross-system notifications use `EventBus<T>` with struct event types from `GameEvents.cs`.
- Runtime entity reuse goes through `EntityPoolManager` and `ObjectPool<T>`.
- Async animation and flow sequencing use UniTask with cancellation tokens.
- ScriptableObjects define data/config. MonoBehaviours consume those configs at runtime.
- Addressable loading is isolated in provider classes, not scattered through entity or player code.
- The state machine uses simple `IState` classes with explicit `OnEnter`, `OnUpdate`, and `OnExit`.

## Coding Style

- Follow the existing namespace layout: most runtime code uses `HeroTower.*` namespaces, while some top-level managers are currently global.
- Prefer private serialized fields with `[SerializeField]` over public mutable fields.
- Keep public APIs intentional and narrow.
- Use early returns for guard clauses.
- Use `Mathf` for Unity numeric clamps, rounding, and interpolation.
- Keep comments sparse. Add comments only when they clarify non-obvious sequencing or engine-specific behavior.
- Keep edits localized. Avoid unrelated formatting, scene, prefab, or asset churn.
- Do not revert user changes unless explicitly asked.

## Naming

- Classes use `PascalCase`.
- Methods and properties use `PascalCase`.
- Private fields generally use `_camelCase`; serialized private fields often use `camelCase` when following existing local style.
- Constants use `PascalCase`.
- Event structs end with `Event`.
- ScriptableObjects usually end with `SO`.
- Runtime entity classes usually end with `Entity`.
- UI widgets usually end with `UI`, `Popup`, `Panel`, `Slot`, or `Display`.
- Async methods should end with `Async`; fire-and-forget UniTask methods often use `UniTaskVoid`.

## Libraries

- UniTask is used for async flows and animation sequencing.
- DOTween is used for tweens, path movement, fades, and UI animation.
- Spine Unity is used for character/entity animation wrappers.
- Lean Touch is used for touch input.
- Addressables are used for runtime map/entity/item prefab loading.
- TextMeshPro is used for runtime text rendering.
- Odin Inspector is used heavily for editor-facing ScriptableObject and MonoBehaviour inspector UX.
- Firebase Analytics is used for level event logging.
- EPOOutline is used for highlight/outline support.

## Async Rules

- Pass `CancellationToken` through async runtime flows whenever the operation can be interrupted by level reload, revive, state change, popup close, or object disable.
- Catch `OperationCanceledException` only where cancellation is an expected control path.
- Prefer `UniTask.WhenAll` for concurrent animation/VFX tasks that should complete together.
- Avoid `async void`; use `UniTaskVoid` only for intentional fire-and-forget entry points.
- Reset or cancel `CancellationTokenSource` instances when starting a new interaction or level flow.
- Do not leave tweens running across object disable/destroy; kill them in cleanup paths.
- For UI or paused-time flows, use `ignoreTimeScale: true` or `SetUpdate(true)` when existing code does so.

## Performance Rules

- Prefer `rg` for repository search.
- Avoid per-frame allocations in `Update`.
- Avoid repeated `GetComponent` calls in hot paths; cache references in `Awake`, `Reset`, or `OnValidate`.
- Use pooling for runtime entities and reusable VFX where existing infrastructure supports it.
- Keep Addressables loading centralized in provider classes and release handles through the existing release methods.
- Avoid LINQ in tight loops or frequently-called frame code; LINQ is acceptable in setup, editor tools, or low-frequency interaction code when already used locally.
- Keep pathfinding and power simulation deterministic and data-driven.
- Do not instantiate new runtime systems when an existing manager/provider can own the responsibility.

## Conventions

- Entity lifecycle:
  - `Initialize(...)` sets runtime data, resets state, updates visuals, and registers to a node.
  - `OnRemoved()` unregisters from the node and marks inactive.
  - `RequestDespawn()` raises `EntityDespawnRequestedEvent` so the loader/pool can release the entity.
- Node display rules:
  - Single entity displays its own `PowerDisplay`.
  - Multiple enemy entities can use the node-level combined display.
  - Red background is used for hostile or penalty-style power displays.
- Level flow:
  - Load/reload work goes through `GameManager` and `LevelLoader`.
  - Do not bypass manager lifecycle unless the existing code already provides a dedicated runtime API.
- Interaction flow:
  - `InteractionResolver` decides the coarse result.
  - `PlayerInteractionHandler` executes collection, reward room, trap, teleport, and item logic.
  - `PlayerAttackState` executes combat sequences.
- Editor-only behavior must be guarded by `#if UNITY_EDITOR` or kept under `ToolEditor`.
