# Source guide

[Path Machines](../README.md) · [Architecture](Architecture.md)

`Source/Assets/` preserves the development project's paths and `CrazePath` namespace. Some scripts live alongside their prefabs in the original project.

## Folders

| Directory | Contents |
| --- | --- |
| [NonVisual/GameController](../Source/Assets/Prefabs/NonVisual/GameController) | Startup and scene transitions |
| [NonVisual/DynamicRoad](../Source/Assets/Prefabs/NonVisual/DynamicRoad) | Route generation and recycling |
| [NonVisual/PoolController](../Source/Assets/Prefabs/NonVisual/PoolController) | Content loading and pooling |
| [NonVisual/RunSession](../Source/Assets/Prefabs/NonVisual/RunSession) | Run state and rewards |
| [NonVisual/Account](../Source/Assets/Prefabs/NonVisual/Account) | Progression, purchases and saves |
| [InputSystemSettings](../Source/Assets/InputSystemSettings) | Input handling |
| [Visual/Player](../Source/Assets/Prefabs/Visual/Player) | Player movement and presentation |
| [UIPanels](../Source/Assets/Prefabs/UIPanels) | Menu and gameplay panels |
| [UIControls](../Source/Assets/Prefabs/UIControls) | Reusable controls and 3D previews |
| [NonVisual/CameraController](../Source/Assets/Prefabs/NonVisual/CameraController) | Camera and environment rendering |
| [Scripts](../Source/Assets/Scripts) | Helpers, obstacles, variants and animation |
| [Graphics](../Source/Assets/Graphics) | Shaders and visual components |
| [Editor](../Source/Assets/Editor) | Content creation tools |

## Dependencies

The code uses external libraries listed in [Credits](../CREDITS.md). These libraries and helpers containing external implementations, including `ToolBox` and `CanvasController`, are not distributed here.

The [source manifest](source-manifest.json) records the source revision and file hashes.
