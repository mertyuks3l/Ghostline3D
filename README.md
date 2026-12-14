# Ghostline: Kill Switch

A low-poly cyberpunk stealth game in third person, made with Unity 6.3 LTS and Blender.

You are Ghost, a hacker. Silas Mordane's company has sold forty million neural implants, and each one has a kill switch. Get into his tower, climb three floors and kill him. You can't win a fight with what's inside, so make the building fight for you.

![Title screen](docs/title.jpg)

| Hacking a door | A guard with implants | The target |
|---|---|---|
| ![Hacking a door](docs/hacking.jpg) | ![A guard](docs/guard.jpg) | ![Silas Mordane](docs/mordane.jpg) |

## Download

Get the Windows or Linux version from the [latest release](https://github.com/mertyuks3l/Ghostline3D/releases/latest). Unpack it, then start `Ghostline.exe` on Windows or `Ghostline.x86_64` on Linux.

## Controls

| Key | Action |
|---|---|
| W A S D | Move |
| Shift | Run. Running is loud: the ring on the map shows how far you are heard |
| C | Crouch: quiet, harder to see, fits through vents |
| Mouse | Look. Centre a device to target it |
| 1 2 3 | Run a hack on the target. It costs RAM chips, which refill slowly |
| Q | Network vision: devices and tagged enemies through walls, and your current goal |
| E | Use terminals and lifts. Leave a hijacked camera |
| Space or E | Lock a ring while breaching a terminal |
| Tab | Mission screen: main, current, optional and completed missions |
| Esc | Pause, mouse sensitivity and volume |
| F1 | Debug menu |

## Debug menu

Press F1 at any time to change the game while you play: 83 values for the player, hacking, guards, robots, drones, the alarm, the target and the view. Changed values turn yellow and each has its own Reset button.

- The game freezes while the menu is open, unless you tick **Keep the game running**.
- Changes stay when you die or restart, but are gone when you close the game. Press **Save** to keep them and **Load** to bring them back.
- **Copy changes** puts a list of what you changed on the clipboard.
- There are also buttons to jump to a floor, open everything, end the alarm, and refill health and RAM.

## What's in the game

- **Enemies:** guards, walking robots and drones. They patrol, investigate, search and fight, and can be rerouted or disabled. They see with a vision cone and a line-of-sight check, and they hear you.
- **Alarms:** you have 60 health and no weapon. While they hunt you, lifts, terminals, Mordane's implants and the way out are locked, and you don't heal. Each new alarm on a floor makes the search longer and the guards sharper, so sprinting through doesn't work.
- **Hacking:** loop or hijack cameras, force or jam doors, cut lights, overload devices to make noise, blind guards, fake their radio orders and reboot robots.
- **Terminals:** a timing minigame that raises your clearance or switches off lasers and safety interlocks. A failed breach gets traced.
- **The target:** Mordane keeps a routine between his desk, monument, immersion chair and bar, and runs to his panic room when the alarm sounds. A briefing shows him before each run, and a gold ring marks him in the penthouse. He can die by two staged accidents or up close.
- **Wren:** your handler. She speaks over the radio in a video call window.
- **Voices:** guards, androids and Mordane talk. You hear them from where they stand, muffled by walls, so listening tells you who is near.

## Open the project

1. Install [Git LFS](https://git-lfs.com) before you clone. One generated file, `TowerMeshes.asset`, is over GitHub's 100 MB limit. GitHub's **Download ZIP** may leave it out.
2. Open the folder with Unity **6000.3.30f1**.
3. Open `Assets/Ghostline/Scenes/MordaneTower.unity` and press Play.

If the building is missing, choose **Ghostline > Build everything** to generate it again.

To make a Windows version, choose **Ghostline > Build for Windows**. It goes to `Build/Windows`.

To make a Linux version, choose **Ghostline > Build for Linux**. It goes to `Build/Linux`. You can do this from Windows, but first add **Linux Build Support (Mono)** to the editor in Unity Hub and restart Unity.

**Ghostline > Build for Windows and Linux** makes both.

## Where things are

| Path | Contents |
|---|---|
| `Assets/Ghostline/Scripts` | The game |
| `Assets/Ghostline/Editor/TowerData.cs` | Floor plans, patrols and devices, as data |
| `Assets/Ghostline/Editor/TowerBuilder.cs` | Builds the materials, prefabs and scene from that data |
| `Assets/Ghostline/Models` | The 76 models, exported from Blender |
| `ArtSource` | Python scripts that make the models |
| `VoiceSamples` | The voice lines, and the scripts that prepare them |

Edit `TowerData.cs` rather than the scene: **Build everything** replaces the scene.

To export the models again:

```
blender -b --factory-startup -P ArtSource/build_models.py -- --export
```

`PlaytestBot.cs` can play the whole mission by itself. It's for testing and isn't included in normal builds.

## Credits

- All voices are synthetic. Wren, the guards and Mordane are made with [ElevenLabs](https://elevenlabs.io). The androids use the `am_michael` voice of [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M) (Apache 2.0).
- Music and sound effects are generated in code by `Sfx.cs`.
- [MCP for Unity](https://github.com/CoplayDev/unity-mcp) is an editor tool used during development.
- `Assets/Settings`, `Assets/Scenes` and `Assets/TutorialInfo` come from Unity's URP template.
