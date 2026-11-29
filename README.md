# Path Machines

**A procedural 3D runner built with Unity and C#.**

Guide a customizable machine through gardens, living rooms and basements. Read the route, avoid moving obstacles, collect resources and unlock new machines and accessories.

![Path Machines — the game's main menu and garden environment](Media/Screenshots/main-menu.png)

[Gameplay gallery](#gallery) · [Code highlights](#code-highlights) · [Architecture](Docs/Architecture.md) · [Source guide](Docs/SourceGuide.md) · [Credits](CREDITS.md)

| Engine | Language | Platform | Rendering | Input |
| --- | --- | --- | --- | --- |
| Unity 2023.2.15f1 | C# | Windows x86_64 | Built-in Render Pipeline | Mouse, keyboard and gamepad |

## About this repository

This is the source-code portfolio of **[Moffefe](https://github.com/Moffefe)**. It presents the game's original gameplay, presentation and editor code alongside captures from the working game.

The repository is intended for code review. It is not a complete Unity project: scenes, prefabs, serialized data, art assets and third-party implementations are omitted. The published code retains its real dependencies and original paths under `Source/Assets/`. There is no standalone build or installation procedure for this snapshot.

## My work

The focus of this portfolio is programming and integration:

- **Procedural gameplay:** connected route segments, difficulty and speed curves, obstacle placement and recycling around the player.
- **Content lifetime:** Addressables startup and location loading, pooled instances, preloading and explicit cleanup when changing environments.
- **Progression:** run results, resource rewards, machine purchases, customization, achievements and local account persistence.
- **Desktop UI:** animated panels, contextual input, keyboard/gamepad navigation, localized labels and live 3D machine previews.
- **Rendering and tools:** environment profiles, planar reflections, atmosphere and surface effects, plus editor tools for preparing reusable content.

The visual presentation combines project-specific implementation with external models, effects, fonts and generated artwork. [Credits and scope](CREDITS.md) distinguish those contributions from the published code.

## Gallery

These are unretouched 1920 × 1080 captures from the Unity Game view. The menu is shown above; the following frames cover gameplay and the machine interface.

| Garden | Basement |
| --- | --- |
| ![A machine following the garden route](Media/Screenshots/garden.png) | ![Basement gameplay with lighting and reflective surfaces](Media/Screenshots/basement.png) |
| A bright outdoor route with environmental obstacles. | An enclosed route with a different lighting and material treatment. |

| Living room | Machine collection |
| --- | --- |
| ![Gameplay through the living room](Media/Screenshots/living-room.png) | ![Machine selection with live 3D preview and collection cards](Media/Screenshots/machines.png) |
| Indoor scenery, furniture and a changing route. | Reusable UI, collection browsing and a rendered machine preview. |

![Machine customization with appearance and equipment options](Media/Screenshots/customization.png)

*Machine customization: a dedicated panel for appearance and equipment, sharing the collection's preview and navigation systems.*

## Code highlights

Start with one of these paths rather than browsing every file:

| Area | What to look for | Entry points |
| --- | --- | --- |
| Procedural route | Building connected segments, retaining a window around the player and returning old content to pools | [DynamicRoad](Source/Assets/Prefabs/NonVisual/DynamicRoad/DynamicRoad.cs), [LevelPlanner](Source/Assets/Prefabs/NonVisual/DynamicRoad/LevelPlanner.cs) |
| Pool ownership | A separate lease for each use of a pooled object prevents a late return from releasing its next use | [SpawnLink](Source/Assets/Prefabs/NonVisual/PoolController/SpawnLink.cs), [PoolController](Source/Assets/Prefabs/NonVisual/PoolController/PoolController.cs) |
| Startup and loading | A small built-in splash loads Addressable startup content before the game scene and location groups | [SplashStartup](Source/Assets/Prefabs/NonVisual/GameController/SplashStartup.cs), [GameController](Source/Assets/Prefabs/NonVisual/GameController/GameController.cs) |
| Run settlement | Separate guards for finishing a run, claiming its prize and committing account statistics | [RunSessionController](Source/Assets/Prefabs/NonVisual/RunSession/RunSessionController.cs), [RunSessionSO](Source/Assets/Prefabs/NonVisual/RunSession/RunSessionSO.cs) |
| Input and UI | Gameplay action gating, resetting held input, contextual back/pause handling and device-aware prompts | [PlayerInputReceiver](Source/Assets/InputSystemSettings/PlayerInputReceiver.cs), [MenuInputReceiver](Source/Assets/InputSystemSettings/MenuInputReceiver.cs) |
| Machine presentation | Collection state, pooled models, preview placement and an independent 3D render target | [AvatarPickPanel](Source/Assets/Prefabs/UIPanels/AvatarPickPanel/AvatarPickPanel.cs), [UI3DRender](Source/Assets/Prefabs/UIControls/UI3DRender/UI3DRender.cs) |

For the reasoning behind these systems, see the [architecture notes](Docs/Architecture.md). The [source guide](Docs/SourceGuide.md) maps the remaining folders, including custom shaders and editor tools.

## Technology and scope

The working game uses Unity Addressables, the Input System, Localization and uGUI/TextMesh Pro. SOAP provides ScriptableObject variables and events; Lean Pool supplies the underlying object pools; DOTween drives transitions; Beautify participates in the final image treatment. Their implementations are not distributed here.

This snapshot was prepared on **29 November 2026**. It includes **347 original source files** selected from the working project. A [source manifest](Docs/source-manifest.json) records their paths and SHA-256 hashes.

The game is under active development. This repository presents a curated snapshot; development takes place in the full Unity project.

## Rights

The original source is shared for portfolio review with all rights reserved; no open-source license is granted. Screenshots show the game as a whole and include material owned by its respective creators. See [LICENSE](LICENSE) and [CREDITS.md](CREDITS.md).
