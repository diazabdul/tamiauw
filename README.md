# TAMIAUW (Maze Rivals)

An **asymmetric, competitive 3D game for two players on one computer**, built in Unity and played with either a keyboard or two custom Arduino controllers.

One player tilts a kitchen table (the **Table**, "Tamy"). The other player steers a rolling ball (the **Ball**, "Miauw") toward the finish line. Roles swap every round, so both players experience both sides.

> Course project for **Teknologi Media dan Aplikasi Interaktif** (Semester 3).

<!-- Add screenshots or a short GIF here, e.g.
![Gameplay](docs/images/gameplay.png)
-->

---

## Table of Contents

1. [Game Overview](#game-overview)
2. [Features](#features)
3. [How to Play](#how-to-play)
4. [Controls](#controls)
5. [Arduino Controller](#arduino-controller)
6. [Getting Started](#getting-started)
7. [Building](#building)
8. [Project Structure](#project-structure)
9. [Architecture Notes](#architecture-notes)
10. [Configuration](#configuration)
11. [Troubleshooting](#troubleshooting)
12. [Further Documentation](#further-documentation)
13. [Credits](#credits)

---

## Game Overview

| Role | Goal | Method |
|------|------|--------|
| **Table (Tamy)** | Make the Ball fall or run out the clock | Tilt the board; use the **Trap** skill to fire the stoves |
| **Ball (Miauw)** | Reach the finish zone before time runs out | Push the ball; use the **Boost** skill for a burst of speed |

The Ball moves mostly because the Table tilts (gravity along the board), but it can also push itself a little. The Table must be careful too: holding the same tilt direction for too long fills a **hold meter** and is punished by locking the table or reversing its controls.

### Winning a round

- **Ball wins** by reaching the finish zone.
- **Table wins** when the Ball loses all its lives (it falls into a hole or off the board) or when time runs out.

### Winning a match

- A regular match is **4 rounds**. Players swap roles after every round, so each player is Table twice and Ball twice.
- A player who builds a lead that the opponent can no longer catch wins early.
- A tie after regular rounds goes to **deuce**: extra rounds are played in pairs with swapped roles. Winning both rounds of a pair wins the match; splitting 1-1 continues to the next pair.
- If still tied after the deuce limit, the player with the faster **total Ball finish time** wins.

The rules are implemented as pure logic in [`MatchRules.cs`](Assets/MazeRivals/Scripts/Game/MatchRules.cs), independent of Unity, so they are easy to test.

## Features

- **Two-player asymmetric gameplay** with role swapping and a full match system (early clinch, deuce, finish-time tie-break).
- **Six playable levels and a tutorial**, from easy learning boards to hard boards with many stoves, plus per-level records.

  | Level | Description |
  |-------|-------------|
  | Tutorial | Autopilot cutscene that shows how a round works |
  | Level 1 | Easy. Holes, bumpers, boost pads and oil slicks (no skills) |
  | Level 2 | Hard. Every board mechanic packed tighter (no skills) |
  | Level 3 | Easy. Introduces the skills: the Table lights the stoves, the Ball boosts |
  | Level 4 | Hard. Many stoves fire at once |
  | Meja Dapur, Talenan | Additional kitchen boards |

- **Four selectable cats** (Awan, Jahe, Kopi, Susu) with expressions that react to the match.
- **Board mechanics**: holes, bumpers, boost pads, oil slicks, glue, steaming pots, trap gates and fire stoves (the ball burns and explodes when it touches an active stove).
- **Two input modes**, used side by side: keyboard, or physical Arduino controllers (tilt sensor + joystick). Each player is detected independently, so one can use a controller while the other uses the keyboard.
- **Full controller menu navigation**, pause menu, settings (sensitivity), "How to Play" overlay and tutorial picker.
- **Game feel**: camera shake, slow-motion callouts, particle effects, adaptive music and sound effects (via the Feel plugin).

## How to Play

1. Pick a **cat** for each player (both players choose simultaneously; a locked cat cannot be taken by the other).
2. Pick a **level**.
3. At the start of each round, read the role card, then press **Skill** to start.
4. Play the round. After it ends, the roles swap and the swap screen asks each player to confirm.
5. After the last round, the results screen shows the winner. **Skill** (or `R`) replays and returns to cat select; **Back** (or `Esc`) returns to the main menu.

A round lasts between 60 and 120 seconds depending on the level, and the Ball has **3 lives** per round.

## Controls

### Keyboard

Controls are tied to the **player**, not the role. Each player keeps the same keys, and the same keys control the board when they are the Table or the ball when they are the Ball.

| | Move / Tilt | Skill |
|---|---|---|
| **Player A** | `W` `A` `S` `D` | `Q` |
| **Player B** | `↑` `←` `↓` `→` | `Right Shift` |

Other keys: `Esc` pause / back, `Enter` or `Space` confirm in menus.

### Arduino controller

| Input | As Table | As Ball | In menus |
|-------|----------|---------|----------|
| Tilt the controller (MPU6050) | Tilts the board | not used | not used |
| Joystick | not used | Moves the ball | Navigate |
| **Skill** button | Trap | Boost | Confirm |
| **Back** button | Pause / back | Pause / back | Back |

Both controllers are identical. Because the roles swap, each controller contains both the tilt sensor (used when its owner is the Table) and the joystick (used when its owner is the Ball).

## Arduino Controller

### Hardware (per controller)

- Arduino Nano V3 (ATmega328P)
- MPU6050 (GY-521) accelerometer
- KY-023 analog joystick
- 2 push buttons (Skill, Back)
- 1 LED + 220 Ω resistor
- USB data cable (one per controller)

| Function | Pin | Notes |
|----------|-----|-------|
| Joystick X / Y | `A0` / `A1` | Analog, centre about 512 |
| Skill button | `D3` | `INPUT_PULLUP`, pressed = LOW (other leg to GND) |
| Back button | `D2` | `INPUT_PULLUP`, pressed = LOW (other leg to GND) |
| LED | `D5` | Through 220 Ω to GND |
| MPU6050 SDA / SCL | `A4` / `A5` | I²C, address `0x68` (or `0x69`) |

### Firmware

The firmware is in [`Arduino/MazeRivalsController/MazeRivalsController.ino`](Arduino/MazeRivalsController/MazeRivalsController.ino). One sketch serves both controllers:

1. Set `PLAYER_ID` at the top of the file: `1` for the first controller, `2` for the second.
2. Select the board (Arduino Nano) and upload.
3. Upload again with the other ID for the second controller.

The firmware reads the sensors about 60 times per second, debounces the buttons (30 ms) and smooths the MPU6050 angles with a low-pass filter.

### Serial protocol (115200 baud)

**Arduino → Unity**, one line per sample:

```
D,<id>,<pitch>,<roll>,<joyX>,<joyY>,<skill>,<back>
```

| Field | Meaning |
|-------|---------|
| `id` | `PLAYER_ID` of the controller |
| `pitch`, `roll` | Tilt angles in degrees (one decimal) |
| `joyX`, `joyY` | Raw joystick values, 0 to 1023 |
| `skill`, `back` | `1` while the button is pressed, otherwise `0` |

On startup the controller also sends `HELLO,<id>` and `MPU:OK` / `MPU:FAIL`.

**Unity → Arduino**, single characters:

| Char | Effect |
|------|--------|
| `T` / `B` | LED on (Table / Ball role) |
| `O` | LED off |
| `I` | Identify: blink the LED `PLAYER_ID` times |

### Calibration

- **Joystick** is centred automatically from the first 30 samples after connecting, so keep the stick untouched when plugging in.
- **Tilt** offsets are handled on the Unity side (`ArduinoPlayerInput`), not in the firmware, so the firmware always reports the raw filtered angles.

### Connecting two controllers

Each player's serial port is set on a `SerialController` component in the scene (one per player). Check the port names in the Windows Device Manager and update them if needed. See [Troubleshooting](#troubleshooting).

## Getting Started

### Requirements

- **Unity 2022.3.62f3** (see `ProjectSettings/ProjectVersion.txt`), Built-in Render Pipeline
- **Git** installed and available in `PATH` (one package, `Eflatun.SceneReference`, is fetched from GitHub)
- Windows (serial support uses `System.IO.Ports`)
- Optional: Arduino IDE and two controllers. The game is fully playable on a keyboard.

### Run in the editor

```bash
git clone https://github.com/diazabdul/tamiauw.git
```

1. Open the folder with Unity Hub using the editor version above. The first import takes a while.
2. Open `Assets/Scenes/Bootstrapper.unity` (the first scene in Build Settings).
3. Press **Play**.

The input mode is **Auto** by default: a player uses the controller if it is connected, otherwise the keyboard.

To test one level directly, use the **Tools > Maze Rivals** menu items (for example *Play Current Scene*) from the level scene you have open.

### Test the controllers

Open `Assets/Scenes/ControllerTest.unity`. It shows live values (tilt, joystick, buttons) for both controllers and has a button that blinks the identify LED.

## Building

1. **File > Build Settings**, platform *Windows*, make sure `Bootstrapper` is the first scene.
2. Build.

Notes for builds:

- Shaders that are only looked up from code with `Shader.Find` are stripped from builds unless they are referenced by an asset or listed under **Project Settings > Graphics > Always Included Shaders**. The runtime effects use `Sprites/Default`, which is always included.
- A development build writes `Player.log` to `%USERPROFILE%\AppData\LocalLow\<company>\<product>\`, which is the first place to look when something works in the editor but not in a build.

## Project Structure

```
tamiauw/
├── Arduino/MazeRivalsController/   Controller firmware (.ino)
├── Assets/
│   ├── Scenes/                     Bootstrapper, MainMenu, level and test scenes
│   ├── MazeRivals/
│   │   ├── Config/                 GameConfig, level data, cat roster, control profiles
│   │   ├── Scripts/
│   │   │   ├── Game/               Rounds, match rules, scoring, scene loading
│   │   │   ├── Gameplay/           Table, ball, holes, stoves, effects
│   │   │   ├── Input/              Keyboard and Arduino input, serial manager
│   │   │   ├── UI/                 Menus, HUD, overlays
│   │   │   └── Audio/              Sound manager and sound bank
│   │   ├── Editor/                 Scene and prefab builder tools
│   │   ├── Prefabs/, Materials/, Art/, Resources/
│   ├── Ardity/                     Unity ↔ Arduino serial library
│   ├── Plugins/                    Feel (MoreMountains), DOTween
│   └── Audio/, Font/, Mesh/, 2D/
├── Packages/manifest.json
└── ProjectSettings/
```

## Architecture Notes

The gameplay code never reads a device directly. It talks to small interfaces, so the keyboard and the Arduino are interchangeable.

```
 Arduino (serial)                         Keyboard
       │                                      │
  Ardity SerialController (thread + queue)    │
       │                                      │
 SerialControllerManager  ── parses lines,    │
       │                     tracks connection│
 ArduinoPlayerInput ────────────┐   KeyboardPlayerInput
 (calibration, deadzone,        │             │
  edge detection)               ▼             ▼
                          InputProvider  (chooses device per player,
                                │         swaps Table/Ball roles)
              ITableInput / IBallInput / IMenuInput
                                │
                  TableController · BallController · Menus
```

- **`ITableInput`** provides tilt, **`IBallInput`** provides movement, **`IMenuInput`** provides menu steps, confirm and back. Both input implementations support all three.
- **`InputProvider`** is told which player is the Table (`SetRoles`) and returns the right input object, so swapping roles needs no controller changes.
- **`SerialControllerManager`** parses each `D,...` line into a `ControllerData` struct and reports connect/disconnect events. It also warns when a controller's `PLAYER_ID` does not match the port slot it is plugged into.
- The serial queue is intentionally tiny (`maxUnreadMessages = 1`): old samples are dropped so input stays fresh instead of lagging behind.
- **Match flow** is a state machine in `RoundManager` (intro, playing, swap screen, celebration, match end), with the win rules kept separate in `MatchRules`.

## Configuration

Balancing values live in `Assets/MazeRivals/Config/GameConfig.asset` (a ScriptableObject). Per-level values (round duration, maximum tilt, whether skills are enabled) are in each `LevelData` asset.

| Field | Value | Meaning |
|-------|-------|---------|
| `maxTiltAngle` | 12° | Maximum table tilt (levels can override) |
| `ballPushForce` | 3 | Force from the Ball player's own input |
| `ballMaxSpeed` | 8 | Ball speed limit |
| `boostForce` / `boostCooldown` | 10 / 5 s | Ball skill |
| `trapDuration` / `trapCooldown` | 2 s / 8 s | Table skill |
| `roundDuration` | 75 s | Default; levels may override |
| `roundsPerMatch` | 4 | Regular rounds per match |
| `ballLives` | 3 | Lives per round |
| `respawnDelay` | 1 s | Delay before the ball respawns |
| `tiltFullAngle`, `tiltDeadzone` | 25°, 2° | How the controller tilt maps to board tilt |

The `Profile_*` assets in the same folder hold control profiles for the analog and gyro inputs. Table punishments (lock, reverse) are configured in `TablePunishmentSettings.asset`.

## Troubleshooting

| Symptom | Likely cause and fix |
|---------|----------------------|
| `The port 'COMx' does not exist` | The serial port set on that player's `SerialController` is wrong. Check the real port in Device Manager and update the component. The game keeps retrying and logs this once. |
| Controller not detected | Close the Arduino Serial Monitor (it holds the port), use a data-capable USB cable, check the baud rate is 115200. |
| Warning: *Slot COM Player X receives firmware PLAYER_ID=Y* | The controllers are swapped or both have the same `PLAYER_ID`. Swap the ports or re-upload with the correct ID. |
| Joystick does nothing after plugging in | Auto-calibration needs the stick left at centre for the first moments. Replug without touching it. |
| `MPU:FAIL` at startup | Check the I²C wiring (`A4`/`A5`), power, and the sensor address (`0x68` / `0x69`). The game still runs, but tilt stays at 0. |
| Something works in the editor but not in a build | Read `Player.log` of a development build. Typical causes are stripped shaders (see [Building](#building)). |
| Package resolution error on first open | Install Git and make sure it is in `PATH`, then reopen the project. |

## Further Documentation

Design and planning notes written during development are in `Assets/`:

- [`BRIEF_MAZE_RIVALS.md`](Assets/BRIEF_MAZE_RIVALS.md): original game brief and rules
- [`CONTROLLER_DESIGN.md`](Assets/CONTROLLER_DESIGN.md): original controller design (the current hardware differs slightly: one LED and two push buttons)
- [`BRIEF_NEW_PHYSICS.md`](Assets/BRIEF_NEW_PHYSICS.md): board physics
- [`BRIEF_AUDIO.md`](Assets/BRIEF_AUDIO.md), [`BRIEF_UI_ASSETS.md`](Assets/BRIEF_UI_ASSETS.md), [`BRIEF_LEVEL_WASTAFEL.md`](Assets/BRIEF_LEVEL_WASTAFEL.md): audio, UI and level briefs

## Credits

- **Authors**: Diaz Abdul and team *(add the remaining team members here)*
- **Course**: Teknologi Media dan Aplikasi Interaktif, Semester 3
- **Third-party assets**
  - [Feel](https://feel.moremountains.com/) by More Mountains (game feel, feedbacks)
  - [Ardity](https://github.com/dwilches/Ardity) by Daniel Wilches (Unity ↔ Arduino serial)
  - [DOTween](http://dotween.demigiant.com/) by Demigiant (tweening)
  - [Eflatun.SceneReference](https://github.com/starikcetin/Eflatun.SceneReference)
  - Fredoka font (Google Fonts, SIL Open Font License)

## License

*(Add a license here, or state "All rights reserved" if the project is not open source.)*
