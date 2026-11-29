# Architecture

[Path Machines](../README.md) · [Source guide](SourceGuide.md)

## Startup and content loading

```mermaid
flowchart LR
    Splash[Built-in Splash scene] --> Startup[Addressable startup content]
    Startup --> Controllers[Persistent controllers]
    Controllers --> Game[Addressable Game scene]
    Game --> Menu[Menu]
    Menu --> Location[Addressable location group]
    Location --> Pools[Preloaded pools]
    Pools --> Route[Gameplay]
```

[SplashStartup](../Source/Assets/Prefabs/NonVisual/GameController/SplashStartup.cs) loads the startup content and activates its controllers after their references are ready. [GameController](../Source/Assets/Prefabs/NonVisual/GameController/GameController.cs) handles the game scene, menu and level transitions.

Shared ScriptableObject state lives in one Addressables group to preserve its identity across scenes. Content handles are released after their consumers shut down.

## Procedural routes

[LevelPlanner](../Source/Assets/Prefabs/NonVisual/DynamicRoad/LevelPlanner.cs) selects segments and places content using difficulty, speed and spacing curves. [DynamicRoad](../Source/Assets/Prefabs/NonVisual/DynamicRoad/DynamicRoad.cs) assembles the route, keeps a window around the player and recycles old segments. [PathFollower](../Source/Assets/Prefabs/Visual/Player/PathFollower.cs) handles movement along the resulting path.

## Pooling

[PoolController](../Source/Assets/Prefabs/NonVisual/PoolController/PoolController.cs) loads content groups, registers pools and preloads instances. Each use of an object has a [SpawnLink](../Source/Assets/Prefabs/NonVisual/PoolController/SpawnLink.cs) lease, so a delayed callback cannot return an instance that has already been reused.

Returning instances, clearing clones and unloading content are separate operations. [PoolContentAuthoring](../Source/Assets/Prefabs/NonVisual/PoolController/PoolContentAuthoring.cs) prepares the catalogs and groups consumed by the build.

## Progression and saves

[RunSessionSO](../Source/Assets/Prefabs/NonVisual/RunSession/RunSessionSO.cs) holds the current run; [AccountStateSO](../Source/Assets/Prefabs/NonVisual/Account/AccountStateSO.cs) holds persistent progression.

[RunSessionController](../Source/Assets/Prefabs/NonVisual/RunSession/RunSessionController.cs) handles run completion, rewards and statistics. [PurchaseController](../Source/Assets/Prefabs/NonVisual/Account/PurchaseController.cs) validates purchases. [Account](../Source/Assets/Prefabs/NonVisual/Account/Account.cs) and [FileController](../Source/Assets/Prefabs/NonVisual/Account/FileController.cs) manage local saves.

## Input and UI

[PlayerInputReceiver](../Source/Assets/InputSystemSettings/PlayerInputReceiver.cs) translates input into shared state and events, resetting held controls when gameplay is blocked. [MenuInputReceiver](../Source/Assets/InputSystemSettings/MenuInputReceiver.cs) resolves pause and back actions from the active UI context.

[AvatarPickPanel](../Source/Assets/Prefabs/UIPanels/AvatarPickPanel/AvatarPickPanel.cs) and [AvatarModifyPanel](../Source/Assets/Prefabs/UIPanels/AvatarModifyPanel/AvatarModifyPanel.cs) handle machine selection and customization. [UI3DRender](../Source/Assets/Prefabs/UIControls/UI3DRender/UI3DRender.cs) manages their 3D previews.

## Rendering and tools

[VisualEnvironmentController](../Source/Assets/Prefabs/NonVisual/CameraController/VisualEnvironmentController.cs) applies environment profiles, while [PlanarReflections](../Source/Assets/Prefabs/NonVisual/CameraController/PlanarReflections.cs) handles reflections.

[Graphics](../Source/Assets/Graphics) contains project shaders and visual components. [Editor](../Source/Assets/Editor) contains tools for surface maps, lighting and machine previews.
