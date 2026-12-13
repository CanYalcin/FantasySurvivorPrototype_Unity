# Run End and Results — Design (Phase 4d)

**Status:** Approved (2026-12-13); implemented
**Date:** 2026-12-13
**Branch:** `feature/run-end`
**Phase:** Phase 4, last slice. 4a spawning, 4b enemy variety, 4c-1 mini-boss and 4c-2 stage boss are done.

**Rules this builds on:**
- `GAME_DESIGN_OVERVIEW.md`, Sections 5 (menus, back action, pause menu) and 9 (settlement).
- `PROTOTYPE_SCOPE.md`, Sections 5.9, 5.10, 5.13 and 5.14.
- `TECHNICAL_DESIGN.md`, Sections 6, 7.9, 11 and 17.

## 1. Intent

A run ends with a screen that makes the player want another one. Gold cannot be spent until the shop arrives in phase 5, so until then this screen carries that job alone: how far did I get, and what had I built?

## 2. Decisions made with the user (2026-12-13)

**The Results screen shows four things:**

| | Defeat | Victory |
|---|---|---|
| Title | Defeated | Victory |
| Time | `12:42 / 15:00` before the stage boss time; the total time alone after it | Total time, boss fight included |
| Enemies defeated | Count | Count |
| Gold | Run Gold | Run Gold plus the victory reward, as one number |
| Build | Skills and passives with their levels | Same |

- **Continue starts a new run** until Stage Selection exists (phase 5).
- **The victory reward is 100 Gold**, a placeholder until shop prices exist.
- **The wallet, the save files and the initial wallet Gold move to phase 5**, next to the shop. Until then the Gold of a run is shown and not kept.
- **Left out on purpose:** the player level (the build tells it), a best-time record (needs the save, phase 5) and damage per skill (wanted, recorded for the balancing phase in `TECHNICAL_DESIGN.md`, Section 17).

**Abandon Run** (agreed earlier): in the pause menu, with a confirmation. It counts as a defeat and gives no victory reward. The back action cancels the confirmation.

## 3. Approaches

1. **Chosen: a panel in the Stage scene that reuses the HUD's slot rows for the build.** Least new code, no loading, and the frozen battle stays visible behind it.
2. **Own build cards with names.** Richer, but large on a phone and built on placeholder art that will change.
3. **A separate Results scene.** Adds a load and needs the run's data carried between scenes, for no gain.

## 4. What happens

**When a run ends**
1. `EndRun` fires once, as today. The battle freezes.
2. The numbers are copied into an immutable `RunSummary`, with the Gold total from a pure function in `Game.Core`.
3. The Results screen fades in over 0.5 s. Continue works only once the fade is done, so a finger that was steering does not press it by accident.
4. Continue, or the back action, reloads the Stage scene.

**Abandon Run**
1. Pause menu → Abandon Run → "Abandon this run?" with two buttons: Abandon, and Keep Playing.
2. Keep Playing and the back action return to the pause menu.
3. Abandon closes the pause menu and ends the run as a defeat.

## 5. Calls I made (please check)

- **Shots, warnings and enemies stay frozen behind the screen**, under a dark layer. They show what killed the player. This closes two notes in `TECHNICAL_DESIGN.md`, Section 17.
- **Abandoning in the 1.5 s after the last boss dies still counts as a victory.** The run was already won.
- **Every kill counts:** ordinary enemies, elites, exploders killed by the player, and bosses. Enemies removed for being far away, cleared at victory or lost to their own explosion do not.
- **The Gold line shows the reward already included**, without a separate line, as the user asked.
- **Leaving the app while the confirmation is open** returns to the pause menu with the confirmation closed.
- **Text is in English through text keys**, like every other screen. Turkish comes in phase 6.

## 6. Non-goals

Wallet, save files, best records, damage per skill, Stage Selection, revive, ads, sounds, and victory or death animations.

## 7. Left to the builder

Exact layout, sizes and colours, as long as the screen is readable in both orientations and inside the safe area; class names; how the confirmation is laid out.

## 8. Verification

- **EditMode tests:** the Gold total per outcome; the time text before and after the boss time; which deaths count as kills; the settled numbers are taken once; the confirmation's back action; abandoning during the victory moment; Continue is locked during the fade.
- **Editor:** both outcomes and Abandon Run in both orientations.
- **Device:** one build, to check layout, the back gesture and accidental presses.
- The Tester profile compiles.

## 9. Documents to update with the implementation

`GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`: the Results contents, the placeholder reward and the temporary Continue. `TECHNICAL_DESIGN.md`: Sections 6, 7.9, 10 and 17, and the phase table, where the save moves from phase 4 to phase 5.
