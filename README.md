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

## Gallery

### Playable machines

![SPRINGY TV, IRON, LAMP RADIO, DOUBLE DRYER, HAIRGATOR, FANCOPTER, ANTIQUE RADIO](Media/Showcase/avatars-01.jpg)

<details>
<summary>More machines — 14 in total</summary>

![CLOCK RADIO, ROUND FRIDGE, ANTIQUE BULB, BULB, FLUORESCENT BULB, LED BULB, STEALTH BULB](Media/Showcase/avatars-02.jpg)

</details>

### Enemies

![MECHANICAL SPIDER, MECHANICAL RAT, DISTILLER BOT, WORM BOT, GUARD DOG, METAL PIGEON, MOWER BOT, TRACKED SNAIL](Media/Showcase/enemies-01.jpg)

<details>
<summary>More enemies — 24 in total</summary>

![CUTTER BOT, CLEANER BOT, HAZMAT BOT, SCRUBBER BOT, SAW WALKER, TOASTER BOT, PATROL BOT, CARGO BOT](Media/Showcase/enemies-02.jpg)

![GARDEN MINE, HAZARD MINE, SPIKED MINE, ANTENNA MINE, TWIN-LENS MINE, SPIKED CRAWLER, ARMORED CRAWLER, TWO-WHEEL SCOUT](Media/Showcase/enemies-03.jpg)

</details>

### Upgrades & customization

![LUNAR WIZARD on SPRINGY TV, COOK HAT on IRON, VIKING on HAIRGATOR, CYLINDER on ANTIQUE RADIO, NIGHT GOOGLES on ROUND FRIDGE](Media/Showcase/upgrades-01.jpg)

<details>
<summary>More upgrades — 20 examples in total</summary>

13 hats and 6 glasses shown on 13 different playable machines, plus a stamina module.

![RED OCTOPUS on LAMP RADIO, WINTER HAT on FANCOPTER, AQUARIUM HAT on CLOCK RADIO, GOOD CYBORG on SPRINGY TV, HUNGRY PLANT on LED BULB](Media/Showcase/upgrades-02.jpg)

![PUMPKIN on ROUND FRIDGE, ALBINO SPIDER on ANTIQUE BULB, ROTOR HAT on BULB, STEAMPUNK on LAMP RADIO, PIXEL on ANTIQUE RADIO](Media/Showcase/upgrades-03.jpg)

![YELLOW RUBBER DUCK on FLUORESCENT BULB, RAINBOW UMBRELLA on STEALTH BULB, SUPERHERO on LAMP RADIO, HYPNOSIS on ROUND FRIDGE, STAMINA +3](Media/Showcase/upgrades-04.jpg)

</details>

[Names and model order](Media/Showcase/CATALOG.md)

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
