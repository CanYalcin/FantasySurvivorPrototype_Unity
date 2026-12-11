# Skill Evolutions Implementation Plan (Phase 3c)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (the project default, CLAUDE.md) to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Three evolutions — Sword Swing → Blade Wave (Might), Gale Blade → Tempest (Swiftness), Orbiting Blades → Blade Halo (Expanse) — offered as level-up choices that replace the skill in its slot.

**Architecture:**
- **Data:** `SkillDefinition` gains an evolution passive and an evolved form.
- **Rules (Core):** `LevelUpService` offers `Evolve` choices, and `Loadout.ReplaceSkill` swaps the skill in place and remembers the evolved base skills.
- **Runtime:** `SkillSystem.Replace` swaps the instance in place and raises `Replaced`; `StageRoot` swaps the views.
- **Behaviours:** the existing ones gain optional configuration (a wave, a direction count, an outer ring). Each evolved form is a one-level asset of the same class.

**Tech Stack:** Unity 6000.3.11f1, C#, NUnit EditMode tests, Unity CLI.

**Spec:** `Docs/Specs/2026-12-11-evolutions-design.md`

## Global Constraints

**Process:**
- Work on branch `feature/evolutions`. Keep commits focused, stage explicitly with `.meta` files, and add no AI attribution lines.
- **No push and no PR until the user has answered all Editor and device tests and their fixes are done.**
- Never commit `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset` or the build-modified `ProjectSettings/ProjectSettings.asset`.

**Architecture rules:**
- Core ← Runtime ← DevTools.
- Behaviours hold only private serialized configuration.
- No allocations per frame.
- No evolution or modifier framework.

**Offering:**
- Evolve is a candidate when the skill is at level 5, has an `EvolvedForm`, and its `EvolutionPassive` is owned at any level.
- It has equal weight with no guarantee, and it is never automatic.
- Each passive serves at most one skill. Haste, Vitality and Magnet stay unpaired.

**Evolved skills:**
- `Loadout.EvolvedLevel = 6`. An evolved skill gets no upgrades and no second evolution, and its base skill is never offered or granted again.
- `MaxLevel` stays 5 for upgrades. `SkillInstance.Level` accepts up to 6.

**Pairs and forms** ([Open] values):

| Base | Passive | Evolved (id / key) |
|---|---|---|
| Sword Swing | Might | Blade Wave (`blade_wave` / `skill.blade_wave`) |
| Gale Blade | Swiftness | Tempest (`tempest` / `skill.tempest`) |
| Orbiting Blades | Expanse | Blade Halo (`blade_halo` / `skill.blade_halo`) |

- **Blade Wave:**
  - The swing is 20 damage, 1.0 s, reach 2.4, 150°.
  - Each swing also spawns a wave along the swing direction: 12 damage, speed 12, radius 0.6 (× area), range 8 (not scaled), `MaxHits = int.MaxValue`.
- **Tempest:** 22 damage, 1.5 s, pierce 10, `Directions = 4` (forward, +90°, backward, −90°), range 8, speed 10, radius 0.5.
- **Blade Halo:**
  - The inner ring is 4 blades, 10 damage, always active, orbit 1.8, blade 0.85, 240°/s.
  - The outer ring is 4 blades, 12 damage, orbit 3.0, blade 0.6, −200°/s (turning the opposite way).
  - Both rings share the 0.5 s per-enemy interval, and the inner ring is checked first.

**UI:**
- Evolution card: colour gold (1, 0.8, 0.25); label `levelup.evolution` "Evolution"; the evolved form's name, icon and every line of its `DescribeLevel(6)`; 5 pips in gold.
- HUD marker *(the builder's call, per the spec)*: an evolved skill's 5 slot pips turn gold, so no new scene objects are needed.

**New strings:**
- `levelup.evolution` Evolution;
- `skill.blade_wave` Blade Wave; `skill.tempest` Tempest; `skill.blade_halo` Blade Halo;
- `stat.wave` Wave; `stat.outer_ring` Outer ring.

**Commands** (run from the project root):
- `unity recompile`
- `unity command test run --mode editor [--filter X] --timeout 300`
- `unity command console status`
- `unity command script eval` output ends with a blank line: filter with `grep -v '^$'`, not `tail -1`.
- Make scene and asset edits only while play mode is stopped and the scene is clean.

## Review Focus

1. **Basic attack evolution:** after evolving, exactly one sword skill ticks (no double swings), the scene fan is retired, and the evolved view shows. Pinned in Task 2 (`EvolvingReplacesTheSkillInPlace`); views are checked in Task 6's play-mode step.
2. **Base skill coming back:** after evolving Gale Blade with a skill slot free, Gale Blade must never come back as a "New" card. Pinned in Task 1 (`EvolvedSkillIsNeverOfferedAgain`).
3. **Queued level-ups:** evolving during several pending level-ups leaves the next screen with fresh choices and no second evolution card for it. Pinned in Task 2 (`NextPendingLevelAfterAnEvolutionOffersNoEvolution`).
4. **Passive arriving late:** a skill at level 5 long before its passive arrives gets its evolution as soon as the passive is owned. Pinned in Task 1 (`EvolutionIsOfferedAtLevelFiveWithItsPassive`, passive added last).
5. **Developer shortcut with full slots:** evolve-ready with the passive slots full must refuse rather than half-apply. Pinned in Task 2 (`PrepareEvolutionRefusesWhenItsPassiveCannotBeAdded`).

---

### Task 1: Evolution rules (Core)

**Files** (paths under `Assets/_Project/`):
- Modify:
  - `Code/Core/Skills/SkillDefinition.cs` (`PassiveDefinition m_EvolutionPassive`, `SkillDefinition m_EvolvedForm`, exposed as `EvolutionPassive` and `EvolvedForm`);
  - `Code/Core/Progress/LevelUpChoice.cs` (`Evolve` appended to the kinds);
  - `Code/Core/Progress/Loadout.cs`;
  - `Code/Core/Progress/LevelUpService.cs`.
- Test: additions to `Tests/EditMode/LevelUpServiceTests.cs`.

**Interfaces — Produces:**
- `Loadout.EvolvedLevel` (const 6).
- `internal void Loadout.ReplaceSkill(SkillDefinition from, SkillDefinition to)`: keeps the slot index, sets `to`'s level to 6, remembers `from`, and raises `Changed`.
- `bool Loadout.WasEvolved(SkillDefinition baseSkill)`.
- `bool Loadout.IsEvolved(SkillDefinition skill)`, which means `SkillLevel(skill) == EvolvedLevel`.
- **Candidates:**
  - `Evolve(skill, 5 → 6)` when the conditions hold;
  - `UpgradeSkill` only below `MaxLevel`;
  - `NewSkill` skips `WasEvolved` skills.
- `Apply(Evolve)` calls `ReplaceSkill(choice.Skill, choice.Skill.EvolvedForm)`.

- [ ] **Step 1: Write the failing tests** (a test helper builds a base skill with a paired passive and an evolved form):
  - `EvolutionIsOfferedAtLevelFiveWithItsPassive`: the base skill at 5 and its passive added last → an `Evolve` candidate (5 → 6) appears.
  - `NoEvolutionWithoutItsPassive`, `NoEvolutionBelowLevelFive`, `NoEvolutionWithoutAnEvolvedForm`.
  - `EvolvedSkillIsNeverOfferedAgain`: after `Apply(Evolve)` with a slot free and the base skill in the pool, across 50 seeds there is no card for the evolved skill and no `NewSkill` for the base.
  - `ReplaceKeepsTheSlot`: the base skill at index 1 → the evolved skill at index 1; `Skills.Count` unchanged; `SkillLevel(evolved)` is 6.
  - `EvolutionHasEqualWeight`: with exactly 4 candidates (one of them Evolve), over 2000 seeded draws Evolve appears in 70–80% of them (expected 75%).
- [ ] **Step 2: Run** `--filter LevelUpServiceTests`. Expected: compile failure.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Add the evolution rules`.

### Task 2: Evolving in the run

**Files:**
- Modify:
  - `Code/Runtime/Skills/SkillSystem.cs`;
  - `Code/Runtime/Skills/SkillInstance.cs` (clamps to `Loadout.EvolvedLevel`);
  - `Code/Runtime/LevelUp/LevelUpFlow.cs`;
  - `Code/Runtime/StageRoot.cs`.
- Test: additions to `Tests/EditMode/LevelUpFlowTests.cs`.

**Interfaces — Produces:**
- `SkillInstance SkillSystem.Replace(SkillInstance old, SkillDefinition definition)`: swaps the instance at the same index and raises `event Action<SkillInstance, SkillInstance> Replaced(old, new)`, not `Added`.
- **`LevelUpFlow` applying `Evolve`:** calls `LevelUpService.Apply`, then `Skills.Replace` for the instance whose `Definition` is the base skill, then sets the new instance's level to 6.
- `IReadOnlyList<SkillDefinition> LevelUpFlow.EvolvableSkills`: the initial loadout skills plus the skill pool, where `EvolvedForm != null`.
- `bool LevelUpFlow.PrepareEvolution(SkillDefinition skill)`:
  - It refuses when the skill was evolved, when the skill is not owned and no skill slot is free, or when its passive is not owned and no passive slot is free.
  - Otherwise it brings the skill to 5 through `GrantSkill` and adds the passive at level 1 through the normal passive apply path (which updates the stats).
- `GrantSkill` also refuses `WasEvolved` skills.
- **`StageRoot`:**
  - keeps a `Dictionary<SkillInstance, GameObject>` of the views it created;
  - on `Replaced`, destroys the old instance's view, or deactivates the scene `MeleeArcView` when the old instance is the basic attack, then creates the new instance's view through the existing `CreateSkillView`.

- [ ] **Step 1: Write the failing tests:**
  - `EvolvingReplacesTheSkillInPlace`: the basic attack (Melee test arc) with an evolved form and Might; prepared, then the Evolve choice chosen. The instance count stays the same and index 0 is now the evolved definition at level 6. `Replaced` fires once and `Added` does not.
  - `NextPendingLevelAfterAnEvolutionOffersNoEvolution`: two pending levels; Evolve is chosen on the first → the second set has no `Evolve` and no card for the evolved skill.
  - `GrantRefusesAnEvolvedSkillAndItsBase`.
  - `PrepareEvolutionMakesItEligible`: after it, the skill is at 5 and the passive is owned, and the next level-up includes Evolve (with a small pool).
  - `PrepareEvolutionRefusesWhenItsPassiveCannotBeAdded`: four other passives owned → false; the skill level is unchanged.
- [ ] **Step 2: Run** `--filter LevelUpFlowTests`. Expected: compile failure.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Evolve skills in the run, swapping their views`.

### Task 3: Blade Wave

**Files:**
- Modify `Code/Runtime/Skills/Behaviours/MeleeArcBehaviour.cs`.
- Create the assets `Content/Skills/{BladeWave,BladeWaveBehaviour}.asset`. The behaviour has a one-level table (20, 1.0, 2.4, 150) and the wave settings. The definition's `ViewPrefab` is a `MeleeArcView` prefab: duplicate `TremorView.prefab` as `Prefabs/BladeWaveView.prefab` with the fade off and the basic attack's colour.
- Set `BasicAttack.asset`'s `EvolutionPassive` = Might and `EvolvedForm` = BladeWave.
- Test: additions to `Tests/EditMode/MeleeArcBehaviourTests.cs`.

**Interfaces — Produces:**
- **Optional wave fields:** `m_WaveDamage` (0 = no wave), `m_WaveSpeed` 12, `m_WaveRadius` 0.6, `m_WaveRange` 8, `m_WaveSprite`, `m_WaveColor`, `m_WaveSize`.
- On each swing, when `m_WaveDamage > 0` and `context.Projectiles != null`, spawn one projectile with:
  - direction = the swing direction, speed `m_WaveSpeed`;
  - radius and size × area;
  - range unscaled;
  - damage × Might;
  - `MaxHits = int.MaxValue`.
- `DescribeLevel` adds `stat.wave` "12" when the wave damage is above 0.

- [ ] **Step 1: Write the failing tests** (a wave-configured arc via `SerializedObject`):
  - `SwingLaunchesAWave`: with a real `ProjectileSystem`, the first swing at multipliers 1.5 / area 1.5 spawns one spec with damage 18, radius 0.9, range 8, `MaxHits == int.MaxValue`, and velocity along facing at 12.
  - `WaveHitsEveryEnemyOnItsPathOnce`: enemies at 1–7 in a line plus one at 8.9; tick the projectiles 2 s → each of the first seven loses 12 once; the last is untouched.
  - `NoWaveWithoutWaveDamage`: the default arc spawns nothing.
  - `BladeWaveDescribesItsWave`.
- [ ] **Step 2: Run** `--filter MeleeArcBehaviourTests`. Expected: compile failure / FAIL.
- [ ] **Step 3: Implement**, then create the assets through the Editor.
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Add the Blade Wave evolution`.

### Task 4: Tempest

**Files:**
- Modify `Code/Runtime/Skills/Behaviours/GaleBladeBehaviour.cs` (`Level.Backward` is replaced by `int Directions`, range 1–4, using only 1, 2 or 4).
- Assets:
  - `Content/Skills/GaleBladeBehaviour.asset`: re-enter Directions as 1, 1, 1, 2, 2.
  - Create `Content/Skills/{Tempest,TempestBehaviour}.asset` (one level: 22, 1.5, pierce 10, Directions 4).
  - Set `GaleBlade.asset`'s `EvolutionPassive` = Swiftness and `EvolvedForm` = Tempest.
- Test: update and add to `Tests/EditMode/ProjectileSkillTests.cs`.

**Firing:** directions are forward; then backward for 2; then +90° and −90° for 4. `stat.projectiles` shows Directions.

- [ ] **Step 1: Write the failing tests:**
  - `TempestFiresFourWays`: facing up → four specs along up, down, left and right, each with `MaxHits` 10 and damage 22.
  - Update `GaleBladeLevelFourAddsABackwardBlade` and `DescribesLevels` to the `Directions` field.
- [ ] **Step 2: Run** `--filter ProjectileSkillTests`. Expected: compile failure.
- [ ] **Step 3: Implement**, then update and create the assets.
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Add the Tempest evolution`.

### Task 5: Blade Halo

**Files:**
- Modify `Code/Runtime/Skills/Behaviours/OrbitingBladesBehaviour.cs` and `Code/Runtime/Skills/OrbitingBladesView.cs` (16 renderers; the outer ring is drawn when present).
- Create the assets `Content/Skills/{BladeHalo,BladeHaloBehaviour}.asset` (one level as in Global Constraints, plus the outer ring). `ViewPrefab` = the existing `OrbitingBladesView.prefab`.
- Set `OrbitingBlades.asset`'s `EvolutionPassive` = Expanse and `EvolvedForm` = BladeHalo.
- Test: additions to `Tests/EditMode/OrbitingBladesTests.cs`.

**Interfaces — Produces:**
- **Optional outer-ring fields:** `m_OuterBlades` (0 = none), `m_OuterDamage`, `m_OuterRadius`, `m_OuterBladeRadius`, `m_OuterDegreesPerSecond`.
- **`BladeSnapshot` gains** `OuterCount`, `OuterAngleRadians`, `OuterRadius` and `OuterBladeRadius`. The outer radii are × area.
- **Hits:** while active, an enemy is checked against the inner blades, then the outer ones. The first match applies that ring's damage × Might, and the shared next-hit time is set.
- **`DescribeLevel`** adds `stat.outer_ring` "4 × 12" when there is an outer ring.

- [ ] **Step 1: Write the failing tests** (a Halo-configured behaviour):
  - `OuterRingSitsAtItsOrbitAndTurnsTheOtherWay`: after ticks, `OuterRadius` is 3.0, and `OuterAngleRadians` decreases while `AngleRadians` increases.
  - `OuterRingHitsForItsDamage`: an enemy kept on outer blade 0 → it loses 12.
  - `EnemyOnBothRingsIsHitOncePerInterval`: an enemy placed where an inner and an outer blade overlap for 0.4 s → exactly one hit, for 10.
  - `BaseOrbitingBladesHaveNoOuterRing`: `OuterCount` is 0.
- [ ] **Step 2: Run** `--filter OrbitingBladesTests`. Expected: compile failure.
- [ ] **Step 3: Implement**, then create the assets.
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Add the Blade Halo evolution`.

### Task 6: Card, HUD, icons, strings and the developer shortcut

**Files:**
- Modify:
  - `Code/Runtime/UI/LevelUpCard.cs` (the `Evolve` case);
  - `Code/Runtime/UI/SlotRowsView.cs` (gold pips when the level is 6);
  - `Code/DevTools/DevToolsOverlay.cs`;
  - `Localization/strings.txt`.
- Create `Art/Icons/{BladeWave,Tempest,BladeHalo}.png` with a one-off Editor script in the style of the existing icons, and assign them.
- Test: the `IconTests` count includes the evolved forms (14 = 11 + 3 evolved, reached through each base skill's `EvolvedForm`).

**Developer overlay:** in the Skills tab, a row of "evolve <id>" buttons for `LevelUp.EvolvableSkills` calling `PrepareEvolution`. Cache the delegates as the existing buttons do, wrap rows of three, and include them in the width calculation.

- [ ] **Step 1: Write the failing test.** Extend `EveryOfferedItemHasAnIcon`: every base skill's `EvolvedForm` has an icon, and there are exactly 3 evolved forms.
- [ ] **Step 2: Run** `--filter IconTests`. Expected: FAIL.
- [ ] **Step 3: Implement** the card, the slot pips, the overlay row, the strings and the icons.
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Verify in play mode.** For each evolvable skill:
  1. use evolve-ready;
  2. level up until the evolution card shows (capture it);
  3. choose it.

  Then confirm through captures and probes:
  - one sword instance;
  - the scene fan is gone and the evolved fan swings with waves;
  - Tempest fires four ways;
  - Halo shows two rings;
  - the slot pips are gold;
  - the console is clean.
- [ ] **Step 6: Commit** `Show evolutions on the cards and HUD, with icons and a developer shortcut`.

### Task 7: Documentation and wrap-up

- [ ] **Step 1:** Update the documents and bump their versions:
  - **`GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`:**
    - three evolutions instead of two;
    - the pairs and the evolved forms;
    - equal offer weight;
    - no upgrades after evolving;
    - one passive per skill.

    This closes their evolution [Open] items.
  - **`TECHNICAL_DESIGN.md`:**
    - §7.6 and §7.7: evolution data, `Evolve`, replacement and views;
    - §7.9: the gold-pip marker;
    - §16: phase 3 lists three evolutions;
    - §17: rulings, plus closing the Gale Blade and Orbiting Blades evolution rows.
- [ ] **Step 2:** Run the whole suite, `console status` and a clean compile.
- [ ] **Step 3: Commit** `Record the phase 3c decisions in the design documents`.
- [ ] **Step 4:** Final whole-branch review on opus, then one fix pass.
- [ ] **Step 5:** Build the Android Dev APK (Stage only). Detect and verify the Redmi Note 8 Pro, then `adb install -r`.
- [ ] **Step 6:** Present the A and B tests. Push and open the PR only after the user's answers and fixes.
