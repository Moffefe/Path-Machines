# Path Machines

**A procedural 3D runner built with Unity and C#.**

[![Repository checks](https://github.com/Moffefe/Path-Machines/actions/workflows/repository-checks.yml/badge.svg?branch=main)](https://github.com/Moffefe/Path-Machines/actions/workflows/repository-checks.yml)

Guide a customizable machine through gardens, basements and living rooms. Avoid obstacles, collect resources and unlock new machines and accessories.

**Unity 2023.2.15f1 · C# · Windows x86_64 · Mouse, keyboard and gamepad**

![Path Machines main menu](Media/Screenshots/main-menu.png)

## Features

- Procedural routes with moving obstacles and increasing difficulty.
- Unlockable machines, upgrades and appearance customization.
- Local progression, achievements and challenges.
- Localized menus with live 3D machine previews.

## Screenshots

| Garden | Basement |
| --- | --- |
| ![Garden gameplay](Media/Screenshots/garden.png) | ![Basement gameplay](Media/Screenshots/basement.png) |

| Living room | Machines |
| --- | --- |
| ![Living room gameplay](Media/Screenshots/living-room.png) | ![Machine selection](Media/Screenshots/machines.png) |

<details>
<summary>Machine customization</summary>

![Machine customization](Media/Screenshots/customization.png)

</details>

## Code

The game's original gameplay, UI, rendering and editor code is in [Source/Assets](Source/Assets). Scenes, prefabs, artwork and third-party libraries are not included, so this is not a complete, runnable Unity project.

| System | Main classes |
| --- | --- |
| Route generation | [DynamicRoad](Source/Assets/Prefabs/NonVisual/DynamicRoad/DynamicRoad.cs), [LevelPlanner](Source/Assets/Prefabs/NonVisual/DynamicRoad/LevelPlanner.cs) |
| Pooling and loading | [PoolController](Source/Assets/Prefabs/NonVisual/PoolController/PoolController.cs), [SplashStartup](Source/Assets/Prefabs/NonVisual/GameController/SplashStartup.cs) |
| Progression and saves | [RunSessionController](Source/Assets/Prefabs/NonVisual/RunSession/RunSessionController.cs), [Account](Source/Assets/Prefabs/NonVisual/Account/Account.cs) |
| Input and UI | [PlayerInputReceiver](Source/Assets/InputSystemSettings/PlayerInputReceiver.cs), [AvatarPickPanel](Source/Assets/Prefabs/UIPanels/AvatarPickPanel/AvatarPickPanel.cs) |
| Rendering | [VisualEnvironmentController](Source/Assets/Prefabs/NonVisual/CameraController/VisualEnvironmentController.cs), [PlanarReflections](Source/Assets/Prefabs/NonVisual/CameraController/PlanarReflections.cs) |

[Architecture](Docs/Architecture.md) · [Source guide](Docs/SourceGuide.md)

## Technology

Built-in Render Pipeline, Addressables, Input System, Localization, uGUI/TextMesh Pro, SOAP, Lean Pool, DOTween and Beautify.

Developed by [Moffefe](https://github.com/Moffefe). The game is in active development.

[Contributing](CONTRIBUTING.md) · [Credits](CREDITS.md) · [License](LICENSE)
