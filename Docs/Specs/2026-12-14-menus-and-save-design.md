# Menus, Wallet and Save — Design (Phase 5a)

**Status:** Approved (2026-12-14); implemented
**Date:** 2026-12-14
**Branch:** `feature/menus-and-save`
**Phase:** Phase 5, first slice. Next: 5b Upgrades screen (general and warrior groups), 5c skill upgrades and tuning.

**Rules this builds on:**
- `GAME_DESIGN_OVERVIEW.md`, Section 5 (menus, back action, persistence) and Section 9 (upgrades, Gold).
- `PROTOTYPE_SCOPE.md`, Sections 5.9 and 5.12 to 5.14.
- `TECHNICAL_DESIGN.md`, Sections 4, 6, 10, 11 and 17.

## 1. Intent

The game becomes a loop for the first time: menu, stage, run, results, and back. What a run earns is kept: Gold for the upgrades that 5b brings, and a best result to beat.

The user's test of 4d said the Results screen hardly makes them want another run. A best result is a cheap first answer; the upgrades are the main one.

## 2. Decisions made with the user (2026-12-14)

```
Main Menu ──► Stage Selection ──► run ──► Results
                    ▲                        │
                    └────────────────────────┘

┌── MAIN MENU ───────┐   ┌── STAGE SELECTION ─────────┐
│                    │   │ ←                   ● 243  │
│  Fantasy Survivor  │   │   ┌──────────────────┐     │
│                    │   │   │ Stage 1          │     │
│     [  Play  ]     │   │   │ Best: 12:42      │     │
│   [ Settings –     │   │   └──────────────────┘     │
│       Soon ]       │   │        [ PLAY ]            │
│                    │   │ [Upgrades –   [Shop –      │
│                    │   │      Soon]        Soon]    │
└────────────────────┘   └────────────────────────────┘
```

- **Selecting a stage enables Play**, as the design documents say. There are two cards: Stage 1, and Stage 2, a copy of it that lets the user test selection and results per stage. (The sketch shows one.)
- **All menus are panels in one scene.** Only menu ↔ run loads a scene.
- **Gold** earned in a run goes to the wallet on victory, defeat and Abandon Run, before the Results screen appears. It survives closing the game.
- **Best result per stage:** until the first victory, the longest time survived. After it, "Cleared" and the fastest victory. Beating it shows "New best!" on the Results screen.
- **Screens that do not exist yet** have a disabled button marked "Soon": Settings (phase 6), Upgrades (5b) and Shop (full game).
- **Back on the Main Menu** sends the game to the background.
- **A new player starts with 100 Gold**, a placeholder until 5b sets prices.
- **The save is a file with a backup.** A broken file is replaced by the backup; if both are broken, the player starts fresh.
- **Device test builds start in the Main Menu** from now on (`CLAUDE.md` is updated).

## 3. Approaches

**Menus**
1. **Chosen: one menu scene with a panel per screen.** Instant switching and one place to wire.
2. A scene per screen. Loading between menus for no gain.

**Save**
1. **Chosen: a JSON file, written to a temporary file and swapped in, with the previous version as backup.** A crash while writing cannot lose the save.
2. `PlayerPrefs`. Shorter, but there is no backup and a list of upgrades does not fit it well.

## 4. What happens

**Starting the game**
1. The profile is loaded before the first scene. If the main file is missing or broken, the backup is used. Only when neither can be read, the player starts with a fresh profile with 100 Gold, written at once.
2. The Main Menu opens.

**Stage Selection**
- It shows the wallet, a card per stage and Play. Play is disabled until a stage is selected. Nothing is selected when the player arrives from a run or the Main Menu; returning from Upgrades or the Shop will keep the selection (changed after the user's test).
- A card shows no result line before the first run.

**When a run ends**
1. The run's numbers are settled as in 4d.
2. The Gold is added, the best result is updated, and the profile is saved.
3. The Results screen appears, with "New best!" when an earlier result was beaten or the stage was cleared for the first time. A first defeat has nothing to beat and shows nothing.
4. Continue, or back, opens Stage Selection.

**Best result, in detail**
- A defeat counts only before the first victory, and only if it lasted longer. Abandon Run counts as a defeat, except in the moment after the last boss fell, when the run is already won (4d).
- The first victory always counts; later ones only if they are faster.
- Times are whole seconds, the same ones the Results screen shows.

**When saving fails** (for example a full phone): the user asked for the common practice, which is to tell the player without stopping them. The game goes on with the values in memory and tries again when Stage Selection opens, at the next save and when the app goes to the background. While anything is unsaved, the Results screen and Stage Selection show "Progress could not be saved. Your phone's storage may be full." The text does not claim a full phone as a fact, because other write errors look the same.

## 5. Calls I made (please check)

- **No stage unlocks.** Stage 2 is a copy of the stage asset, not a new scene or new content, and is open from the start. Decide before sharing a tester build whether it stays.
- **A run cut off by closing the app earns nothing.** Already agreed; Gold is settled only when a run ends.
- **The pause menu does not get a "Main Menu" button.** Abandon Run → Results → Stage Selection is the way out.
- **Stage 1 and the game title are placeholder texts** ("Stage 1", "Fantasy Survivor"), through text keys. English only until phase 6.
- **Developer tools:** +100 Gold and Reset Save, in the Dev build only. Reset Save returns to the Main Menu with a fresh profile.
- **The pause menu stays as it is.** Its Settings button arrives in phase 6; a "Soon" button during a run would only be in the way.
- **No separate router class for the back action.** `TECHNICAL_DESIGN.md` planned a `BackRouter`; the menu needs one line and the stage already has three. The document is corrected.

## 6. Technical constraints

- **Core:** the profile data, the best-result rule and the validation of a loaded profile (negative Gold becomes 0, empty or duplicate stage IDs are dropped, unknown ones are kept so a build without that stage does not delete its result). Pure and tested.
- **Runtime:** `SaveService` reads and writes the file; `ProgressionService` owns the profile and is the only one to change it; `SceneFlow` loads the scenes and remembers the selected stage and that the menu should open at Stage Selection. They are created by `AppRoot` in the agreed order and reach screens only through the roots.
- **File:** `profile.json` in `Application.persistentDataPath`, with a version number. Order of a write: temporary file, flushed to disk; then the old file becomes `profile.json.bak` and the temporary one takes its place.
- A missing main file counts as a broken one: a crash between the two steps leaves only the backup and the temporary file.
- A broken main file must never become the backup.
- `StageDefinition` gets a stable ID and a name text key.
- `ContentCatalog` lists the stages. The Stage scene plays the selected one; started on its own in the Editor, it plays the stage assigned in the scene.

## 7. Non-goals

Upgrades, prices, settings, audio, Turkish texts, a settings file, real art, animated transitions, a really different second stage, cloud save, and protection against edited save files.

## 8. Left to the builder

Layout, sizes and colours within the rules of the HUD (both orientations, safe area, touch targets of at least 48 dp); class and file names beyond Section 6; how the panels are switched.

## 9. Verification

- **EditMode tests:**
  - the best-result rule; settling a run for victory, defeat and Abandon Run;
  - save and load: round trip, no files at all, a missing or broken main file with a good backup, both broken, a leftover temporary file, a failed write;
  - the back action on both menu screens;
  - scene checks: touch targets, safe area, every "Soon" button disabled.
- **Editor:** the whole loop in both orientations.
- **Device:** the file swap on Android; Gold and best result after force-stopping the app; the back gesture on each screen.
- The Tester profile compiles and has no Reset Save.

## 10. Documents to update with the implementation

`TECHNICAL_DESIGN.md`: Sections 4, 6, 10, 11, 15, 16 and 17 (the device test resolves the save-file item and the ordinary back action; predictive back on Android 13 and later stays open, because the test phone runs Android 11; "shop" becomes "upgrades"). The design documents hold the decisions; their note that Continue starts a new run goes when Stage Selection works.
