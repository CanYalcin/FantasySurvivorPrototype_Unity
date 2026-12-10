# Pause and Run Timer Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (the project default, CLAUDE.md) to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Manual and automatic pause on the agreed pause-reason model, a minimal pause screen, and a countdown run timer to the stage boss.

**Architecture:** `PauseController` (Runtime, plain C#) holds the reason set and the background/back flows; `StageRoot` applies it to `Time.timeScale`, gates the tick, forwards application focus/pause callbacks and the back key. Small HUD components (`PauseButton`, `PauseScreen`, `RunTimer`) listen to it. The boss time comes from a new `StageDefinition` asset.

**Tech Stack:** Unity 6000.3.11f1, C#, uGUI + TextMeshPro, Input System, NUnit EditMode tests, Unity CLI.

**Spec:** `Docs/Specs/2026-12-09-pause-timer-design.md`

## Global Constraints

- Branch `feature/pause-timer`; focused commits; explicit staging with `.meta` files; no AI attribution lines.
- Core ← Runtime ← DevTools; Runtime never references DevTools. Device logging uses `#if UNITY_EDITOR || GAME_DEVTOOLS`.
- Pause reasons exactly `PauseMenu`, `LevelUp`, `AppBackground`. While any is active: `Time.timeScale` 0 and no `RunSession.Tick`. `StageRoot.OnDestroy` restores `Time.timeScale = 1`.
- Focus loss is treated like going to the background. Nothing pauses after the run has ended; the pause button hides then.
- Timer: countdown from `StageDefinition.BossTime` (prototype 900 s), `mm:ss`, rounded up to the whole second; at or past the boss time `00:00` in red, staying there. Centred below the XP bar. Text changes at most once per second via TextMeshPro `SetText`.
- Pause button top left below the XP bar, ≥ 48 dp, "II" glyph. Pause screen: dim overlay, "Paused" title, Resume button ≥ 48 dp, inside the safe area, blocking touches beneath.
- The project uses the Input System's default update mode (no settings asset override), so the Escape/back key is read in the frame update while `Time.timeScale` is 0.
- Commands from the project root: `unity recompile`; `unity command test run --mode editor [--filter <single partial name>] --timeout 300`; `unity command console status` (`consoleErrors: 0`). Check the open scene is not dirty before test runs. Scene edits through the running Editor, targeted saves.

## Review Focus

1. Returning from the background must never run an unpaused gameplay frame: the pause menu reason is added before the background reason is removed. Pinned in Task 1 (`ReturnOpensTheMenuBeforeClearingBackground`, checking `PausedChanged` never reports `false`).
2. A scene reload (developer Restart) while paused must not leave `Time.timeScale` at 0. Pinned in Task 3 by `StageRoot.OnDestroy` and its manual check.
3. Focus loss followed by background (both callbacks fire) must behave as one: one return opens the menu, and nothing stays stuck paused. Pinned in Task 1 (`RepeatedEnterAndReturnBehaveAsOne`).
4. The back key on the pause screen resumes, and the pause screen also opens when the pause reason is added while the game is already paused (`AppBackground`). Pinned in Task 1 (`ChangedIsRaisedForEveryReasonChange`) and Task 3 (`PauseScreenFollowsThePauseMenuReason`).
5. The timer reads 15:00 at the very start and 00:01 in the last second, never a negative value. Pinned in Task 2.

---

### Task 1: Pause controller

**Files:**
- Create: `Assets/_Project/Code/Runtime/Pause/PauseReason.cs`, `Assets/_Project/Code/Runtime/Pause/PauseController.cs`
- Test: `Assets/_Project/Tests/EditMode/PauseControllerTests.cs`

**Interfaces:**
- Produces: `enum PauseReason { PauseMenu, LevelUp, AppBackground }`; `PauseController` with `void Add(PauseReason)`, `void Remove(PauseReason)`, `bool Has(PauseReason)`, `bool IsPaused`, `event Action<bool> PausedChanged` (only on `IsPaused` transitions), `event Action Changed` (whenever the reason set changes), `void EnterBackground()`, `void ReturnFromBackground()`, `bool HandleBack()`.

- [ ] **Step 1: Write the failing tests:** `NotPausedInitially`; `AddingAReasonPausesAndRemovingTheLastResumes`; `TwoReasonsRemovingOneKeepsPaused`; `AddingTheSameReasonTwiceIsOneReason` (add twice, remove once → not paused); `PausedChangedOnlyOnTransitions` (Add PauseMenu, Add AppBackground, Remove PauseMenu, Remove AppBackground → events `[true, false]`); `ChangedIsRaisedForEveryReasonChange` (the same sequence → 4 `Changed`; a repeated Add raises none); `EnterBackgroundPauses`; `ReturnOpensTheMenuBeforeClearingBackground` (after Enter+Return: `Has(PauseMenu)`, not `Has(AppBackground)`, `IsPaused`; `PausedChanged` recorded only `[true]`); `ReturnDuringLevelUpDoesNotOpenTheMenu` (Add LevelUp, Enter, Return → `Has(PauseMenu)` false, still paused); `RepeatedEnterAndReturnBehaveAsOne` (Enter, Enter, Return, Return → PauseMenu only; then Remove(PauseMenu) → not paused); `ReturnWithoutEnterDoesNothing`; `BackOpensTheMenu`; `BackOnTheMenuResumes`; `BackDuringLevelUpDoesNothing` (returns false, no PauseMenu); `BackWithOnlyBackgroundOpensTheMenu`.
- [ ] **Step 2: Run** `--filter PauseControllerTests`. Expected: compile failure.
- [ ] **Step 3: Implement.** A small flags field or a `bool[3]`; `EnterBackground` sets a "show menu on return" flag; `ReturnFromBackground` acts only when that flag is set, clears it, adds `PauseMenu` unless `LevelUp` is active, then removes `AppBackground`. `///` summary cites `TECHNICAL_DESIGN.md` Section 6 (Pause model).
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Add the pause controller with the agreed pause reasons`.

### Task 2: Stage definition and countdown timer

**Files:**
- Create: `Assets/_Project/Code/Core/Stages/StageDefinition.cs` (`[SerializeField, Min(1f)] private float m_BossTime = 900f;` + `BossTime`), asset `Assets/_Project/Content/Stages/Stage01.asset`; `Assets/_Project/Code/Runtime/UI/RunTimer.cs`
- Test: `Assets/_Project/Tests/EditMode/RunTimerTests.cs`

**Interfaces:**
- Produces: `StageDefinition.BossTime` (seconds); `static int RunTimer.SecondsRemaining(float bossTime, float runTime)` (rounded up, never below 0); `RunTimer.Initialize(RunSession run, float bossTime)` with serialized `TMP_Text m_Text`, `Color m_NormalColor` (white), `Color m_ExpiredColor` (red).

- [ ] **Step 1: Write the failing tests:** `SecondsRemaining(900, 0)` → 900; `(900, 0.5)` → 900; `(900, 899.5)` → 1; `(900, 900)` → 0; `(900, 950)` → 0; and through the component (text object + `RunTimer` with a run whose `RunTime` is advanced via `RunSession.Tick`, or a test seam `Refresh(float runTime)` marked internal): `ShowsFifteenMinutesAtStart` ("15:00", normal colour), `ShowsTheLastSecond` ("00:01" at 899.5), `TurnsRedAndStaysAtZero` ("00:00" red at 900 and at 950), `FormatsLongTimesInMinutes` (bossTime 3665 at run time 0 → "61:05").
- [ ] **Step 2: Run** `--filter RunTimerTests`. Expected: compile failure.
- [ ] **Step 3: Implement.** `RunTimer.LateUpdate` calls an internal `Refresh(float runTime)` that computes `SecondsRemaining` and, only when it differs from the last shown value, calls `m_Text.SetText("{0:00}:{1:00}", minutes, seconds)` and sets the colour (red when 0). Create the stage asset through the Editor.
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Add the stage definition and the countdown run timer`.

### Task 3: Pause in the stage, pause button and screen

**Files:**
- Create: `Assets/_Project/Code/Runtime/UI/PauseButton.cs`, `Assets/_Project/Code/Runtime/UI/PauseScreen.cs`
- Modify: `Assets/_Project/Code/Runtime/StageRoot.cs`, `Assets/_Project/Scenes/Stage.unity`
- Test: `Assets/_Project/Tests/EditMode/PauseUiTests.cs`

**Interfaces:**
- Consumes: `PauseController` (Task 1); `StageDefinition`, `RunTimer` (Task 2); `RunController.Ended`, `RunController.Phase`.
- Produces: `PauseButton.Initialize(PauseController pause, RunController run)` (serialized `GameObject m_Root`; shown while `Phase == Playing && !IsPaused`; its public `Press()` adds `PauseMenu`); `PauseScreen.Initialize(PauseController pause)` (serialized `GameObject m_Root`; shown while `Has(PauseMenu)`; public `Resume()` removes it); `StageRoot` serialized `StageDefinition m_Stage`, `RunTimer m_RunTimer`, `PauseButton m_PauseButton`, `PauseScreen m_PauseScreen`; `StageRoot.Pause` (the controller).

- [ ] **Step 1: Write the failing tests** `PauseUiTests`: `PauseScreenFollowsThePauseMenuReason` (hidden; Add AppBackground → hidden; Add PauseMenu → shown; `Resume()` → hidden, reason gone); `PauseButtonHidesWhilePausedAndAfterTheRunEnds` (shown; Add PauseMenu → hidden; Remove → shown; `EndRun(Defeat)` → hidden); `PressingThePauseButtonOpensTheMenu`.
- [ ] **Step 2: Run** `--filter PauseUiTests`. Expected: compile failure.
- [ ] **Step 3: Implement the components**, then `StageRoot`:
  - Require the four new references.
  - Create a `PauseController`; `PausedChanged` → `Time.timeScale = paused ? 0f : 1f`.
  - `Update`: if `Keyboard.current?.escapeKey.wasPressedThisFrame` and the run is `Playing` → `HandleBack()`; tick the run only while `!Pause.IsPaused`.
  - `OnApplicationPause(bool paused)` / `OnApplicationFocus(bool focused)`: losing → `EnterBackground()` only while `Playing`; regaining → `ReturnFromBackground()`; log each callback under `#if UNITY_EDITOR || GAME_DEVTOOLS` (`[StageRoot] OnApplicationFocus(false)` etc.).
  - `OnDestroy`: `Time.timeScale = 1f`.
  - Initialize the timer with `m_Stage.BossTime`, the button and the screen.
- [ ] **Step 4: Scene** through the Editor, under SafeAreaRoot:
  - `PauseButton`: top left, just below the XP bar, 64×64 canvas units, uGUI `Button` + dark `Image` + TMP "II"; `onClick` → `PauseButton.Press`.
  - `RunTimer`: TMP text centred below the XP bar, about 34 pt bold, white.
  - `PauseScreen` as the last child of the canvas (above the joystick area): a full-screen dim `Image` (black, alpha about 0.6, raycast target on) with "Paused" (TMP, about 56 pt) and a `Resume` `Button` (about 320×96), starting inactive.
  - Assign `Stage01.asset` and the components on `StageRoot`; save.
- [ ] **Step 5: Run** the whole suite and console; Play-mode check: the pause button pauses (enemy positions and timer unchanged across two captures 1 s apart), Resume resumes; a capture with the pause screen open.
- [ ] **Step 6: Commit** `Pause the run from the button, the back key and focus loss, and show the run timer`.

### Task 4: Documentation, device check and wrap-up

- [ ] **Step 1: Docs** per spec Section 7.6: TECH Section 6 (focus loss pauses; resolve the [Open] item), 7.9 (timer countdown to the stage boss, red at 00:00; pause button top left), Section 8 (`StageDefinition` with `BossTime`), Section 17 (close the visuals-during-pause row after the Editor check; add this slice's rulings and deferred findings); GDD and SCOPE (focus loss, timer countdown and placement, per-stage boss time).
- [ ] **Step 2:** Whole suite, clean compile and Console, scene saved. Commit `Record the pause and timer decisions in the design documents`.
- [ ] **Step 3:** Final whole-branch review, one fix pass, push, PR. Android Dev build installed on the verified Redmi Note 8 Pro; collect `adb logcat -s Unity` lines for the focus/pause callbacks while the user tests (shade, app switcher, lock, app switch, back key). Report A. Editor and B. device manual tests.
