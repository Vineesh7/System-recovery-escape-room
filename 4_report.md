# System Recovery Escape Room — Project Report

**Course:** Engineering Virtual Reality Systems  
**Team Number:** 4  
**Project Title:** System Recovery Escape Room  
**Engine / SDK:** Unity 2022.3.62f1 · XR Interaction Toolkit 2.6.5 · OpenXR 1.9.1 · TextMeshPro 3.0.7  
**Team Members:** Sai Vineesh Chennamsetti (2019112010), Panem Chaitanya Kumar (2025204023)  
**Submission Date:** May 2026  
**Demo Video:** https://youtu.be/O8T9o2_0NoE  

---

## Table of Contents

1. [Project Overview](#1-project-overview)
2. [Comparison: Initial Requirements, Prototype, and Final Build](#2-comparison-initial-requirements-prototype-and-final-build)
3. [What We Learned from Prototyping](#3-what-we-learned-from-prototyping)
4. [Challenges Encountered](#4-challenges-encountered)
5. [Final Architecture Summary](#5-final-architecture-summary)
6. [Future Improvements](#6-future-improvements)
7. [Conclusion](#7-conclusion)

---

## 1. Project Overview

System Recovery Escape Room is a single-player virtual reality experience set inside a decommissioned industrial control room. The narrative premise is simple but effective: a reactor system has failed, all safety interlocks have tripped, and the player is the only technician on-site. To prevent a meltdown and unlock the emergency exit, the player must physically restore four interconnected subsystems in the correct order:

1. **Power Grid** — restore electrical power by flipping five circuit breakers in the correct scrambled sequence
2. **Network Panel** — re-establish network connectivity by matching six colour-coded wire pairs in the correct socket arrangement
3. **Security Keypad** — override the security lock by entering a six-digit authorisation code found on a sticky note on the server rack
4. **Reactor Calibration** — set four rotary dials to a precise target reading and submit via the CONFIRM button

Each puzzle is physically gated behind the previous one. Until the Power Grid is solved, every other panel is dark and non-interactive. This sequential dependency is not just a narrative convenience — it is the central design constraint that makes the experience feel like a coherent system rather than four unrelated minigames.

The entire environment — all geometry, lighting, materials, puzzle components, HUD panels, and cross-component references — is generated at runtime from a single C# editor script (`EscapeRoomSceneBuilder.cs`). The player triggers scene construction by running **EscapeRoom → Build Scene** from the Unity menu bar. No manual scene authoring in the Inspector is required. This approach was chosen deliberately so that changes to puzzle design, room layout, or object properties could be made in code and immediately reflected in the scene without manual drag-and-drop wiring.

The project supports two input modes: XR controller interaction on a VR headset (via OpenXR and the XR Interaction Toolkit's `selectEntered` event), and desktop mouse-click testing via Unity's `OnMouseDown()` fallback on every interactable. This dual-input design significantly accelerated iteration during development, since the full puzzle chain could be tested without putting on a headset.

---

## 2. Comparison: Initial Requirements, Prototype, and Final Build

### 2.1 Initial Requirements (Proposal Stage)

The project proposal defined the following system-level requirements. These were the commitments made before any code was written.

**Architectural Requirements:**

| Requirement | Rationale |
|---|---|
| FSM-based object state management | Every interactive object must transition between explicit named states (e.g., Locked, Active, Solved) with no implicit boolean flags scattered across the code |
| Event-driven inter-system communication | Puzzles must not hold direct references to feedback systems; all cross-component messages must pass through an event bus |
| Sequential puzzle chain with hard gating | Later puzzles must be physically non-interactive until earlier ones are solved |
| VR and desktop dual input | XR controller interaction for headset; `OnMouseDown` fallback for Editor testing |
| Real-time HUD feedback | World-space text messages confirm correct and incorrect actions immediately |
| Warning light and audio on failure | Physical environmental feedback (a flashing red light) reinforces the penalty for wrong actions |
| Adaptive hint system | After three or more consecutive failures on the same puzzle, a contextual hint appears automatically |
| Session statistics | Elapsed time and per-puzzle fail counts are recorded throughout the session and printed as a report on win |

**Puzzle Specification from Proposal:**

| Puzzle | Mechanic | Scale |
|---|---|---|
| P1 — Power Grid | Flip 3 circuit breakers in order 1→2→3 | 3 objects |
| P2 — Network Panel | Press 4 buttons in order A→C→B→D | 4 objects |
| P3 — Security Keypad | Enter 4-digit code 2-4-1-3 on a 2×2 keypad | 4 keys |
| Win | All 3 solved → exit door opens | — |

These requirements were deliberately minimal so that the prototype could explore the design space and refine the implementation before committing to complexity.

---

### 2.2 Prototype Stage

The prototype stage was focused on proving that all the architectural requirements could be satisfied together in a running Unity scene. The questions being answered were: Can the FSM communicate correctly with the XR Interaction Toolkit? Will the event bus decouple things cleanly enough that the HUD has zero knowledge of puzzle logic? Can the scene builder generate a fully-wired scene from code alone?

**What was implemented in the prototype:**

The core architecture was fully realised. The generic `StateMachine<TState>` was written as a reusable class that accepted any enum as its state type, fired typed transition events, and prevented re-entry into the current state. The `BasePuzzle` abstract `MonoBehaviour` wrapped this FSM and exposed `Activate()`, `Lock()`, `Solve()`, and `Fail()` methods, with `OnActivated()`, `OnLocked()`, `OnSolvedInternal()` as override hooks for subclasses. The `GameEvents` static event bus was fully implemented with events including `OnPuzzleSolved`, `OnPuzzleFailed`, `OnGameWon`, and `OnGameStarted`. The scene builder generated the full room geometry, all interactive objects, lighting, HUD panels, and wired all cross-references at build time.

The prototype was fully playable. All three puzzles worked. The sequential chain unlocked correctly. Audio played on correct and incorrect actions. The WarningLight flashed on failure. The exit door slid open on game win. The HintSystem counted failures and displayed hints.

**What the prototype revealed as insufficient:**

Playing through the prototype honestly was humbling. The puzzles were too easy.

The Power Grid puzzle with three breakers was solved by every test player in under 30 seconds. The breakers were labelled CB_1, CB_2, CB_3 and the correct order was 1→2→3. No deduction was required; the labels were the solution. There was nothing to read, remember, or reason about.

The wire puzzle with four colour pairs was equally trivial. Because a wrong match only cleared the pending selection (the one wire being dragged) but kept all previously-connected wires in place, a player could connect any socket by trial and error — click left, click right, if it connects it stays, if it doesn't just try the next right socket. The puzzle had no penalty and therefore no tension.

The 4-digit code on a 2×2 keypad was the worst offender. With only four keys, a player could brute-force every permutation in a few minutes even without reading the sticky note clue. The puzzle did not require the player to engage with the environment at all.

There was also no fourth puzzle, which meant the experience was over in roughly two to three minutes for any player who read the environment carefully. That was shorter than acceptable for an MTech course project presentation.

**Technical bugs found in the prototype:**

Three significant technical bugs emerged during prototype testing that informed the final implementation.

First: all world-space text was mirrored. Text on the north wall (Y-rotation 180°) appeared as a reflected mirror image of the intended string. This was visually obvious and embarrassing, and it took significant debugging to understand the cause (described in detail in Section 5.1).

Second: the security code would stop accepting input after the second digit. The `int[]` field initialiser `public int[] correctCode = { 2, 4, 1, 3 };` was being deserialized inconsistently, resulting in the array containing `{ 2, 4, 0, 0 }` at runtime in some Play mode sessions (Section 5.3).

Third: the WarningLight, HUD, and AudioManager subscribed to `GameEvents` but only the first two subscriptions were being fired when both `RaisePuzzleFailed` and `RaisePuzzleSolved` were invoked in the same frame. This was traced to a static event unsubscription ordering issue in the `GameManager.OnDestroy()` path.

---

### 2.3 Final Build

The final build addressed every gap identified during prototype review. The changes were designed to increase cognitive engagement without changing the fundamental aesthetic or interaction style of the escape room.

**Puzzle 1 — Power Grid (5 breakers, scrambled sequence):**

The number of circuit breakers was expanded from 3 to 5. The correct flip order was changed from the trivially obvious sequential `1→2→3` to the scrambled sequence `3→1→4→5→2`. The rack label above the circuit breaker panel now reads *"RESTORE SEQUENCE: 3 → 1 → 4 → 5 → 2"* and the HUD activation message repeats this information when the puzzle activates. The scrambled sequence requires the player to read the label, mentally map from sequence position to physical position, and remember the order — a meaningful cognitive task instead of just left-to-right clicking.

Wrong-order detection was already present in the prototype (flipping a breaker out of sequence resets all five back to off). The expanded breaker count made this penalty more meaningful because there was more progress to lose.

**Puzzle 2 — Wire Panel (6 colour pairs, reset-all on wrong match):**

Two additional colour pairs (orange and cyan) were added, expanding from 4 to 6. More importantly, the failure behaviour was completely redesigned. In the prototype, a wrong match only cleared the pending selection. In the final build, a wrong match destroys every connected wire, resets every socket to idle, and forces the player to start over from zero. This is the most significant mechanical change in the project. It transforms the wire puzzle from a risk-free trial-and-error exercise into a high-stakes memory and observation task. Players must study both columns before committing to any connection, because one mistake costs everything.

Implementing this required the `SpawnWire()` helper to return the created `GameObject` (previously it returned `void`), the puzzle to track all spawned wires in a `List<GameObject>`, and `WireSocket` to expose a `ResetSocket()` method that re-enables XR interaction and reverts the socket's material to the idle state (which required converting the `IsConnected` auto-property to a backing field so the reset could assign it without exposing a setter to the world).

**Puzzle 3 — Security Keypad (6 keys, 6-digit code):**

The keypad was expanded from a 2×2 grid (4 keys, labelled 1–4) to a 3×2 grid (6 keys, labelled 1–6). The security code was changed from the 4-digit `2-4-1-3` to the 6-digit `3-1-4-2-6-5`, which is displayed on a sticky note on the north wall server rack. The longer code means the player must read and retain six digits in order, introducing a meaningful working-memory task, and must navigate to the correct keys on a slightly larger panel. A wrong entry still resets the entire code, which now represents more progress lost than in the prototype.

**Puzzle 4 — Reactor Calibration (entirely new):**

A fourth puzzle was added on the south wall, to the right of the exit door. It is mechanically distinct from all three preceding puzzles. Where the other puzzles involve sequential ordering (breakers), pattern recognition and memory (wires), and digit recall (keypad), the calibration puzzle introduces a two-phase interaction: configure, then confirm.

Four rotary dials, each cycling through digits 0–9 on click, must all be set to the target values `[4, 7, 2, 6]` displayed on a reference screen above the panel. The player must then press the large CONFIRM button to submit. If any dial is wrong, all four reset to zero and the puzzle calls `Fail()`. This submit-gate mechanic — where the player can freely manipulate the state before committing — is meaningfully different from all the other puzzles, which give real-time feedback on every individual action.

The CONFIRM button has a clear visual state: dark and non-emissive when locked or unsettable, bright green-emissive when the puzzle is active and waiting for submission. Dials respond to clicks immediately at all times (the click increments the visible number and plays audio) but only the CONFIRM path is gated on puzzle activation.

**Summary of Evolution:**

| Aspect | Proposal | Prototype | Final Build |
|---|---|---|---|
| Puzzle count | 3 | 3 | **4** |
| P1 breaker count | 3 | 3 | **5** |
| P1 sequence | 1→2→3 (trivial) | 1→2→3 (trivial) | **3→1→4→5→2 (scrambled)** |
| P2 colour pairs | 4 | 4 | **6** |
| P2 failure penalty | Not specified | Clears selection only | **Resets ALL connections** |
| P3 key count | 4 | 4 | **6** |
| P3 code length | 4 digits | 4 digits | **6 digits** |
| P4 mechanic | Not in proposal | Not in prototype | **Dial calibration + CONFIRM gate** |
| World-space text | Not specified | Mirrored (bug) | **Fixed with negative X scale** |
| Array serialization | Not considered | Fragile (truncation bug) | **Explicit builder assignment** |
| Interactable visual states | Not specified | Partial | **Full locked/active/solved material states on all interactables** |
| Wire cleanup on reset | Not specified | Wires orphaned | **Full list-tracked cleanup with Destroy()** |
| Estimated completion time | ~3 min | ~2 min | **~8–12 min** |

---

## 3. What We Learned from Prototyping

### 3.1 Guard Patterns in Behavioural Logic Must Be Thought Through Carefully

The single most recurring source of bugs during this project was incorrect guard conditions in interaction callbacks — either guards that were too strict (blocking interactions that should be allowed), or guards that were missing (allowing interactions that should be blocked). We encountered both problems.

**The dial button null guard mistake:**

When Puzzle 4 was first implemented, the `DialButton.TryPress()` method began with:

```csharp
void TryPress()
{
    if (_puzzle == null) return;   // too strict
    CurrentValue = (CurrentValue + 1) % 10;
    RefreshText();
    _puzzle.OnDialChanged();
}
```

The field `_puzzle` is set only when the calibration puzzle activates: `CalibrationPuzzle.OnActivated()` calls `dial.SetPuzzle(this)` on each dial. Since Puzzle 4 does not activate until Puzzles 1, 2, and 3 are all solved, `_puzzle` remains `null` for the entire early game. The guard above meant that clicking any dial produced absolutely no response — no value change, no sound, nothing. To a player who had not yet solved the earlier puzzles, the calibration panel looked completely broken rather than locked.

The correct design separates two concerns: the dial's own immediate response (increment the number, play a click sound) from the puzzle's knowledge of the dial change. The dial should always respond. The puzzle callback is optional. The fix:

```csharp
void TryPress()
{
    CurrentValue = (CurrentValue + 1) % 10;  // always happens
    RefreshText();
    AudioManager.Instance?.PlayKeyPress();
    _puzzle?.OnDialChanged();   // null-safe, no-op if not activated yet
}
```

The CONFIRM button, by contrast, correctly guards on activation:

```csharp
void TryPress()
{
    if (_puzzle == null || !_puzzle.IsActive) return;   // correct gate
    _puzzle.OnConfirmPressed();
}
```

CONFIRM should truly do nothing when the puzzle is not active — there is no meaningful "always respond" behaviour for a submit button on a locked panel.

**The lesson generalised:** Every interactable must be analysed in terms of what it should do in each puzzle state (Locked, Active, Solved). Some actions (visual/audio feedback) should happen regardless of state. Some actions (submitting answers, triggering state transitions) must be gated. Writing this distinction down explicitly before coding avoids the mistake of applying the wrong guard to the wrong action.

---

### 3.2 FSM Entry Actions Cannot Rely on the Initial State's Entry Callback

This was a subtle architectural assumption that we only discovered through debugging and not through upfront analysis.

The `StateMachine<TState>` class fires a typed `OnTransition` event whenever `TransitionTo(newState)` is called and the new state differs from the current state. `BasePuzzle` subscribes to this event and dispatches to `OnLocked()`, `OnActivated()`, or `OnSolvedInternal()` based on which state was entered.

`GameManager.Start()` calls `Lock()` on Puzzles 2, 3, and 4 in order to ensure they start inaccessible. The assumption was that this would invoke `OnLocked()` on each puzzle, which would call `SetInteractable(false)` on their interactables, which would set their visual appearance to the locked (dark) state.

This assumption was wrong. Every puzzle initialises its FSM to the `Locked` state in its `BasePuzzle` constructor. When `GameManager.Start()` subsequently calls `Lock()`, `TransitionTo(PuzzleState.Locked)` compares the requested state against the current state, finds them equal, and returns `false` without firing any events. `OnLocked()` is never called. The interactables never receive a visual-state-change instruction.

The result was that network buttons, keypad keys, dials, and the CONFIRM button all appeared fully lit and active-looking at the start of the game — because they had no locked visual state set.

The correct pattern is that each interactable must initialise its own locked visual state in `Awake()`, independent of the puzzle FSM:

```csharp
void Awake()
{
    _renderer = GetComponent<Renderer>();
    _mat = new Material(Shader.Find("Standard"));
    _renderer.material = _mat;
    ApplyLocked();   // always starts locked, no FSM needed for this
    // ...
}
```

The `OnLocked()` callback then only matters for transitions from Active back to Locked (which can happen on `Reset()` calls). The initial state is handled purely by `Awake()`.

This reinforces a general principle: FSM entry callbacks fire only on transitions. An object placed into its initial state by construction has not transitioned and will not receive an entry callback. Any setup that must happen in the initial state must be done outside the FSM.

---

### 3.3 Unity MonoBehaviour Field Initialisers Are Not Reliable Sources of Runtime Values

The security code puzzle stopped accepting input after two digits. The code array was declared as:

```csharp
public int[] correctCode = { 2, 4, 1, 3 };
```

In most Play sessions this worked. In some sessions it produced `{ 2, 4, 0, 0 }` at runtime. The puzzle's input validation logic compared the player's key press value to `correctCode[_step]`, and since no key had value `0`, input silently failed at positions 2 and 3.

Unity serializes `MonoBehaviour` fields as part of the scene asset. When you change a field initialiser in C# and Unity recompiles, the previously serialized Inspector value may or may not be overwritten depending on whether Unity treats the field as "new" (overwrite) or "existing" (keep serialized value). For `int[]`, the behaviour is especially fragile: if the array was previously serialized with length 2, and the C# now declares length 4, Unity may retain the old length in some serialization states.

The fix was to remove reliance on the field initialiser entirely and assign the array explicitly from the scene builder:

```csharp
// In EscapeRoomSceneBuilder.cs, after creating SecurityPuzzle component:
p3.correctCode = new int[] { 3, 1, 4, 2, 6, 5 };
```

This assignment happens during scene construction, before any serialization round-trip, and it is the value that Unity uses when entering Play mode.

We later applied this lesson to `CalibrationPuzzle.targetValues` as well:

```csharp
p4.targetValues = new int[] { 4, 7, 2, 6 };
```

The broader lesson: for any gameplay-critical array that must contain specific values, use explicit assignment from the scene builder. Field initialisers are appropriate only for safe default fallbacks that the game can operate correctly with even if they differ from the intended runtime value.

---

### 3.4 World-Space UI Requires Explicit Testing from the Player's Eye Position

We did not anticipate this issue at all. World-space TextMeshPro objects appeared perfectly fine in the Unity Scene view, in all camera angles we used during development. They only appeared mirrored when we entered Play mode and viewed them from the player's perspective standing at the room's origin.

The cause: a TextMeshPro object rotated 180° around the Y axis (so that text on the north wall faces south toward the player) has its local +X axis pointing in the world's −X direction. TextMeshPro renders its glyph stream along the object's local +X axis. With the local +X axis pointing world-leftward, each glyph is placed to the left of the previous one, producing a right-to-left rendering order and a mirrored appearance.

The fix is to negate the object's local X scale:

```csharp
float yRot      = transform.eulerAngles.y;
bool  needsFlip = yRot > 1f && yRot < 359f;
transform.localScale = new Vector3(needsFlip ? -0.4f : 0.4f, 0.4f, 0.4f);
```

A negative X scale mirrors the TMP object about its local YZ plane, which cancels out the coordinate flip introduced by the Y rotation. The threshold `1° < yRot < 359°` was chosen to catch all non-trivial Y rotations while not applying the flip to objects with yRot ≈ 0° or yRot ≈ 360° (which face the default direction and do not need correction).

The lesson is not just about TextMeshPro specifically. It is that any world-space UI system must be tested from the actual camera position during development, not just inspected in editor camera. The editor's free camera does not experience orientation-induced rendering artifacts because it freely adjusts its own position and rotation. The player camera does not have that freedom.

---

### 3.5 Instance Materials Are Non-Negotiable for Per-Object Visual State

During early prototype development, a mistake was made with shared materials. Several interactables used `renderer.sharedMaterial.color = successColor;` to update their appearance on success. Because `.sharedMaterial` returns the original shared asset, modifying it changed the colour of every object in the scene that used that material — flipping one circuit breaker turned all breakers green, because they all shared one material instance.

The fix is universal: every interactable must create its own `Material` instance in `Awake()`:

```csharp
void Awake()
{
    _renderer = GetComponent<Renderer>();
    _mat = new Material(Shader.Find("Standard"));
    _renderer.material = _mat;   // assigns the instance, not the shared asset
}
```

After this, `_mat.color = ...` and `_mat.SetColor("_EmissionColor", ...)` affect only this object's material. The `MaterialHelper` utility class provides static methods (`SetMetallic`, `SetSmooth`, `ApplyEmission`, `ClearEmission`) to ensure consistent parameter names are used across all scripts.

This is a standard Unity best practice that is easy to overlook when prototyping quickly. It became part of our mandatory checklist for every new interactable component.

---

### 3.6 Puzzle Difficulty Requires Both Positive and Negative Reinforcement

The prototype wire puzzle showed that a puzzle with no meaningful failure penalty has no tension and no difficulty. Players in a risk-free environment always choose the fastest path: trial and error without thinking. Adding a reset-all penalty immediately changed how players engaged with the wire puzzle — they stopped clicking randomly and started studying both columns before touching anything.

The opposite problem appeared in the original circuit breaker puzzle where, when a wrong breaker was flipped, the panel silently reset and the warning light flashed briefly. Several test players missed the flash entirely and kept clicking, confused about why the breakers kept reverting. The failure communication was insufficient.

The solution in the final build combined three simultaneous feedback channels:
- `GameEvents.RaisePuzzleFailed()` fires, causing `HUDManager` to display a warning message in large red text for 2 seconds
- `WarningLight.Instance.Flash()` is called, pulsing a red Point Light and flashing the warning light material at 5Hz for 1.5 seconds
- `AudioManager.Instance.PlayFailure()` plays the failure audio clip

All three channels are subscribed independently to `GameEvents.OnPuzzleFailed`. The puzzle script that calls `Fail()` has no knowledge of any of them. This is the event bus pattern working as intended, and the combination of visual, spatial, and audio feedback makes it impossible for a player to miss that something went wrong.

---

## 4. Challenges Encountered

### 4.1 World-Space Text Rendering as a Mirror Image

**Context:** Eleven text labels were placed in world space throughout the scene: the HUD status panel (north wall), the WarningLight label, the sticky note security code on the server rack, exit door sign, circuit breaker sequence label, wire panel instructions, keypad label, and the calibration panel target display.

**Problem:** Every one of these labels appeared as a horizontal mirror image in Play mode. The text was readable from the editor's free camera but was backwards when viewed from the player's starting position at `(0, 0, -2)`.

**Root cause analysis:** Unity's TextMeshPro renders each character glyph sequentially along the mesh's local X axis, left-to-right. When a TMP object is placed on the north wall with a Y rotation of 180° (to face the player looking north), the object's local coordinate system is flipped: local +X now points in the world −X direction. The character sequence still runs in local +X direction, but "local +X" means "leftward in world space," producing a string rendered right-to-left in world space — a mirror image.

The Scene view does not reveal this because the editor camera's orientation adapts; the effect is only visible from a fixed player camera position.

**Fix:** The `WorldText()` helper function was extended to detect non-trivial Y rotations and apply a compensating negative X scale:

```csharp
static GameObject WorldText(string text, Vector3 pos, Quaternion rot, float size = 0.18f)
{
    var go = new GameObject("Label_" + text.Substring(0, Mathf.Min(text.Length, 12)));
    go.transform.SetPositionAndRotation(pos, rot);
    float yRot      = rot.eulerAngles.y;
    bool  needsFlip = yRot > 1f && yRot < 359f;
    go.transform.localScale = new Vector3(needsFlip ? -0.4f : 0.4f, 0.4f, 0.4f);
    var tmp = go.AddComponent<TextMeshPro>();
    tmp.text      = text;
    tmp.fontSize  = size;
    tmp.alignment = TextAlignmentOptions.Center;
    return go;
}
```

A negative X scale mirrors the TMP mesh in world space, counteracting the flip that the Y rotation introduced. The threshold `1° < yRot < 359°` avoids applying the flip to objects with near-zero Y rotation that do not need it.

**Time cost:** Approximately 3 hours of investigation and testing across multiple approaches (trying `flipHorizontal`, modifying RectTransform anchors, adjusting camera projection) before the negative scale solution was found.

---

### 4.2 FSM Callbacks Not Firing on Initial State at Startup

**Context:** `GameManager.Start()` calls `Lock()`, `Lock()`, `Lock()` on Puzzles 2, 3, and 4 before calling `powerGridPuzzle.Activate()`. The intent was to ensure all non-initial puzzles were in the locked visual state at game start.

**Problem:** After building the scene and pressing Play, network buttons glowed amber, keypad keys glowed green, dials glowed orange, and the CONFIRM button glowed bright green — all showing the "active" visual state even though the game had just started and only P1 should be interactive.

**Root cause analysis:** `BasePuzzle` initialises its `StateMachine<PuzzleState>` with `PuzzleState.Locked` as the starting state in `Awake()`. When `GameManager.Start()` calls `Lock()` (which calls `_fsm.TransitionTo(PuzzleState.Locked)`), the FSM compares the requested state to the current state, finds they are equal (`Locked == Locked`), and returns `false` without firing the `OnTransition` event. `BasePuzzle.OnLocked()` is never called, so interactables never receive `SetInteractable(false)`.

**Fix:** Each interactable class calls `ApplyLocked()` in its own `Awake()`, establishing the locked visual state independently of the puzzle FSM:

```csharp
// CircuitBreaker.cs
void Awake()
{
    _renderer = GetComponent<Renderer>();
    _mat = new Material(Shader.Find("Standard"));
    _renderer.material = _mat;
    ApplyLocked();   // visual state set here, not via FSM callback
    // ... XRI wiring ...
}
```

The FSM's `OnLocked()` callback then serves only for transitions from Active back to Locked (i.e., on reset), which is the only case where the FSM actually fires a Locked transition event. The initial state is handled outside the FSM entirely.

This required updating six interactable scripts: `CircuitBreaker`, `NetworkButton`, `KeypadKey`, `WireSocket`, `DialButton`, and `ConfirmButton`.

---

### 4.3 Security Code Array Serialization Truncation

**Context:** `SecurityPuzzle.correctCode` is declared as `public int[] correctCode = { 2, 4, 1, 3 };`. The puzzle's `OnKeyPressed()` method compares each key press digit against `correctCode[_step]`.

**Problem:** During internal testing, the security puzzle consistently accepted the first two correct key presses and then stopped responding to any further input. The third and fourth keys produced no response regardless of which key was pressed.

**Root cause analysis:** When `_step == 2` (third digit), `correctCode[2]` was evaluating to `0` instead of `1`. No keypad key had value `0` (keys are labelled 1–4), so no press could ever satisfy `key.Value == correctCode[_step]`. Input silently blocked at position 2 and `_step` never advanced.

The `int[]` field initialiser `{ 2, 4, 1, 3 }` was being serialized and deserialized with only two elements retained in some Unity serialization states. This is a known edge case in Unity serialization where an `int[]` field that was previously serialized at one length may retain the old array length through a serialization round-trip if Unity's serialization system does not recognise the field as "changed" requiring re-serialization.

**Fix:** Removed reliance on the field initialiser. The scene builder assigns the array explicitly after component attachment:

```csharp
// EscapeRoomSceneBuilder.cs
var p3 = secGo.AddComponent<SecurityPuzzle>();
p3.correctCode = new int[] { 3, 1, 4, 2, 6, 5 };   // explicit assignment, not field initialiser
gm.securityPuzzle = p3;
```

This runs in the editor's in-memory scene state and is not subject to the serialization round-trip ambiguity. The same pattern was applied to `CalibrationPuzzle.targetValues`.

---

### 4.4 Puzzle 4 Dials Completely Unresponsive to Click

**Context:** The Reactor Calibration panel (Puzzle 4) was added after Puzzles 1–3 were complete. The four `DialButton` components were attached to cube primitives, positioned on the panel, and wired with XR Simple Interactable components. The `ConfirmButton` component was placed and wired similarly.

**Problem:** Clicking any dial produced no response whatsoever — no value change, no sound, no visual change. The CONFIRM button was similarly inert. This persisted both in desktop mouse-click mode and in XR controller mode.

**Root cause 1 — Hard null guard blocking all dial response:**
`DialButton.TryPress()` began with `if (_puzzle == null) return;`. The `_puzzle` field is set only in `CalibrationPuzzle.OnActivated()` → `dial.SetPuzzle(this)`, which only occurs after P1, P2, and P3 are solved. Since no test session at this point had solved all three preceding puzzles just to test the P4 dials, `_puzzle` was always `null` during testing, and the guard silently blocked all interaction.

**Root cause 2 — No visual state feedback:**
`DialButton` and `ConfirmButton` were implemented without instance material management or locked/active visual states. Both looked identical before and after puzzle activation. A player clicking an unresponsive button with no locked visual state has no way to know whether the button is "locked" or "broken."

**Fix — Dial button rewrite:**

```csharp
void TryPress()
{
    // Always increment — immediate feedback regardless of puzzle state
    CurrentValue = (CurrentValue + 1) % 10;
    RefreshText();
    AudioManager.Instance?.PlayKeyPress();
    _puzzle?.OnDialChanged();   // no-op if puzzle not yet activated
}
```

Both `DialButton` and `ConfirmButton` were rewritten to match the full pattern used by all other interactables: `[RequireComponent(typeof(Renderer))]`, instance material creation in `Awake()`, `ApplyLocked()` called in `Awake()`, and `ApplyActive()` called in `SetPuzzle()`. The CONFIRM button changes from dark navy (locked) to bright green emissive (active) when the calibration puzzle activates, providing clear visual communication of the state transition.

**Time cost:** Approximately 2 hours, including the initial XRI debugging (verifying `selectEntered` was wired, checking collider presence, checking layer masks) before the null guard was identified as the root cause.

---

### 4.5 Dynamically Spawned Wire GameObjects Not Destroyed on Reset

**Context:** The wire puzzle creates a cylinder `GameObject` each time a correct socket pair is connected, visually representing the wire connection. The `SpawnWire()` helper was originally a `static void` method that created and positioned the cylinder but returned nothing.

**Problem:** When the "reset all connections on wrong match" feature was added, calling `s.ResetSocket()` on all sockets and setting `_connected = 0` did reset the socket interaction state and material appearance, but the spawned wire cylinders remained in the scene as floating orphaned objects. After a reset, the scene showed disconnected sockets with visible wires still connecting them, which was logically inconsistent and visually confusing.

**Root cause:** There was no reference to the spawned wire GameObjects stored anywhere that the puzzle could access for cleanup. `SpawnWire()` created the object and the local stack frame went out of scope. Unity retained the object in the scene hierarchy (as all instantiated objects do) but nothing held a reference to allow `Object.Destroy()` to be called.

**Fix — Two structural changes required:**

First, `WireSocket` needed a public `ResetSocket()` method. This required converting the `IsConnected` auto-property to a backing field so the reset method could assign it:

```csharp
// Before:
public bool IsConnected { get; private set; }   // no external reset possible

// After:
private bool _isConnected;
public bool IsConnected => _isConnected;         // read-only from outside

public void ResetSocket()
{
    _isConnected = false;
    if (_xri != null) _xri.enabled = true;
    ApplyIdle();
}
```

Second, `WirePuzzle` needed to track all spawned wire objects. `SpawnWire()` was changed from `static void` to `static GameObject`, and the puzzle stored spawned wires in a list:

```csharp
private readonly List<GameObject> _spawnedWires = new List<GameObject>();

// In the correct-match branch:
_spawnedWires.Add(SpawnWire(_pending, clicked));

// In ResetAllConnections():
foreach (var w in _spawnedWires) Object.Destroy(w);
_spawnedWires.Clear();
```

**Lesson:** Any system that dynamically creates `GameObject`s at runtime must also plan for their destruction. `static void` factory methods that create objects and return nothing make cleanup architecturally impossible from the caller. Always return created objects or register them with a tracked collection.

---

### 4.6 Colour Comparison Rejecting Valid Wire Matches

**Context:** Wire sockets are assigned colours from `new Color(r, g, b)` literals in the scene builder. Matching between a left socket and right socket is validated by `ColorsMatch()`.

**Problem:** During testing, one specific colour pair refused to match. Clicking the left socket of the "orange" pair and then the right socket of the "orange" pair produced the failure tone and a reset, as if they were different colours.

**Root cause:** The scene builder had a copy-paste error where two objects were given the same GameObject name. When the socket configuration loop assigned colours using `GameObject.Find()`, the find returned the first matching name in the hierarchy, causing one socket to receive the wrong colour assignment while still displaying the correct colour material (the material color was assigned separately by name index). The logical colour property and the visual colour were out of sync.

**Investigation:** We initially suspected floating-point precision issues in `ColorsMatch()`:

```csharp
static bool ColorsMatch(Color a, Color b)
    => Mathf.Abs(a.r - b.r) < 0.06f &&
       Mathf.Abs(a.g - b.g) < 0.06f &&
       Mathf.Abs(a.b - b.b) < 0.06f;
```

The tolerance of 0.06 is more than adequate for the six predefined colours (red, blue, green, yellow, orange, cyan), which differ by at least 0.25 on at least one channel. The issue was not floating-point comparison.

**Fix:** All socket GameObjects were given globally unique names. The builder was refactored to assign colours by index from a fixed array rather than by name lookup:

```csharp
Color[] palette = { Color.red, Color.blue, Color.green, Color.yellow,
                    new Color(1f,0.5f,0f), new Color(0f,1f,1f) };  // orange, cyan
```

Left socket `i` and right socket `i` receive `palette[i]` unconditionally, with no name-based lookup.

**Lesson:** When debugging comparison failures, verify the data first (use the Inspector in Play mode to check actual field values) before assuming the comparison logic is wrong. The comparison logic was fine; the data assignment was wrong. This is a common debugging anti-pattern — blaming the checker when the data it is checking is incorrect.

---

## 5. Final Architecture Summary

### 5.1 Core Design Patterns

Three design patterns were applied consistently across every component in the project. Their consistent application is what made the codebase refactorable throughout development without breaking unrelated systems.

**Pattern 1 — Generic FSM (`StateMachine<TState>`):**
A single reusable class parameterised on any enum type. Calling `TransitionTo(newState)` validates the transition (no re-entry), updates the current state, and fires a typed `Action<TState, TState>` delegate with old and new state. `BasePuzzle` subscribes to this delegate and dispatches to `OnLocked()`, `OnActivated()`, or `OnSolvedInternal()` based on the new state. All four puzzle classes inherit from `BasePuzzle` and override only the state-specific hooks they need. The FSM itself has no Unity dependencies and can be unit tested independently.

**Pattern 2 — Static Event Bus (`GameEvents`):**
All cross-system communication uses static C# events with typed arguments. `GameEvents.OnPuzzleSolved` carries the puzzle index; `GameEvents.OnPuzzleFailed` carries the puzzle index; `GameEvents.OnGameWon` carries no argument. Puzzle scripts call `GameEvents.RaisePuzzleSolved(PuzzleIndex)` and have zero knowledge of which other systems will respond. `HUDManager`, `AudioManager`, `WarningLight`, `GameSession`, `HintSystem`, `LightingManager`, and `ProgressHUD` each subscribe to whichever events they care about and update their own state. Adding a new feedback system requires zero changes to any puzzle script.

**Pattern 3 — Instance Material Per Interactable:**
Every interactive object creates its own `Material` instance in `Awake()` via `new Material(Shader.Find("Standard"))` and assigns it to `renderer.material`. All subsequent runtime colour and emission changes operate on this instance, preventing cross-object contamination. The `MaterialHelper` static class provides consistent helpers (`SetMetallic`, `SetSmooth`, `ApplyEmission`, `ClearEmission`) with standardised `_EmissionColor` keyword handling.

### 5.2 Complete Script Inventory

```
Assets/Scripts/
  Core/
    StateMachine.cs         Generic FSM, no Unity dependencies
    GameEvents.cs           Static event bus — all game-wide events
    GameManager.cs          4-puzzle sequential chain orchestration
    GameSession.cs          Elapsed time + per-puzzle fail counter, prints report on win
    AudioManager.cs         Singleton; subscribes to GameEvents; plays AudioClips
    LightingManager.cs      Fades room Point Lights from dim to full when P1 solved
    HintSystem.cs           Tracks consecutive failures; shows contextual hints after 3
    MaterialHelper.cs       Static Material factory helpers and presets

  Puzzles/
    BasePuzzle.cs           Abstract MonoBehaviour; FSM wrapper; raises GameEvents
    PowerGridPuzzle.cs      P1 — 5-breaker sequence (3→1→4→5→2)
    WirePuzzle.cs           P2 — 6-colour socket matching; reset-all on wrong match
    SecurityPuzzle.cs       P3 — 6-digit code entry (3-1-4-2-6-5)
    CalibrationPuzzle.cs    P4 — 4-dial target [4,7,2,6] with CONFIRM gate

  Interactables/
    CircuitBreaker.cs       XRI + OnMouseDown; flip animation; locked/on visual states
    WireSocket.cs           XRI + OnMouseDown; Idle/Selected/Connected material states
    NetworkButton.cs        XRI + OnMouseDown; idle/pressed visual states
    KeypadKey.cs            XRI + OnMouseDown; locked/active material states
    DialButton.cs           XRI + OnMouseDown; always-increments; locked/active states
    ConfirmButton.cs        XRI + OnMouseDown; locked (dark) / active (green) states
    ExitDoor.cs             Slides upward on Unlock(); frame turns green

  Feedback/
    HUDManager.cs           World-space TMP messages; puzzle labels; success/fail text
    WarningLight.cs         Material emission flash + Point Light pulse on failure

  UI/
    ProgressHUD.cs          4-puzzle live status panel + elapsed time display

  Editor/
    EscapeRoomSceneBuilder.cs   EscapeRoom → Build Scene menu; entire scene from code
```

### 5.3 Puzzle Chain

```
Play pressed
     │
     ▼
 ┌─────────────────────────────────────────────────────────────┐
 │  P1  POWER GRID                                (Active)     │
 │  Five circuit breakers — flip in order: 3 → 1 → 4 → 5 → 2 │
 │  Wrong order: all 5 breakers reset + warning flash          │
 └────────────────────────┬────────────────────────────────────┘
                          │ Solved (GameEvents.OnPuzzleSolved(1))
                          ▼
 ┌─────────────────────────────────────────────────────────────┐
 │  P2  WIRE PANEL                                (Unlocked)   │
 │  Six colour pairs — connect Left → Right socket by colour   │
 │  Wrong match: ALL connections destroyed + warning flash     │
 └────────────────────────┬────────────────────────────────────┘
                          │ Solved (GameEvents.OnPuzzleSolved(2))
                          ▼
 ┌─────────────────────────────────────────────────────────────┐
 │  P3  SECURITY KEYPAD                           (Unlocked)   │
 │  Six-digit code on sticky note: 3 → 1 → 4 → 2 → 6 → 5     │
 │  Wrong key: code entry resets + warning flash               │
 └────────────────────────┬────────────────────────────────────┘
                          │ Solved (GameEvents.OnPuzzleSolved(3))
                          ▼
 ┌─────────────────────────────────────────────────────────────┐
 │  P4  REACTOR CALIBRATION                       (Unlocked)   │
 │  Set four dials to [4, 7, 2, 6], press CONFIRM             │
 │  Wrong submission: all dials reset to 0 + warning flash     │
 └────────────────────────┬────────────────────────────────────┘
                          │ Solved (GameEvents.OnPuzzleSolved(4))
                          ▼
              EXIT DOOR SLIDES OPEN
              Victory message displayed
              GameSession prints report:
                  Elapsed time, fails per puzzle, total fails
```

---

## 6. Future Improvements

The current build is a fully functional and playable VR escape room, but there are several directions we would pursue if given more development time. These ideas came directly from playtesting observations, architectural limitations we identified during development, and features we scoped out to keep the project deliverable on time.

### 6.1 Randomised Puzzle Solutions Each Session

Currently the correct sequences and codes are hardcoded: breaker order is always 3→1→4→5→2, the security code is always 3-1-4-2-6-5, and the calibration target is always 4-7-2-6. This means a player who has solved the room once can complete it in under a minute on their second attempt from memory. A meaningful improvement would be to randomise the solutions each time the scene loads — pick a random permutation of the breaker sequence, generate a random code, and pick random dial targets — and update the in-world clue objects (rack label, sticky note, reference display) to match. The architecture already supports this: the scene builder assigns these values explicitly, so moving those assignments to a runtime `GameManager.Awake()` call with `Random.Range` would not require changes to any puzzle logic. The clue objects would need to expose a `SetText()` interface so the manager could update them at start, which is a small addition.

### 6.2 Hand Presence and Physical Interaction

The current interaction model uses Unity's XR Simple Interactable `selectEntered` event, which fires when a controller ray-cast selects an object. This works correctly but does not feel physical — the player points a laser beam at a switch rather than reaching out and touching it. We would replace this with XR Direct Interactable components and add animated hand models using Unity's Hand Interaction Demo as a base. Circuit breakers in particular would benefit from a physical flip animation driven by the controller's hand position, rather than a teleported snap. The wire puzzle would be improved enormously with true grab-and-stretch interaction — picking up a wire end with one hand and physically plugging it into a socket — instead of the current two-click selection model.

### 6.3 A Narrative Layer and Ambient Atmosphere

The room currently has no story beyond the instruction labels on the walls. Adding a narrative layer would significantly increase immersion. We would add a voice-over system: an AI operations controller who speaks at game start ("Technician, reactor coolant failure in progress — restore power immediately"), reacts to each puzzle completion ("Network link re-established — good work"), and gives voice hints after repeated failures. The `HintSystem` already counts failures and fires after three; replacing the text hint with a spatial audio voice line would make the hint feel diegetic rather than like a game UI element. We would also add looping ambient audio — cooling fans, distant alarms, electrical hum — and a countdown timer displayed on a large wall-mounted screen that creates a sense of urgency even when the player is not actively failing.

### 6.4 Non-Linear Puzzle Paths

The current design is strictly linear: P1 must be solved before P2, P2 before P3, P3 before P4. A more interesting design would allow the player to gather clues for multiple puzzles simultaneously and solve some in parallel. For example, the security keypad code could be visible on the sticky note from the start of the game, so a player who happens to read it early can attempt P3 once P2 is complete — rewarding exploration. A more ambitious version would have two independent puzzle branches that both feed into a final shared puzzle, requiring two players in co-op to progress efficiently. The `GameManager`'s switch-based chain would need to be replaced with a dependency graph — a small data structure mapping each puzzle to its prerequisites — but `BasePuzzle` and the `GameEvents` bus would require no changes.

### 6.5 Persistent Leaderboard and Replay Value

`GameSession` already records elapsed time and per-puzzle fail counts and prints them to the console on win. We would extend this into a persistent leaderboard saved to disk (JSON file via `System.IO`) and displayed on a results screen after the exit door opens. The screen would show the current run's time and fail counts alongside the best previous run, creating a personal best challenge. For a multiplayer deployment, this could connect to a simple REST backend to store scores across players, enabling competitive speedrunning of the escape room — a realistic use case for a corporate training simulation built on the same architecture.

### 6.6 More Puzzle Variety

All four current puzzles are variations on the same core mechanic: perform actions in the correct order. Circuit breakers require a specific flip sequence; wires require correct colour matching (an ordered set of pair associations); the keypad requires a digit sequence; the dials require hitting target values. A future version would add mechanically distinct puzzle types:

- **Logic gate panel** — a grid of AND/OR/NOT gates with switches controlling inputs; the player must configure the inputs to produce a target output pattern on indicator lights. This would be the first puzzle that requires deductive reasoning rather than clue-lookup.
- **Frequency tuner** — a radio dial the player must tune to a specific frequency by listening to audio feedback (signal strength increases as they approach the correct value). This introduces an audio-spatial mechanic absent from the current build.
- **Physical lock combination** — a rotary combination lock the player physically spins with their controller, requiring fine motor control and memory of a three-number sequence found earlier in the room.

These additions would ensure that each puzzle tests a different cognitive and physical skill, making the experience feel more varied and the playtime more replayable.

### 6.7 Accessibility Options

The current build has no accessibility features. We would add three in a future version. First, a colour-blind mode for the wire puzzle that replaces colour matching with shape matching (each socket pair has a matching symbol in addition to colour), ensuring the puzzle is solvable by players with any form of colour vision deficiency. Second, a seated mode that repositions all interactive panels within comfortable reach of a seated player and disables any mechanics requiring the player to physically move around the room. Third, adjustable text size for all world-space labels — the current 18cm font at 1–2m reading distance is comfortable for most players but may be too small for players with reduced visual acuity.

---

## 7. Conclusion


This project set out to build a playable, academically rigorous VR escape room that demonstrated FSM architecture, event-driven design, sequential puzzle gating, and immersive environmental feedback. All of those goals were met in the final build.

What the project demonstrated beyond the original specification was how much design evolution is necessary between proposal and final product. The initial puzzle set, though architecturally correct, was simply not engaging — three puzzles that a patient player could solve by trial and error in two minutes is not a meaningful experience. The prototype's value was in proving the architecture, which it did successfully. Its limitation was in proving the design, which it did by revealing that the original puzzle specifications were insufficient.

The most important technical lessons from this project all came from the intersection of Unity's internal systems (serialization, FSM lifecycle, TMP coordinate space) and the specific requirements of XR interaction design. These are the lessons that no amount of specification-driven design can anticipate in the abstract — they only reveal themselves through building and testing:

- FSM entry callbacks do not fire for the initial state. Initial visual state must be set in `Awake()`.
- Field initialisers on MonoBehaviours are serialized defaults, not runtime constants. Critical values must be explicitly assigned by the scene builder.
- World-space UI must be tested from the player's eye position, not the editor camera.
- Interactive objects that will be locked for extended periods must communicate their locked state visually. An unresponsive button looks broken, not locked.
- Dynamic GameObjects require tracked references for cleanup. Static factory methods that return nothing make cleanup impossible.

The final project — four puzzles, full FSM architecture, event-driven feedback, adaptive hints, session statistics, dual VR/desktop input, and an entirely code-generated scene — represents a complete realisation of the original proposal's architectural vision, improved by every lesson the prototyping process taught us.

---

*Report prepared by Team 4 — Sai Vineesh Chennamsetti (2019112010), Panem Chaitanya Kumar (2025204023) — Engineering Virtual Reality Systems, Spring 2026.*
