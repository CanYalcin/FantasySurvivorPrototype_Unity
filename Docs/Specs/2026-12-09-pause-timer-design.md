# Pause and Run Timer — Design

**Status:** Approved (2026-12-09)
**Date:** 2026-12-09
**Branch:** `feature/pause-timer`
**Phase:** Phase 2 (combat core), the last of its two remaining slices. `TECHNICAL_DESIGN.md` Section 16.
**Rules:** `GAME_DESIGN_OVERVIEW.md` Pause menu and abandoning a run, Back action, Gameplay HUD; `PROTOTYPE_SCOPE.md` Section 5.15; `TECHNICAL_DESIGN.md` Sections 6 (Pause model), 7.1, 7.9, 11 and 17.

## 1. Intent

The run cannot be paused yet, and leaving the app keeps the simulation exposed. This slice adds the agreed pause model:
- manual pause through a pause button and the back action;
- automatic pause when the app loses focus or goes to the background;
- a minimal pause screen with Resume;
- the run timer on the HUD.

It completes phase 2: the phase validation is "plays on the device; pause and resume".

## 2. Decisions made with the user (2026-12-09)

- **Focus loss pauses (option A).** Losing focus without going to the background is treated like going to the background: the game pauses, and the pause menu is open on return. This covers the notification shade, system dialogs, the app switcher and the screen lock.
  - This resolves the [Open] item in `TECHNICAL_DESIGN.md` Section 6.
  - Focus and pause events are logged on the device in this slice to confirm the behaviour on the Redmi Note 8 Pro.
- **Run timer: a countdown to the stage boss.** It sits centred below the XP bar, shows `mm:ss`, and updates once per second. It counts down from the stage's boss time (15:00 in the prototype) to 00:00, the moment the stage boss spawns.
  - At 00:00 it **turns red and stays at 00:00**; it does not count on. This marks that the dangerous event has begun.
  - The run itself continues as agreed: spawning goes on, and victory still requires defeating every spawned boss.
- **Stage duration is per stage.** The prototype uses 15:00. The full game may give different stages different durations, so the value lives in a stage asset from now on rather than in code.
- **XP keeps flowing after 00:00**, as already agreed: once the stage boss spawns, only the Gold from ordinary enemies stops (phase 4). Levels gained during the boss fight remain a strategic resource.
- **Pause button: top left, below the XP bar** (my call after research, which the user asked for).
  - Neither top corner is a standard; the choice depends on what else occupies the corner. The bottom corners belong to the thumbs.
  - The top right already holds the level number and, in Dev builds, the developer overlay. The top left has been free since the health bar moved above the player.
- **Visuals during pause.** The follow-up row "Swing visual timed with `Time.time`" is verified in this slice and then closed. `Time.time` stops while `Time.timeScale` is 0, so the swing fan and the hit tint freeze and finish after resuming.

## 3. Goals

1. A pause-reason set with the agreed reasons (`PauseMenu`, `LevelUp`, `AppBackground`). While any reason is active, `Time.timeScale` is 0 and the gameplay tick does not run.
2. **Manual pause:**
   - The pause button and the back action open the pause screen.
   - Resume, or the back action on the pause screen, closes it.
3. **Automatic pause:** on background or focus loss during `Playing`, the game pauses. On return, the pause screen is open before the background reason is removed, so no gameplay frame runs unpaused.
4. The HUD shows the run timer.

## 4. Non-goals

- Settings and Abandon Run on the pause screen (phases 6 and 4), the level-up interface (phase 3), and the Results screen (phase 4).
  - The `LevelUp` reason exists, but nothing adds it yet.
- The full `BackRouter` for every screen (phase 5). This slice handles the back action only during gameplay and on the pause screen.
- Saving on background: there is no save data yet (phase 4).
- Localization: the pause screen's English text ("Paused", "Resume") becomes a text key in phase 3.

## 5. Anti-goals

- A gameplay frame that runs while a pause reason is active, or right after returning from the background before the pause screen opens.
- A pause that cannot be undone: a reason left active with no way to clear it.
- The pause button starting the joystick, or the joystick blocking the pause button.
- Pausing after the run has ended. The defeat overlay stays as it is.

## 6. Approaches

There is one sensible way: the pause model `TECHNICAL_DESIGN.md` Section 6 already agrees. A plain C# `PauseController` holds the reason set; `StageRoot` applies it to `Time.timeScale` and gates the tick.

| Rejected alternative | Why |
|---|---|
| A single `IsPaused` flag | Background and level-up overlap, which is why the reason set was agreed. |
| `Time.timeScale` alone, while still ticking | The tick takes `deltaTime`, but the run timer and future systems would still advance on unscaled paths. Gating the tick is explicit and testable. |

## 7. Design

### 7.1 Pause controller (test-first)

`PauseController` (Runtime, plain C#) holds the active reasons.

**API:**
- `Add(PauseReason)`, `Remove(PauseReason)`, `Has(PauseReason)`;
- `IsPaused`, true while any reason is active;
- `event Action<bool> PausedChanged`, raised only when `IsPaused` changes.

**Flows** (methods, so the rules are testable without Unity's application callbacks):
- **`EnterBackground()`:** adds `AppBackground` and remembers to show the pause menu on return. Repeated calls (focus loss followed by background) behave as one.
- **`ReturnFromBackground()`:**
  - If the menu is to be shown and `LevelUp` is not active, it adds `PauseMenu` first.
  - It then removes `AppBackground`.
  - Repeated calls are harmless.
- **`HandleBack()`:**
  - `LevelUp` active: nothing happens (the back action has no effect on the level-up interface).
  - `PauseMenu` active: removes it (resume).
  - Otherwise, including when only `AppBackground` is active (rare): adds `PauseMenu` (my call, from the design review).
  - Returns whether it handled the action.

`StageRoot` owns the controller for the run.

### 7.2 Applying the pause

- **`StageRoot`:**
  - Subscribes to `PausedChanged` and sets `Time.timeScale` to 0 or 1.
  - Ticks the run only while not paused.
  - Restores `Time.timeScale = 1` when it is destroyed, so a scene reload never inherits a paused time scale.
- **Application callbacks** (`OnApplicationPause(true)` and `OnApplicationFocus(false)`):
  - On losing focus or going to the background: call `EnterBackground()`, only while the run is `Playing`.
  - On regaining focus or returning: call `ReturnFromBackground()`.
  - Each callback is logged in Editor and Dev builds (`UNITY_EDITOR || GAME_DEVTOOLS`) for the device check.
- **After the run ends:** no pause reason is added. The pause button hides, and the back action does nothing (the Results screen arrives in phase 4).

### 7.3 Back action

- The Android back action arrives through the Input System as the Escape key. While the run is `Playing`, `StageRoot` reads it once per frame and calls `PauseController.HandleBack()`.
- The read runs even while paused, because input is not gameplay. The Input System processes events in the frame update regardless of `Time.timeScale`; the plan confirms the project's update mode.

### 7.4 Pause screen and button

- **Pause button:**
  - In the HUD's safe-area root, top left, just below the XP bar.
  - At least 48 dp, with a simple "II" glyph.
  - Visible only while the run is `Playing` and the game is not paused.
  - A touch that starts on it never starts the joystick (`TECHNICAL_DESIGN.md` Section 7.1).
- **Pause screen:**
  - A full-screen dim overlay with a "Paused" title and a Resume button (at least 48 dp), inside the safe area.
  - Shown while `PauseMenu` is active. Resume calls `Remove(PauseMenu)`.
  - It blocks touches to the gameplay and the joystick beneath it.
  - Buttons use the uGUI `Button` component, which works at `Time.timeScale` 0. Any UI animation uses unscaled time.

### 7.5 Run timer

- **`StageDefinition`** (Core ScriptableObject, new): holds `BossTime`, the seconds from run start until the stage boss spawns; the prototype stage asset uses 900 (15:00). `StageRoot` references the stage asset. Phase 4 adds the spawn schedule, boss data and play-area size to this definition (`TECHNICAL_DESIGN.md` Sections 7.5 and 8).
- **`RunTimer`** (HUD component):
  - Shows the time remaining until the boss, `BossTime − RunSession.RunTime`, as `mm:ss`, rounded up to the whole second: it reads 15:00 at the start and 00:01 in the last second.
  - At or past the boss time it shows `00:00` in red and stays there.
  - Centred below the XP bar.
  - Its text changes once per second: it checks the whole second each frame and calls the allocation-free TextMeshPro `SetText` only when the second changes.
  - Because the tick stops, it stops during pause.
- **Formatting** is a pure function covered by tests.

### 7.6 Documentation

- **`TECHNICAL_DESIGN.md`:**
  - Section 6: focus loss pauses like going to the background (resolving the [Open] item).
  - Section 7.9: timer and pause button placement; the timer counts down to the stage boss and stays red at 00:00.
  - Section 8: `StageDefinition` exists, starting with `BossTime`.
  - Section 17: close the visuals-during-pause row after the check.
  - Add this slice's rulings and deferred findings.
- **`GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`:**
  - Focus loss pauses like going to the background.
  - The timer and pause button placement.
  - The run timer counts down to the stage boss and stays red at 00:00; stage boss time is per stage (15:00 in the prototype).

## 8. Testing and verification

**EditMode tests, written first:**

**`PauseController`:**
- not paused initially;
- adding a reason pauses, removing the last reason resumes;
- two reasons: removing one keeps it paused;
- adding the same reason twice and removing it once resumes;
- `PausedChanged` is raised only on transitions.

**Background flow:**
- `EnterBackground` pauses.
- `ReturnFromBackground` leaves the game paused with `PauseMenu` active and `AppBackground` gone.
- With `LevelUp` active, the return does not add `PauseMenu` and keeps the game paused.
- Repeated enter and return calls behave as one.
- A return without an enter does nothing.

**Back action:**
- Back while not paused opens `PauseMenu`.
- Back on the pause menu resumes.
- Back during `LevelUp` does nothing.
- Back while only `AppBackground` is active opens `PauseMenu`.

**Timer countdown** (boss time 900 s):
- run time 0 → `15:00`
- run time 0.5 → `15:00` (rounded up)
- run time 899.5 → `00:01`
- run time 900 → `00:00`, flagged as expired (red)
- run time 950 → `00:00`, expired
- a boss time above an hour formats as minutes, for example 3665 s remaining → `61:05`

**Completion:** all EditMode tests pass, the compile is clean, and the Unity Console is clean.

**A. Unity Editor manual tests:**
- The pause button opens the pause screen and the game freezes: enemies, pickups, timer, a swing fan and a hit tint mid-way.
- With the stage asset's boss time lowered (for example to 20 s), the timer reaches 00:00, turns red and stays there.
- Resume continues exactly where the game stopped.
- Escape behaves like the back action.
- The pause button sits top left below the XP bar and the timer centred below it, in both orientations.
- After defeat, the pause button is hidden.
- In the Editor, switching to another window during Play mode also counts as focus loss, so the pause screen opens. This is expected and matches the device (my call, from the design review).
- The developer overlay is drawn with IMGUI, so it stays usable while paused; anything pressed there takes effect on the first tick after Resume. Accepted for Dev builds.

**B. Android device test (needed):**
- The back button pauses and resumes.
- Pulling the notification shade, opening the app switcher, locking the screen and switching apps all pause the game; the pause screen is open on return.
- The logged focus and pause callbacks match (adb logcat).

## 9. Left to the builder

- Exact file names within the existing layout, and the enum's location.
- The pause button glyph and the pause screen's visual styling, within "dim overlay, title, 48 dp Resume button, safe area".
- How `StageRoot` hides the pause button: an event from the controller, or polling in `LateUpdate` with a change check.
- Whether the timer reads `RunSession.RunTime` directly in `LateUpdate` or receives it.
