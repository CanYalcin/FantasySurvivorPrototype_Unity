# Settings and Turkish Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The whole game in Turkish and English, with the language chosen on a Settings screen.

**Architecture:** `LocalizationService` holds the active language and raises `LanguageChanged`. `SettingsService` decides the language (the saved choice, else the phone's) and saves the choice through `SaveService`. One `SettingsScreen` prefab is used in both scenes.

**Tech Stack:** Unity 6000.3.11f1, uGUI, TextMeshPro, NUnit EditMode tests.

**Spec:** `Docs/Specs/2026-12-15-settings-turkish-design.md`

## Global Constraints

- Core ← Runtime ← DevTools. Pure rules in Core, with tests first.
- The Turkish texts are the ones in Section 5 of the spec, word for word.
- Turkish numbers: `%10`, `0,5`, `sn`. No casing in code.
- No volume controls, no new font look, developer tools stay English.
- Touch targets at least 48 dp; both orientations.

## Review Focus

1. **The language changes while level-up cards wait behind the pause menu:** they show the new language. Task 3.
2. **A broken `settings.json`:** the game starts in the phone's language and the next choice is saved. Task 1.
3. **Leaving the app with Settings open in a run:** the plain pause menu shows on return. Task 3.
4. **A destroyed screen must not react to a language change** (the service outlives the scene). Task 2.
5. **A Turkish text longer than its button:** it shrinks and is not cut. Task 4.

---

### Task 1: Language, values and the saved choice

**Files:** Create `Code/Core/Localization/Language.cs`, `TurkishValues.cs` (next to `LocalizationTable`), `Code/Core/Progress/SettingsData.cs`, `Code/Runtime/Services/SaveFile.cs`, `SettingsService.cs`. Modify `LocalizationService.cs`, `SaveService.cs`, `AppRoot.cs`, `AppServices.cs`, `DevToolsOverlay.cs`, `strings.txt`. Tests: `LocalizationTests.cs`, `SettingsServiceTests.cs`.

**Interfaces (produces):** `enum Language { English, Turkish }`; `TurkishValues.From(string english)`; `LocalizationService.Language`, `SetLanguage(Language)`, `event Action LanguageChanged`, `Value(string)`; `SaveService.LoadSettings()`, `SaveSettings(SettingsData)`; `SettingsService(SaveService, LocalizationService, Language device)`, `Choose(Language)`, `SaveIfNeeded()`, `StartOver()`.

- [ ] **Step 1: Failing tests.** `30% (2/s, 3 s)` → `%30 (2/sn, 3 sn)`; `+12.5%` → `+%12,5`; `3 s / 2 s` → `3 sn / 2 sn`; `4 × 12` unchanged. Every key has a Turkish text with the same placeholders. First start follows the device; a choice survives a restart; a broken file follows the device; a failed save is kept and tried again; `StartOver` follows the device again.
- [ ] **Step 2:** Run, see them fail. **Step 3:** Implement and fill in the Turkish column. **Step 4:** Whole suite green. **Step 5:** Commit "Add the Turkish texts and the saved language".

### Task 2: Every screen follows the language

**Files:** Modify `LocalizedText.cs`, `StageCard.cs`, `UpgradeCard.cs`, `UpgradesScreen.cs`, `LevelUpCard.cs`, `LevelUpScreen.cs`. Tests: `LocalizationTests.cs`, `MenuTests.cs`, `UpgradesScreenTests.cs`, the level-up screen's tests.

- [ ] **Step 1: Failing tests:** an open `LocalizedText` changes at once, a closed one when it opens, a destroyed one throws nothing; stage and upgrade cards show the new language when their screen opens; level-up cards change while open; `+%10 hasar` on the Upgrades screen.
- [ ] **Steps 2–4** as above. **Step 5:** Commit "Refresh every screen when the language changes".

### Task 3: The Settings screen

**Files:** Create `Code/Runtime/UI/SettingsScreen.cs`, `Prefabs/SettingsScreen.prefab`. Modify `MenuRoot.cs`, `PauseScreen.cs`, `StageRoot.cs`, both scenes. Tests: `SettingsScreenTests.cs`, `MenuSceneTests.cs`, `PauseUiTests.cs`.

**Interfaces (produces):** `SettingsScreen.Initialize(SettingsService, LocalizationService, Action close)`, `ChooseTurkish()`, `ChooseEnglish()`, `Close()`; `PauseScreen.Initialize(PauseController, LocalizationService, Action abandon, SettingsService)`, `OpenSettings()`.

- [ ] **Step 1: Failing tests:** the active language is marked; back returns to the pause menu and the game stays paused; a pause change closes Settings; the Main Menu's button opens it; touch targets; the language buttons do not lie under either Settings button.
- [ ] **Steps 2–4** as above; the pause menu becomes Resume, Settings, Abandon Run, and Keep Playing moves to Abandon Run's place. **Step 5:** Commit "Add the Settings screen to the menu and the pause menu".

### Task 4: Font, fit, documents and final checks

- [ ] **Step 1: Failing tests:** the project font's fixed set has every character of both languages and no fallback is needed; every fixed text, upgrade line, card title and level-up line fits its place in both languages.
- [ ] **Step 2:** Create `Fonts/LiberationSans Game SDF.asset` (static) from the source font and use it in all scenes and prefabs; let long texts shrink.
- [ ] **Step 3:** Look at every screen in Turkish in both orientations.
- [ ] **Step 4:** Update the documents of the spec's Section 10. Compile with the Tester profile, run the whole suite, read the Console. **Step 5:** Commit.
