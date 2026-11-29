# Architecture notes

[Back to the portfolio](../README.md) · [Source guide](SourceGuide.md)

These notes explain selected decisions in the published implementation. Paths refer to the source snapshot; the serialized Unity assets and third-party packages used by the working game are not included.

## From splash to a running level

```mermaid
flowchart LR
    Splash[Built-in Splash scene] --> Startup[Addressable startup content]
    Startup --> Controllers[Persistent controllers]
    Controllers --> Game[Addressable Game scene]
    Game --> Menu[Menu and machine presentation]
    Menu --> Location[Addressable location group]
    Location --> Pools[Preloaded pools]
    Pools --> Route[Dynamic route and gameplay]
```

[SplashStartup](../Source/Assets/Prefabs/NonVisual/GameController/SplashStartup.cs) is the first entry point. It loads a `StartupContentSO`, creates its inactive prefab and then activates the controller roots. That ordering lets references be established before controller lifecycle callbacks run.

[GameController](../Source/Assets/Prefabs/NonVisual/GameController/GameController.cs) coordinates splash, game initialization, menu and level transitions. The startup content and the game scene have explicit Addressables handles. Their consumers are shut down before those handles are released.

The working project's shared state contracts belong to one Addressables group. The built-in splash does not directly reference them. This preserves one shared state identity across startup content, the game scene and the location groups.

## Route generation and recycling

[DynamicRoad](../Source/Assets/Prefabs/NonVisual/DynamicRoad/DynamicRoad.cs) owns the assembled route. It merges spawned segments into the road, follows the player's progress and returns segments that fall behind the retention distance. A caller can supply a seed to its `System.Random`; that is useful for reproducing route-generation choices. It does not imply that every visual effect or the entire simulation is deterministic.

[LevelPlanner](../Source/Assets/Prefabs/NonVisual/DynamicRoad/LevelPlanner.cs) decides which segment can follow the current one and places content using the segment's placement data. Difficulty, speed and empty-space weights evolve with curves. Generation remains separate from movement along the resulting path.

The responsibilities are intentionally different: the planner chooses content, the road assembles and recycles it, and [PathFollower](../Source/Assets/Prefabs/Visual/Player/PathFollower.cs) follows the path.

## A pooled object needs an owner for each use

Returning a `GameObject` alone is ambiguous once that object has been recycled. A delayed callback from an old animation or preview could otherwise return an instance that has already been reused.

[SpawnLink](../Source/Assets/Prefabs/NonVisual/PoolController/SpawnLink.cs) represents one use of a pooled object. [PoolController](../Source/Assets/Prefabs/NonVisual/PoolController/PoolController.cs) keeps the active lease for each clone. Returning a lease checks its owner, active flag and identity before despawning the clone. Repeated and superseded returns therefore have no ownership over the current use.

Addressables ownership sits at the group level. A group is loaded before its pools are registered and preloaded. Runtime spawning can then stay synchronous, including nested content. `Despawn`, `Clean` and `Unload` have different jobs: return instances, remove clones, and release loaded content respectively.

[PoolContentAuthoring](../Source/Assets/Prefabs/NonVisual/PoolController/PoolContentAuthoring.cs) is the editor-side counterpart. It writes catalogs, groups and Addressables assignments explicitly. A normal player build consumes those saved authoring results.

## Run state and persistent account state

[RunSessionSO](../Source/Assets/Prefabs/NonVisual/RunSession/RunSessionSO.cs) describes the current run. [AccountStateSO](../Source/Assets/Prefabs/NonVisual/Account/AccountStateSO.cs) exposes persistent progression. Keeping them separate makes restart, reward collection and menu presentation use the appropriate state.

[RunSessionController](../Source/Assets/Prefabs/NonVisual/RunSession/RunSessionController.cs) has separate guarded operations for finishing, claiming a prize and committing statistics. This makes the intended behavior visible at each transition rather than relying on a result panel to own the accounting.

[PurchaseController](../Source/Assets/Prefabs/NonVisual/Account/PurchaseController.cs) validates the requested item, compatibility and catalog price, then applies the change within an account transaction. UI panels display the outcome; they do not determine the authoritative price.

[Account](../Source/Assets/Prefabs/NonVisual/Account/Account.cs), [DataStore](../Source/Assets/Prefabs/NonVisual/Account/DataStore.cs) and [FileController](../Source/Assets/Prefabs/NonVisual/Account/FileController.cs) handle local persistence and the existing save format. This is local game persistence, not a claim of secure storage or server-side anti-cheat.

## Input and presentation

[PlayerInputReceiver](../Source/Assets/InputSystemSettings/PlayerInputReceiver.cs) translates Unity Input System actions into the shared player-input contract. It resets input during blocked states and requires held controls to be released before re-enabling gameplay. This prevents a menu navigation press from immediately steering the next run.

[MenuInputReceiver](../Source/Assets/InputSystemSettings/MenuInputReceiver.cs) resolves pause and back commands from the current context. UI confirmation and pointer interaction use the UI input module. [MenuStateSO](../Source/Assets/Prefabs/NonVisual/Canvas/MenuStateSO.cs) tracks visible panels and publishes the policy used by these systems.

[AvatarPickPanel](../Source/Assets/Prefabs/UIPanels/AvatarPickPanel/AvatarPickPanel.cs) and [AvatarModifyPanel](../Source/Assets/Prefabs/UIPanels/AvatarModifyPanel/AvatarModifyPanel.cs) separate browsing from customization. Their reusable drawers, cards and tabs live under `UIControls/RouteLab`. [UI3DRender](../Source/Assets/Prefabs/UIControls/UI3DRender/UI3DRender.cs) owns preview rendering resources and participates in pooled model lifetime management.

## Rendering and content tools

[VisualEnvironmentController](../Source/Assets/Prefabs/NonVisual/CameraController/VisualEnvironmentController.cs) applies the current environment profile. [PlanarReflections](../Source/Assets/Prefabs/NonVisual/CameraController/PlanarReflections.cs) and [PlanarReflectionSurface](../Source/Assets/Prefabs/NonVisual/CameraController/PlanarReflectionSurface.cs) provide the planar reflection system. Local modules handle atmosphere and light accents for individual environments.

The [Graphics](../Source/Assets/Graphics) folder contains selected project shaders and supporting components. The [Editor](../Source/Assets/Editor) folder contains surface-map, lighting-composition and machine-preview tooling. These tools depend on the omitted art library and serialized assets; their inclusion illustrates the authoring workflow rather than offering a separately installable package.

## Review boundaries

This is a curated source snapshot of a working game, not a buildable distribution. External implementations and helpers with mixed provenance were omitted, so some references intentionally resolve outside this repository. The source is exported byte-for-byte; it has not been rewritten into demonstration snippets.

The notes describe implementation intent and inspected code. They do not establish exhaustive behavioral correctness, performance targets or compatibility beyond the project's stated Windows target.
