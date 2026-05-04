# System Recovery — VR Escape Room

A single-player VR escape room built with Unity 2022.3 and XR Interaction Toolkit. The player is a technician inside a failing industrial control room and must restore four interconnected systems in sequence to prevent a reactor meltdown and unlock the exit door.

---

## Team

**Team 4 — Engineering Virtual Reality Systems, MTech Spring 2026**

| Name | Roll Number |
|---|---|
| Sai Vineesh Chennamsetti | 2019112010 |
| Panem Chaitanya Kumar | 2025204023 |

---

## Requirements

| Dependency | Version |
|---|---|
| Unity Editor | 2022.3.62f1 or 2022.3.62f3 |
| XR Interaction Toolkit | 2.6.5 |
| OpenXR Plugin | 1.9.1 |
| TextMeshPro | 3.0.7 |
| Input System | 1.7.0 |

---

## Getting Started

**1. Open the project**

Open Unity Hub → Add → select the `vr proj/` folder. Unity will import packages and compile scripts on first open (may take a few minutes).

**2. Build the scene**

From the Unity menu bar, click:

```
EscapeRoom → Build Scene
```

This generates the entire scene in code — room geometry, lighting, all puzzle components, HUD panels, and cross-references. Re-running it clears and rebuilds from scratch.

**3. Press Play**

Click the Play button. No VR headset is required — every interactable responds to mouse clicks (`OnMouseDown` fallback) for desktop testing.

**4. VR headset (optional)**

After building the scene, add an XR Origin via **GameObject → XR → XR Origin (VR)** and position it at `(0, 0, -2)`. Build and deploy via **File → Build Settings**.

---

## Gameplay

Puzzles must be solved in order. Each one unlocks the next.

### Puzzle 1 — Power Grid
Five circuit breakers on the north-wall server rack. Flip them in the sequence shown on the rack label:

```
3 → 1 → 4 → 5 → 2
```

Flipping the wrong breaker resets all five back to off.

### Puzzle 2 — Wire Panel
Six colour-coded socket pairs on the west wall. Connect each left socket to the matching right socket by colour. Click a left socket to select it, then click the matching right socket to connect.

Wrong match — all connections reset. One mistake loses all progress.

### Puzzle 3 — Security Keypad
A 3×2 keypad on the east wall. Enter the six-digit code written on the sticky note on the server rack:

```
3 → 1 → 4 → 2 → 6 → 5
```

Wrong digit resets the entire entry.

### Puzzle 4 — Reactor Calibration
Four rotary dials on the south wall. Click each dial to cycle its value (0–9). Set all four to the target shown on the reference display above the panel:

```
4   7   2   6
```

Press the green CONFIRM button to submit. Wrong submission resets all dials to zero.

### Win
Once all four puzzles are solved, the exit door slides open and a victory message is displayed. The console prints a session report showing elapsed time and fail counts per puzzle.

---

## Controls

| Action | Desktop | VR |
|---|---|---|
| Interact | Left mouse click | Controller trigger (select) |
| Move | — | Physical movement / joystick |

---

## Project Structure

```
Assets/Scripts/
  Core/           FSM, event bus, GameManager, session stats, audio, lighting, hints
  Puzzles/        BasePuzzle + four puzzle implementations
  Interactables/  CircuitBreaker, WireSocket, KeypadKey, DialButton, ConfirmButton, ExitDoor
  Feedback/       HUDManager, WarningLight
  UI/             ProgressHUD (live puzzle status + timer)
  Editor/         EscapeRoomSceneBuilder (EscapeRoom → Build Scene menu)
```

### Architecture highlights

- **Generic FSM** (`StateMachine<TState>`) — every puzzle transitions through `Locked → Active → Solved`
- **Static event bus** (`GameEvents`) — puzzles raise events; HUD, audio, lighting, and stats subscribe independently with no direct references
- **Instance materials** — every interactable creates its own `Material` in `Awake()` so runtime colour/emission changes don't bleed across objects
- **Code-generated scene** — no manual Inspector wiring; the entire scene is built by `EscapeRoomSceneBuilder`

---

## Hints

After 3 consecutive failures on the same puzzle, a contextual hint appears automatically on the HUD panel.

---

## Known Limitations

- Scene must be rebuilt via **EscapeRoom → Build Scene** after any script changes that affect the builder
- Puzzle solutions are fixed per build (not randomised per session)
- No save/load — progress is lost on Play stop
