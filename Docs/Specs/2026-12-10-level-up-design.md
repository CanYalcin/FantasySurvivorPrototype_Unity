# Level-Up Flow — Design (Phase 3a)

**Status:** Approved (2026-12-10)
**Date:** 2026-12-10
**Branch:** `feature/level-up` (from `main` after this design is approved)
**Phase:** Phase 3, first of three slices (3a level-up flow, 3b acquired skills and passives, 3c evolutions). `TECHNICAL_DESIGN.md` Section 16.
**Rules:**
- `GAME_DESIGN_OVERVIEW.md`: Basic attack and acquired skills; Level-up choices, rerolls, and fallback.
- `PROTOTYPE_SCOPE.md`: Sections 5.4–5.7.
- `TECHNICAL_DESIGN.md`: Sections 6 (Pause model), 7.1, 7.2, 7.6, 7.7, 7.9, 12 (Localization), 17.

## 1. Intent

Levels are gained but not spent yet; they wait in `RunState.PendingLevelUps`. This slice adds the agreed level-up flow:
- **The mandatory level-up screen:** three choices, one free reroll per run, and the Heal/Gold fallback once nothing else remains.
- **Choices:** they upgrade the warrior's basic attack and four temporary passives.
- **Supporting systems:** a minimal player stat model that the passives feed, the Run Gold counter, and the localization service with English text keys.

The mechanics are proven here with placeholder content. The real skills, passives and evolution pairs are designed together before slice 3b, informed by playing this flow.

## 2. Decisions made with the user (2026-12-10)

- **Phase 3 order:** 3a level-up flow, then 3b acquired skills and passives, then 3c evolutions.
- **Content later (option A):** this slice uses the basic attack's levels and four temporary passives. The real content gets its own design session before 3b.
- **Level-up screen layout (option A):** cards side by side in landscape, stacked in portrait.
  - The title is "Level Up!"; the reroll button sits below the cards while a reroll remains.
  - Each card shows its name, "New" or "Lv 2 → 3", a **list of stat lines** and five level pips.
  - **A card must fit four to five stat lines and stay readable.** Future skills will show several stats with no other description, for example "Fireball: Damage 12, Burn chance 8%, Burn damage 2, Cooldown 0.9 s" or "Icicle Shard: Damage 2, Projectiles 2, Freeze chance 5%, Freeze 0.5 s, Cooldown 1 s".
- **Basic attack levels** (values [Open]):

  | Level | Damage | Cooldown | Reach | Angle |
  |---|---|---|---|---|
  | 1 | 10 | 1.2 s | 2.0 | 120° |
  | 2 | 13 | 1.2 s | 2.0 | 120° |
  | 3 | 15 | 1.2 s | 2.0 | 150° |
  | 4 | 15 | 1.0 s | 2.0 | 150° |
  | 5 | 20 | 1.0 s | 2.4 | 150° |

- **Temporary passives**, five levels each (values [Open]):

  | Passive | Per level | At level 5 |
  |---|---|---|
  | Vitality | max health +20% | +100% |
  | Swiftness | move speed +8% | +40%, within the planned +20–40% ceiling |
  | Might | damage +10% | +50% |
  | Magnet | pickup radius +10% | +50% (kept low until playtests) |

- **Fallback:** Heal restores 20% of max health; Gold gives 25 Run Gold. Both values are [Open], tuned with the economy.
- **Language:** English only for now. Every player-facing text uses a key from the start; Turkish arrives in phase 6, as agreed.

- **Smaller calls I made after the design review:**
  - **Base values:** the base max health, move speed and pickup radius stay on their current fields (`PlayerHealth`, `PlayerMovement`, `PickupSettings`). `PlayerStats` reads them as its base.
  - **Pull speed:** pulled pickups keep their own pull speed; Swiftness does not change it.
  - **Damage on skill cards:** the cards show the level table's damage, without Might.
  - **Tap lock:** the 0.3 s lock applies again whenever a new set of choices appears, both for the next queued level and after a reroll.
  - **Where the values live:** the Heal (20%) and Gold (25) amounts go in `EconomyConfig`. The passive pool goes in `ContentCatalog`, as `TECHNICAL_DESIGN.md` Section 8 plans.
  - **"Defeated" text:** it also becomes a localization key.

## 3. Goals

1. Each pending level-up opens the level-up screen after the frame's run checks. The game stays paused (the `LevelUp` reason) until a choice is made. Several pending levels are offered one after another.
2. Choices follow the agreed rules (`TECHNICAL_DESIGN.md` Section 7.7):
   - up to three valid choices: a new passive, a passive upgrade, or a skill upgrade;
   - unowned passives stop appearing once the four passive slots are full, and unowned skills once the four skill slots are full (3b). Choices are final for the run, so a card that could not be taken is never shown;
   - maxed items never appear;
   - when nothing valid remains, exactly two choices appear: Heal and Gold.
3. One free reroll per run. It is unavailable while the fallback is shown.
4. Choosing applies the effect at once: a skill level, a passive level, healing, or Run Gold.
5. Passives change the player's stats live: max health, move speed, damage and pickup radius.
6. The HUD shows Run Gold.
7. All new player-facing text comes from the localization table, and so do the existing pause-screen texts.

## 4. Non-goals

- Acquired skills, real passives, final skill and passive icons, and per-skill behaviours (3b). The slot rows themselves are built here with placeholder icons (Section 7.6).
- Evolutions and designated passives (3c). The offer rules leave room for them.
- Gold from enemies, settlement and the wallet (phase 4). Run Gold exists only in the run.
- Turkish text, the Turkish font and the language setting (phase 6).
- Shop upgrades as a stat source (phase 5). The stat model is shaped so they can join later.
- Offer weighting beyond uniform random; evolution weighting is [Open] for 3c.

## 5. Anti-goals

- A level-up screen that can be dismissed by the back action, or that leaves the game running underneath.
- A level-up earned in the frame the run ends that still opens the screen (the run end takes precedence).
- A stat modifier framework, or stats stored in ScriptableObjects (forbidden by `TECHNICAL_DESIGN.md` Section 7.2).
- Cards whose text overflows, overlaps or shrinks to unreadable at five stat lines, in either orientation.
- Allocations every frame while the screen is closed.

## 6. Approaches

One sensible way, already set by `TECHNICAL_DESIGN.md`:
- `LevelUpService` is pure logic in `Game.Core`, covered by EditMode tests (Section 7.7).
- The screen is a thin view.
- The stat model stays deliberately minimal (Section 7.2): explicit fields recomputed from their sources, not a generic modifier system.
- Localization follows Section 12: a tab-separated table, a service passed by roots, and `LocalizedText` components.

| Rejected alternative | Why |
|---|---|
| Choice logic inside the screen | It cannot be tested in EditMode. The Core service is agreed. |
| A generic stat-modifier framework | It is forbidden until stats, passives and shop upgrades are listed (Section 7.2). |
| Hard-coded English strings now, keys later | Rework. Keys from the first player-facing screens are agreed. |

## 7. Design

### 7.1 Loadout and choices (Core, test-first)

- **`Loadout`** holds the run's owned skills and passives with their levels: up to 4 skill slots (the basic attack plus 3) and 4 passive slots, each item at levels 1–5. The run starts with the basic attack at level 1.
- **`LevelUpChoice`**: kind (`NewPassive`, `UpgradePassive`, `UpgradeSkill`, `Heal`, `Gold`; 3b adds `NewSkill`, 3c adds `Evolve`), the definition, and the level it moves from and to.
- **`LevelUpService.Generate(Loadout loadout, IReadOnlyList<PassiveDefinition> passivePool, System.Random random, List<LevelUpChoice> results)`** fills up to three choices:
  - The candidates are:
    - every owned skill below level 5;
    - every owned passive below level 5;
    - every unowned passive in the pool while a passive slot is free.
  - Three candidates are picked uniformly at random without repeats; fewer are offered if fewer exist.
  - With no candidates, the result is exactly Heal and Gold.
- **`LevelUpService.Apply(Loadout loadout, LevelUpChoice choice)`** updates the loadout. Heal and Gold change no loadout state; the run applies them.
- **Reroll (decided with the user, 2026-12-10):**
  - The run owns one free reroll. Using it redraws the current choices at random and spends it.
  - It guarantees nothing: the same cards may come back, which matters less as the pools grow.
  - It is unavailable while the choices are the fallback.
  - It is also unavailable while three or fewer candidates remain, because a redraw could only reshuffle the same cards. The button hides, and the reroll is not spent.

### 7.2 Passives and player stats

- **`PassiveDefinition`** (Core ScriptableObject): stable ID, name key, the stat it raises (`MaxHealth`, `MoveSpeed`, `Damage`, `PickupRadius`), and the bonus per level as a fraction.
  - Four assets: Vitality, Swiftness, Might, Magnet, with the values in Section 2.
  - Phase 3b replaces them with the real passives.
- **`PlayerStats`** (Core, plain C#): base values plus passive levels give the derived values.
  - **Derived values:** `MaxHealth`, `MoveSpeed`, `DamageMultiplier` and `PickupRadius`, each `base × (1 + Σ bonus × level)`.
  - **Base values:** max health 100, move speed 5, damage multiplier 1, pickup radius 1.5. Today they come from the player and pickup settings; shop upgrades join as a source in phase 5.
  - Recomputed when a passive level changes; raises `Changed`. Nothing derived is stored in an asset.
- **Applying stats:**
  - **Max health:** `PlayerHealth` gains `SetMaximum(float)`. When the maximum increases, current health increases by the same amount and never exceeds the new maximum (`TECHNICAL_DESIGN.md` Section 7.1). `Health` gains the matching core rule.
  - **Move speed:** `PlayerMovement` reads the move speed from the stats.
  - **Damage:** the skill tick context carries the damage multiplier; `MeleeArcBehaviour` multiplies its damage by it.
  - **Pickup radius:** `PickupSystem` reads the pickup radius from the stats instead of its settings. This closes the follow-up row "Pickup radius lives on `StageRoot`".

### 7.3 Skills gain levels

- `SkillInstance.Level` becomes settable by the loadout (levels 1–5).
- `MeleeArcBehaviour`'s Level 1–5 table takes the values in Section 2.
- **Card stat lines:** each skill behaviour describes a level as stat lines (a label key and a formatted value):
  - `MeleeArcBehaviour` lists Damage, Cooldown, Reach and Angle.
  - Each passive gives one line, for example "Max health +20%".
  - An upgrade card shows **only the lines that change**, as "13 → 15". A new item shows all its lines.
  - Up to five lines.

### 7.4 Level-up flow in the run

- **After tick step 8**, if the run is still `Playing` and `RunState.PendingLevelUps > 0`, and the level-up screen is not open:
  - add the `LevelUp` pause reason;
  - generate choices;
  - show the screen.
- **On a choice:**
  1. apply it (skill or passive level, Heal of 20% of max health, or 25 Run Gold);
  2. decrement `PendingLevelUps`;
  3. if more are pending, generate the next choices on the same screen; otherwise close the screen and remove `LevelUp`.
- **Interaction with pause and the run end:**
  - The run end takes precedence: no screen opens after the run ends.
  - The back action is ignored while `LevelUp` is active (already true in `PauseController`), and the pause button hides while paused.
  - Returning from the background preserves an open level-up and does not open the pause menu (already true).
- **Placement:** `LevelUpFlow` (Runtime) owns the loadout, the choices, the reroll state and the random source, and is ticked by `StageRoot` after the run tick. `RunSession` stays the gameplay tick.

### 7.5 Level-up screen

- **Layout:**
  - A full-screen dim overlay with the "Level Up!" title, three cards and the reroll button ("Reroll (1)"), shown only while a reroll remains and the choices are not the fallback.
  - Landscape: cards side by side. Portrait: stacked.
  - Inside the safe area; cards and buttons at least 48 dp.
- **Card:**
  - an icon placeholder (a coloured square: skill, passive, heal or gold);
  - the name;
  - "New" or "Lv 2 → 3";
  - up to five stat lines;
  - five level pips.
  - Sized so five lines of about 22 pt fit in both orientations.
- **Behaviour:**
  - Tapping a card chooses it; there is no confirm step.
  - The screen works at `Time.timeScale` 0 (uGUI buttons) and uses unscaled time if it animates.
  - Choices are not selectable for the first 0.3 s after the screen opens, so a tap meant for movement does not pick a card by accident (my call).

### 7.6 HUD layout, Run Gold and slots

The HUD follows the layout of comparable mobile survivor-likes (user's reference, 2026-12-10):

```
[II]              02:05                ● 25      <- pause · run timer · Run Gold
▓▓▓▓▓▓▓▓▓▓▓▓▓░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░  5 <- XP bar and level
[⚔][ ][ ][ ]                                     <- 4 active skill slots
[♥][ ][ ][ ]                                     <- 4 passive slots
```

- The **run timer** moves to the top row, centred, beside the pause button. It is no longer below the XP bar.
- **Run Gold** sits at the top right as a small gold circle and the amount.
- **Slots:** below the XP bar's left end:
  - a row of four active skill slots, then a row of four passive slots;
  - a filled slot shows the item's icon (a placeholder coloured square until 3b) with five small level pips; an empty slot shows an empty frame;
  - updates when the loadout changes, never every frame.
- **No kill counter:** the agreed HUD decision ("not shown: a kill counter") stands. The reference image has one.
- **Developer overlay:** it keeps its place below the XP bar on the right, clear of the slots.

#### Run Gold

- `RunState` gains `RunGold` and a `RunGoldChanged` event (`TECHNICAL_DESIGN.md` Section 5 names this event).
- **`RunGoldCounter`** (HUD):
  - a gold circle and the amount, at the top right;
  - updates immediately when Run Gold changes;
  - uses the allocation-free `SetText`;
  - shows nothing else (no coin objects or floating text).
- The whole HUD layout is shown in the Editor test for approval.

### 7.7 Localization

- **Table:** a tab-separated table (`key`, `English`, `Turkish`) in `Assets/_Project/Localization/strings.tsv`, loaded as a `TextAsset`.
- **`LocalizationService`** (Runtime, plain C#):
  - is created by `AppRoot` and exposed through `App.Services` to roots only;
  - provides `Get(key)` and `Format(key, args)`;
  - English only for now;
  - a missing key shows `#key#` in Editor and Dev builds and logs a warning.
- **`LocalizedText`** (component: TextMeshPro plus a key): roots and screens initialize it with the service.
- **Text to convert:** the pause screen's "Paused" and "Resume", the defeat overlay's "Defeated", plus every level-up screen and card text: the title, "New", "Lv {0} → {1}", the reroll label, the stat labels, the passive and skill names, Heal, Gold and the Run Gold label.
- No casing in code (`TECHNICAL_DESIGN.md` Section 12).

### 7.8 Developer tools

- **New row:** "Pending N", a "+1 Level" button (adds exactly the XP to the next level), and a read-only loadout summary, for example `Atk 3 · Vit 2 · Mag 1`.

### 7.9 Documentation

- **`TECHNICAL_DESIGN.md`:**
  - Section 7.2: the minimal `PlayerStats` (still not a framework).
  - Section 7.7: the implemented service, reroll and fallback.
  - Section 12: the table location.
  - Section 17: close the "Pickup radius on StageRoot", "Level-ups only accumulate" and "Pause screen text not localized" rows; add this slice's rulings and deferred findings.
- **`GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`:**
  - the level-up screen layout (cards, stat lines);
  - the basic attack's level values and the Heal/Gold amounts as [Open] starting values.

## 8. Testing and verification

**EditMode tests, written first.**

**`LevelUpService`:**
- offers up to three distinct choices;
- never offers a maxed item;
- stops offering unowned passives when the four slots are full, but still offers their upgrades;
- offers fewer than three when fewer remain;
- offers exactly Heal and Gold when nothing remains;
- `Apply` raises levels and fills slots;
- the same seed gives the same choices.

**Reroll:**
- available once per run;
- redraws the choices (repeats allowed);
- unavailable during the fallback;
- unavailable, and not spent, while three or fewer candidates remain.

**`PlayerStats`:**
- the derived values for each passive at levels 0–5;
- `Changed` is raised on a level change.

**Max health:**
- raising the maximum raises current health by the same amount, capped at the new maximum;
- a dead player stays dead.

**Flow:**
- a pending level opens the screen and pauses;
- choosing applies the effect and closes the screen, or offers the next pending level;
- no screen opens after the run ends, even with levels pending;
- Heal restores 20% of max health, capped; Gold adds 25 Run Gold.

**Skill levels:**
- `MeleeArcBehaviour` uses the Section 2 values per level and applies the damage multiplier.

**Localization:**
- the table parses, including tabs and empty Turkish cells;
- `Get` and `Format` work;
- a missing key returns the visible placeholder.

**Card lines:**
- an upgrade lists only the changed stats with "→";
- a new item lists all stats;
- at most five lines.

**Completion:** all EditMode tests pass, the compile is clean, and the Unity Console is clean.

**A. Unity Editor manual tests:**
- **HUD:**
  - pause, timer and Run Gold on the top row;
  - the XP bar below them;
  - two slot rows under the bar's left end, filling as items are chosen, with pips matching their levels.
- Gaining levels opens the screen. The game is frozen; cards show the name, "New" or "Lv a → b", the stat lines and the pips.
- Choosing applies the effect: the arc grows at level 3, a Swiftness pick makes the player visibly faster, Vitality raises the health bar's maximum.
- "+1 Level" several times queues screens one after another.
- Reroll works once.
- Maxing everything leads to Heal and Gold, and Gold updates the Run Gold counter.
- The back action does nothing on the screen.
- The cards fit in landscape (2400×1080) and in portrait.
- The Run Gold counter's placement looks right.

**B. Android device test:** needed for card readability and tap comfort in both orientations.

## 9. Left to the builder

- Exact file names, the enum layout and where `LevelUpFlow` lives.
- Card visuals (colours, fonts and spacing) within "five readable lines in both orientations".
- How the screen switches between the landscape and portrait card layouts (layout groups or anchors).
- Localization key naming (for example `levelup.title`, `stat.damage`, `passive.vitality.name`).
