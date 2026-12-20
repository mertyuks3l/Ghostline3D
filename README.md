# Ghostline: Kill Switch

A low-poly cyberpunk stealth game in third person, made with Unity 6.3 LTS and Blender.

**Final project track: 3D.** [How it covers the rubric](#rubric-3d-track) is listed below.

You are Ghost, a hacker. Silas Mordane's company has sold forty million neural implants, and each one has a kill switch. Get into his tower, climb three floors and kill him. You can't win a fight with what's inside, so make the building fight for you.

There are two missions. You can play either one first, on Easy, Normal or Hard:

- **Kill switch:** Silas Mordane, in his own tower.
- **Encore:** Mirelle, the biggest voice in the city. She has hidden the kill switch in her last song. Get backstage at Halo Arena and stop the show before she sings it.

![Title screen](docs/title.jpg)

| Hacking a door | A guard with implants | The target |
|---|---|---|
| ![Hacking a door](docs/hacking.jpg) | ![A guard](docs/guard.jpg) | ![Silas Mordane](docs/mordane.jpg) |

| Encore: the concert | Encore: backstage | The second target |
|---|---|---|
| ![The stage and the crowd](docs/arena.jpg) | ![The dressing rooms](docs/backstage.jpg) | ![Mirelle](docs/mirelle.jpg) |

## Download

Get the Windows, Linux or Android version from the [latest release](https://github.com/mertyuks3l/Ghostline3D/releases/latest). Unpack it, then start `Ghostline.exe` on Windows or `Ghostline.x86_64` on Linux. On Android, install `Ghostline.apk` and play with a keyboard and mouse: there are no touch controls.

## Controls

| Key | Action |
|---|---|
| W A S D | Move |
| Shift | Run. Running is loud: the ring on the map shows how far you are heard |
| Space | Jump. Landing makes a noise |
| C | Crouch: quiet, harder to see, fits through vents |
| Mouse | Look. Centre a device to target it |
| 1 2 3 | Run a hack on the target. It costs RAM chips, which refill slowly. Walk or stand still while it uploads: running stops it |
| Q | Network vision: devices and tagged enemies through walls, and your current goal |
| E | Use terminals and lifts, pick up a can. Leave a hijacked camera |
| Left click or G | Throw what you are holding at the crosshair. Guards go and look where it lands |
| Space or E | Lock a ring while breaching a terminal |
| Tab | Mission screen: main, current, optional and completed missions |
| Esc | Pause, mouse sensitivity and volume |
| F1 | Debug menu |

## Debug menu

Press F1 at any time to change the game while you play: 87 values for the player, hacking, guards, robots, drones, the alarm, the target and the view. Changed values turn yellow and each has its own Reset button.

- The game freezes while the menu is open, unless you tick **Keep the game running**.
- Changes stay when you die or restart, but are gone when you close the game. Press **Save** to keep them and **Load** to bring them back.
- **Copy changes** puts a list of what you changed on the clipboard.
- There are also buttons to jump to a floor, open everything, end the alarm, and refill health and RAM.

## What's in the game

- **Enemies:** guards, walking robots and drones. They patrol, investigate, search and fight, and can be rerouted or disabled. They see with a vision cone and a line-of-sight check, and they hear you.
- **Difficulty:** Easy, Normal and Hard change your health, how quickly guards notice you and how long they search.
- **The concert:** in Encore the music is loud, then quiet, over and over. While it is loud nobody hears you run. The crowd, the lights and the screen follow the beat. Mirelle sings, the fans cheer, clap and chant her name, and when she dies the music stops and they panic.
- **Alarms:** on Normal you have 60 health, and you have no weapon. While they hunt you, lifts, terminals, Mordane's implants and the way out are locked, and you don't heal. Each new alarm on a floor makes the search longer and the guards sharper, so sprinting through doesn't work.
- **Hacking:** loop or hijack cameras, force or jam doors, cut lights, overload devices to make noise, blind guards, fake their radio orders and reboot robots. A hack needs a steady hand: running stops the upload, and a guard who sees you do it knows it was you and comes to look.
- **Cans:** pick one up and throw it. It flies and bounces with real physics, and the first knock draws guards.
- **Terminals:** a timing minigame that raises your clearance or switches off lasers and safety interlocks. A failed breach gets traced.
- **The target:** Mordane keeps a routine between his desk, monument, immersion chair and bar, and runs to his panic room when the alarm sounds. A briefing shows him before each run, and a gold ring marks him in the penthouse. He can die by two staged accidents or up close. Mirelle sings, checks her hologram and rests in her suite, and has two accidents of her own.
- **Wren:** your handler. She speaks over the radio in a video call window.
- **Voices:** guards, androids, Mordane and Mirelle talk. You hear them from where they stand, muffled by walls, so listening tells you who is near.

## Rubric: 3D track

| Criterion | Where to find it |
|---|---|
| **AI** | Three enemy types share one state machine in `Enemy.cs`: Patrol, Investigate, Combat, Search, Rerouted, Disabled. They move on the NavMesh, see with a cone plus a line-of-sight raycast, and hear footsteps, landings, alarms and thrown cans. The targets have their own routine in `Target.cs`: Walking, Busy, Fleeing, Hiding, Dead |
| **Player and camera** | `Player.cs` moves a Character Controller with the Input System: walk, run, crouch, jump and ramps. `PlayerCamera.cs` steers three Cinemachine cameras (shoulder, hijacked camera, title). Cinemachine's obstacle avoidance keeps the shoulder camera out of walls |
| **Core loop** | Two missions and three difficulties. Briefing, floors with clearance to earn, the kill, then escape. Win and lose screens, a rank, and a checkpoint on each floor. `GameManager.cs`, `Missions.cs` |
| **Level** | Mordane Tower: lobby, offices and labs, and penthouse. Halo Arena: backstage and the concert, in a style of its own (`ArenaBuilder.cs`). Built from modular pieces on a 2 m grid, with light and neon leading to doors and goals. Each floor has a platform with ramps, baked into the NavMesh |
| **Physics** | Rigidbody cans (`Throwable.cs`), laser triggers, named layers, and raycasts for sight, hacking and noise. Things to use: cans, doors, terminals, lifts, fuse boxes, kill devices |
| **UI** | UI Toolkit. Ten small parts in `Scripts/Hud` listen to `GameEvents.cs`. Labels in the world follow enemies and goals. Menus for title, briefing, help, pause, missions, death and victory |
| **Crowd and light show** | Hundreds of fans are drawn with GPU instancing from one script, `Crowd.cs`. `LightShow.cs` aims the lamps in time with the music. The screen and the beams are small shaders |
| **Animation and effects** | Everyone has a jointed body and an Animator. Blend trees go from idle to walk to run by real speed, with more for crouching, crawling and jumping. Separate layers handle aiming, firing, carrying and throwing. Sparks, muzzle flashes, camera shake and post-processing |
| **Audio** | Music that follows the alarm, 3D effects and voices muffled by walls, and a volume setting. `Sfx.cs`, `Barks.cs`, `Wren.cs` |
| **Code** | Numbers are ScriptableObjects in `Assets/Ghostline/Data`, to tune in the Inspector. Parts talk through events and the `IInteract` interface |
| **Build** | Windows, Linux and Android builds, with the performance below |

### Performance

Measured with Unity's profiler counters in a Windows development build at 1920 × 1080, without a frame limit, on a laptop with a GeForce RTX 3050:

| Floor | Average | Slowest 1% of frames | Draw calls |
|---|---|---|---|
| 1 | 104 fps | 13.5 ms | 3217 |
| 2 | 108 fps | 14.0 ms | 2878 |
| 3 | 108 fps | 14.1 ms | 2582 |

Halo Arena was measured more simply, with the whole crowd in view in a normal test build: 99 fps, slowest frame 14.8 ms.

60 fps needs 16.7 ms per frame. More than 99% of the frames on each floor were faster than that.

To measure again, make a build with `TowerBuilder.BuildBot(path, true)` and start it with `-performance -ghostlineBot Vents`. The results are in the log.

## Open the project

1. Install [Git LFS](https://git-lfs.com) before you clone. One generated file, `TowerMeshes.asset`, is over GitHub's 100 MB limit. GitHub's **Download ZIP** may leave it out.
2. Open the folder with Unity **6000.3.30f1**.
3. Open `Assets/Ghostline/Scenes/MordaneTower.unity` and press Play.

If the building is missing, choose **Ghostline > Build everything** to generate it again.

To make a Windows version, choose **Ghostline > Build for Windows**. It goes to `Build/Windows`.

To make a Linux version, choose **Ghostline > Build for Linux**. It goes to `Build/Linux`. You can do this from Windows, but first add **Linux Build Support (Mono)** to the editor in Unity Hub and restart Unity.

**Ghostline > Build for Windows and Linux** makes both.

To make an Android version, choose **Ghostline > Build for Android**. It goes to `Build/Android/Ghostline.apk`. First add **Android Build Support**, with **OpenJDK** and **Android SDK & NDK Tools**, to the editor in Unity Hub.

## Where things are

| Path | Contents |
|---|---|
| `Assets/Ghostline/Scripts` | The game. The interface is in `Hud` |
| `Assets/Ghostline/Data` | Numbers for the player, enemies and alarm, to change in the Inspector |
| `Assets/Ghostline/Animation` | Animation clips and the Animator Controller. Delete the folder and choose **Build everything** to write them again |
| `Assets/InputSystem_Actions.inputactions` | Which key does what |
| `Assets/Ghostline/Editor/TowerData.cs` | Floor plans, patrols and devices, as data |
| `Assets/Ghostline/Editor/TowerBuilder.cs` | Builds the materials, prefabs and scene from that data |
| `Assets/Ghostline/Editor/ArenaBuilder.cs` | The look of Halo Arena: styles per room, stage, crowd and lamps |
| `Assets/Ghostline/Models` | The 150 models, exported from Blender |
| `ArtSource` | Python scripts that make the models |
| `VoiceSamples` | The voice lines, and the scripts that prepare them |

Edit `TowerData.cs` rather than the scene: **Build everything** replaces the scene.

To export the models again:

```
blender -b --factory-startup -P ArtSource/build_models.py -- --export
```

`PlaytestBot.cs` can play the whole mission by itself. It's for testing and isn't included in normal builds.

## Credits

- All voices are synthetic. Wren, the guards, Mordane and Mirelle are made with [ElevenLabs](https://elevenlabs.io). The androids use the `am_michael` voice of [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M) (Apache 2.0).
- Music and sound effects are generated in code by `Sfx.cs` and `ShowSound.cs`, except the crowd cheering and applause in Encore: recordings by storegraphic ("Crowd Cheers") and voicebosch ("Crowd Cheering") from [Pixabay](https://pixabay.com), in `Assets/Ghostline/Resources/Crowd`.
- Animations are written as keyframes by `AnimationBuilder.cs`. The models are made by the scripts in `ArtSource`.
- Unity packages: [Cinemachine](https://docs.unity3d.com/Packages/com.unity.cinemachine@3.1), Input System, AI Navigation and the Universal Render Pipeline.
- [MCP for Unity](https://github.com/CoplayDev/unity-mcp) is an editor tool used during development.
- `Assets/Settings`, `Assets/Scenes` and `Assets/TutorialInfo` come from Unity's URP template.
