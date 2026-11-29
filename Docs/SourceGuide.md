# Source guide

[Back to the portfolio](../README.md) · [Architecture notes](Architecture.md)

`Source/Assets/` preserves the working project's paths. Code beside prefabs is part of that organization; only source files are present in this export.

## Suggested reading order

1. [SpawnLink](../Source/Assets/Prefabs/NonVisual/PoolController/SpawnLink.cs) — a small example of explicit ownership.
2. [PoolController](../Source/Assets/Prefabs/NonVisual/PoolController/PoolController.cs) — how leases, pools and Addressables groups interact.
3. [DynamicRoad](../Source/Assets/Prefabs/NonVisual/DynamicRoad/DynamicRoad.cs) — a consumer of those pools that assembles and recycles the route.
4. [RunSessionController](../Source/Assets/Prefabs/NonVisual/RunSession/RunSessionController.cs) — run completion, reward claims and account updates.
5. [PlayerInputReceiver](../Source/Assets/InputSystemSettings/PlayerInputReceiver.cs) — translating input while respecting gameplay state.
6. [AvatarPickPanel](../Source/Assets/Prefabs/UIPanels/AvatarPickPanel/AvatarPickPanel.cs) — a larger UI example combining shared state, navigation and 3D presentation.

## Folder map

| Directory | Contents |
| --- | --- |
| [NonVisual/GameController](../Source/Assets/Prefabs/NonVisual/GameController) | Startup, game flow and scene transitions |
| [NonVisual/DynamicRoad](../Source/Assets/Prefabs/NonVisual/DynamicRoad) | Route assembly, segments and planners |
| [NonVisual/PoolController](../Source/Assets/Prefabs/NonVisual/PoolController) | Content catalogs, pooling, leases and authoring |
| [NonVisual/RunSession](../Source/Assets/Prefabs/NonVisual/RunSession) | Current-run state and settlement |
| [NonVisual/Account](../Source/Assets/Prefabs/NonVisual/Account) | Persistent progression, purchases and save data |
| [InputSystemSettings](../Source/Assets/InputSystemSettings) | Input receivers and the shared player-input contract |
| [Visual/Player](../Source/Assets/Prefabs/Visual/Player) | Movement and player presentation |
| [UIPanels](../Source/Assets/Prefabs/UIPanels) | Menu, progression, settings and gameplay panels |
| [UIControls](../Source/Assets/Prefabs/UIControls) | Reusable controls, animation and 3D preview rendering |
| [NonVisual/CameraController](../Source/Assets/Prefabs/NonVisual/CameraController) | Camera, reflections and environment presentation |
| [Scripts](../Source/Assets/Scripts) | Project helpers, obstacle behaviors, variants and animation |
| [Graphics](../Source/Assets/Graphics) | Selected custom shaders and visual components |
| [Editor](../Source/Assets/Editor) | Surface-map, environment-composition and preview tools |

## Export scope

Included files are C#, ShaderLab and shader include sources selected from the project's own code areas. External packages, SimpleJSON, easing/math utilities with external provenance, mixed helper files, older generator utilities and local tester components are outside the export. Built-in and adapted third-party shader collections are also omitted.

This selection is deliberate. For example, a published class may call `ToolBox` or refer to `CanvasController`, while those mixed-provenance implementations are not included. SOAP, DOTween, Lean Pool, Beautify and Unity packages are dependencies of the working game, not files offered by this repository.

The [source manifest](source-manifest.json) records the original revision and SHA-256 hash of each exported file. It provides a way to identify the snapshot without publishing the development repository's history or asset library.
