# Menus, Wallet and Save Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The full loop Main Menu → Stage Selection → run → Results → Stage Selection, with Gold and best results that survive closing the game.

**Architecture:** Core holds the profile data, its validation and the best-result rule. `SaveService` does the file work, `ProgressionService` owns the profile, `SceneFlow` carries the selected stage between the two scenes; `AppRoot` creates them. The Menu scene holds two panels, switched by a small `ScreenNavigator`.

**Tech Stack:** Unity 6000.3.11f1, C#, uGUI, TextMeshPro, `JsonUtility`, NUnit EditMode tests, the Unity CLI.

**Spec:** `Docs/Specs/2026-12-14-menus-and-save-design.md`

## Global Constraints

- Assemblies: Core ← Runtime ← DevTools. Runtime has no `InternalsVisibleTo`. Only composition roots read `App.Services`.
- `///` summaries cite `TECHNICAL_DESIGN.md` sections. Visible text comes from `Localization/strings.txt` (English filled, Turkish empty).
- Initial wallet 100 Gold, victory reward 100 Gold; both in `EconomyConfig`.
- Touch targets at least 48 dp; content under a `SafeAreaFitter`; readable at 2400×1080 and 1080×2340.
- Tests never touch the real save: `SaveService` takes its folder, and tests pass a temporary one.
- Recompile with `unity recompile`, stop on any `error` line; then `unity command test run --mode editor --timeout 300`.
- Paths are relative to `Assets/_Project/`. Never commit `LiberationSans SDF - Fallback.asset` or the build-modified `ProjectSettings/ProjectSettings.asset`.

## Review Focus

1. **The game is killed between the two renames of a save:** the next start finds the backup, not a fresh profile. Pinned in Task 2 (`MissingMainFileUsesTheBackup`).
2. **A truncated main file, then a save:** the good backup is not overwritten by the broken file. Pinned in Task 2 (`BrokenMainNeverBecomesTheBackup`).
3. **The phone is full when a run ends:** the run's Gold is still in the wallet, the player is told, and it is written once there is room. Pinned in Task 2 (`FailedSaveKeepsTheGoldAndRetries`).
4. **Play tapped twice quickly:** one run starts. Pinned in Task 4 (`PlayStartsOneRun`).
5. **A slower second victory, or a long defeat after a victory:** the record stays. Pinned in Task 1 (`AfterAVictoryOnlyAFasterVictoryCounts`).

---

### Task 1: Profile data and the best result

**Files:** Create `Code/Core/Progress/ProfileData.cs`, `Code/Core/Progress/StageResult.cs`, `Tests/EditMode/ProfileDataTests.cs`. Modify `Code/Core/Progress/EconomyConfig.cs` and its asset, `Code/Core/Stages/StageDefinition.cs`, `Code/Core/ContentCatalog.cs`, `Content/Stages/Stage01.asset`, `Content/ContentCatalog.asset`. Create `Content/Stages/Stage02.asset`.

**Interfaces (produces):**
- `[Serializable] StageResult { string StageId; int BestSeconds; int FastestVictorySeconds; bool IsCleared; bool Record(bool won, int seconds) }`
- `[Serializable] ProfileData { int Version; int Gold; List<StageResult> Stages; StageResult ResultFor(string stageId); bool Record(string stageId, bool won, int seconds); string ToJson(); static ProfileData Fresh(int gold); static ProfileData Parse(string json) }`; `Parse` returns null for anything unusable, `ResultFor` null when there is none
- `EconomyConfig.InitialGold`, `StageDefinition.Id`, `StageDefinition.NameKey`, `ContentCatalog.Stages`

- [ ] **Step 1: Write the failing tests** in `ProfileDataTests`:
- `FirstDefeatIsKeptButIsNoNewBest`: `Record(false, 120)` false, `BestSeconds` 120
- `ALongerDefeatIsANewBest`: 120, then 121 true, then 121 false
- `TheFirstVictoryIsAlwaysANewBest`: after a 1200 s defeat, `Record(true, 960)` true, `IsCleared`
- `AfterAVictoryOnlyAFasterVictoryCounts`: 960 won; 970 won false; 2000 lost false; 950 won true; `FastestVictorySeconds` 950
- `ResultsAreKeptPerStage`
- `JsonRoundTrip`: Gold and two stages
- `UnusableTextIsNull` for null, `""`, `"{}"`, `"not json"`, and valid JSON cut in half
- `ParseRepairsValues`: Gold −5 → 0; an empty and a duplicate stage ID are dropped (the first one stays); an unknown ID stays
- `ShippedStagesHaveUniqueIdsAndNames`: two stages in the catalog, IDs `stage01` and `stage02`, name keys present in the text table
- [ ] **Step 2: Recompile.** Expected: errors for the missing types.
- [ ] **Step 3: Implement.** `Version` has no initializer and `Fresh` sets 1, so `{}` parses to version 0 and is rejected. `Parse` catches `ArgumentException`. A victory records at least 1 second, because 0 means not cleared. Keys `stage.01` "Stage 1" and `stage.02` "Stage 2". Stage02 is `AssetDatabase.CopyAsset` of Stage01 with its own ID and name.
- [ ] **Step 4: Run the suite.** Expected: all pass.
- [ ] **Step 5: Commit** "Add the profile data and the best result per stage".

### Task 2: Save file, progression and scene flow

**Files:** Create `Code/Runtime/Services/SaveService.cs`, `Code/Runtime/Services/ProgressionService.cs`, `Code/Runtime/Services/SceneFlow.cs`, `Tests/EditMode/SaveServiceTests.cs`, `Tests/EditMode/ProgressionServiceTests.cs`. Modify `Code/Runtime/AppRoot.cs`, `Code/Runtime/AppServices.cs`, `Resources/AppRoot.prefab`.

**Interfaces:**
- Consumes: Task 1
- Produces: `SaveService(string folder)` with `ProfileData LoadProfile()` (null when neither file is usable) and `bool SaveProfile(ProfileData)`; `ProgressionService(SaveService save, int initialGold)` with `int Gold`, `bool HasUnsavedChanges`, `event Action Changed`, `StageResult ResultFor(string)`, `bool ApplySettlement(string stageId, in RunSummary summary)` (true for a new best), `void AddGold(int)`, `void SaveIfNeeded()`, `void StartOver()`; `SceneFlow` with `StageDefinition SelectedStage { get; set; }`, `bool OpensStageSelection`, `void StartRun()`, `void ReturnToStageSelection()`; `AppServices.Progression`, `AppServices.SceneFlow`

- [ ] **Step 1: Write the failing tests.**

`SaveServiceTests` (a temporary folder per test): `NoFilesIsNull`, `RoundTrip`, `TheSecondSaveKeepsTheFirstAsBackup`, `MissingMainFileUsesTheBackup`, `BrokenMainFileUsesTheBackup`, `BrokenMainNeverBecomesTheBackup` (break the main file, load, save, break the main file again, load → the first good profile), `BothBrokenIsNull`, `ALeftoverTemporaryFileIsIgnored`, `AFailedWriteReturnsFalseAndKeepsTheOldSave` (a folder named `profile.json.tmp` blocks the write; expect one warning).

`ProgressionServiceTests`: `AFreshProfileStartsWithTheInitialGoldAndIsWritten`, `SettlementAddsGoldAndSaves` (a second service on the same folder sees it), `SettlementReportsANewBest`, `FailedSaveKeepsTheGoldAndRetries` (block, settle → `HasUnsavedChanges`, unblock, `SaveIfNeeded()` → false, file holds the Gold), `StartOverRestoresTheInitialGoldAndClearsResults`.

- [ ] **Step 2: Recompile.** Expected: errors for the missing types.
- [ ] **Step 3: Implement.** Write order: temporary file flushed with `FileStream.Flush(true)`; delete the old backup; move main to backup; move temporary to main. Catch `IOException` and `UnauthorizedAccessException`. On load, a main file that was read but does not parse is deleted; one that could not be read is left alone. `AppRoot` creates the services before `LocalizationService` in the agreed order, gets an `EconomyConfig` reference, and calls `SaveIfNeeded()` from `OnApplicationPause(true)`. `SceneFlow` loads the scenes `Menu` and `Stage` by name.
- [ ] **Step 4: Run the suite.** Expected: all pass.
- [ ] **Step 5: Commit** "Save the profile with a backup and keep Gold between runs".

### Task 3: Results settle into the profile

**Files:** Modify `Code/Runtime/StageRoot.cs`, `Code/Runtime/UI/ResultsScreen.cs`, `Scenes/Stage.unity`, `Localization/strings.txt`; tests `ResultsScreenTests.cs`, `HudTouchTargetTests.cs`, `LocalizationTests.cs`.

**Interfaces:** Consumes Task 2. Produces `ResultsScreen.Show(in RunSummary summary, bool newBest = false, bool saveFailed = false)`.

- [ ] **Step 1: Write the failing tests** in `ResultsScreenTests`: `ShowsNewBestOnlyWhenItIsOne`, `ShowsTheSaveWarningOnlyWhenSavingFailed`. Required keys: `results.new_best` "New best!", `save.failed` "Progress could not be saved. Your phone's storage may be full."
- [ ] **Step 2: Run them.** Expected: they fail.
- [ ] **Step 3: Implement.** `StageRoot` plays `SceneFlow.SelectedStage`, or the scene's own stage when none is selected. On `Ended`: summarize, `ApplySettlement`, then show. Continue calls `SceneFlow.ReturnToStageSelection()`. Add the two texts to the panel; its content still fits 960 × 960 units.
- [ ] **Step 4: Run the suite.** Expected: all pass.
- [ ] **Step 5: Commit** "Settle the run into the profile before the Results screen".

### Task 4: Main Menu and Stage Selection

**Files:** Create `Code/Runtime/UI/Menu/ScreenNavigator.cs`, `Code/Runtime/UI/Menu/StageSelectionScreen.cs`, `Code/Runtime/UI/Menu/StageCard.cs`, `Tests/EditMode/MenuTests.cs`, `Tests/EditMode/MenuSceneTests.cs`. Modify `Code/Runtime/MenuRoot.cs`, `Scenes/Menu.unity`, `Localization/strings.txt`.

**Interfaces:**
- Consumes: Task 2
- Produces: `ScreenNavigator(GameObject first)` with `Open(GameObject)` and `bool Back()` (false on the first screen); `StageSelectionScreen.Initialize(IReadOnlyList<StageDefinition> stages, ProgressionService progression, LocalizationService localization, StageDefinition selected, Action<StageDefinition> play)`

- [ ] **Step 1: Write the failing tests.**

`MenuTests`: `BackReturnsToThePreviousScreenAndStopsAtTheFirst`; `PlayIsDisabledUntilAStageIsSelected`; `TheLastPlayedStageStaysSelected`; `PlayStartsOneRun`; `ACardShowsItsResult` (none → empty; 762 s → "Best: 12:42"; cleared in 968 s → "Cleared – 16:08"); `GoldFollowsTheWallet`; `TheSaveWarningFollowsUnsavedChanges`.

`MenuSceneTests` (opens `Menu.unity` additively): `EveryButtonIsAtLeast48dp`; `ContentIsInsideTheSafeArea`; `ScreensThatDoNotExistYetHaveDisabledButtons` (Settings, Upgrades, Shop); `TheSceneHasAnEventSystemForTheInputSystem`.

- [ ] **Step 2: Recompile.** Expected: errors for the missing types.
- [ ] **Step 3: Implement.** Cards are copies of one template card in the scene, one per catalog stage, side by side. `MenuRoot` reads Escape: `Back()`, or on the first screen `moveTaskToBack` on Android (nothing in the Editor). It opens Stage Selection first when `SceneFlow.OpensStageSelection`, with the Main Menu under it. Keys: `menu.title` "Fantasy Survivor", `menu.play` "Play", `menu.settings_soon` "Settings – Soon", `menu.upgrades_soon` "Upgrades – Soon", `menu.shop_soon` "Shop – Soon", `stage.best` "Best: {0}", `stage.cleared` "Cleared – {0}".
- [ ] **Step 4: Build the scene.** Canvas and scaler as in the Stage scene; both screens readable in both orientations.
- [ ] **Step 5: Run the suite, then play the whole loop in both orientations.** Expected: all pass, no console errors, Gold grows from run to run.
- [ ] **Step 6: Commit** "Add the Main Menu and Stage Selection".

### Task 5: Developer tools, documents and final checks

**Files:** Modify `Code/DevTools/DevToolsOverlay.cs`, `Docs/TECHNICAL_DESIGN.md`, the two design documents, the spec status.

- [ ] **Step 1: Add "+100 Gold" and "Reset save"** to the Progress tab. Both work in the menu too; Reset save calls `StartOver()` and loads the Menu scene.
- [ ] **Step 2: Update the documents** named in Section 10 of the spec, and remove "Until Stage Selection exists, Continue starts a new run".
- [ ] **Step 3: Compile with the Tester profile**, return to Dev, run the whole suite and read the console.
- [ ] **Step 4: Commit** "Add save tools and record the phase 5a decisions".
