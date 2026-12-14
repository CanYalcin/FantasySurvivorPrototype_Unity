# Skill Upgrades and the Hard Stage Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Six skills get an upgrade track with a rewarding fifth level, and Stage 2 becomes a hard stage that needs the permanent upgrades.

**Architecture:** An `UpgradeDefinition` may name a skill. `SkillSystem` gives every `SkillInstance` its own `UpgradeTotals`, applies the common effects to the tick context, and the behaviours read their special effects from it. `SkillEffectSystem` pools ice pits and explosion flashes. `StageDefinition` carries the victory reward and a hard flag.

**Tech Stack:** Unity 6000.3.11f1, C#, uGUI, TextMeshPro, NUnit EditMode tests, the Unity CLI.

**Spec:** `Docs/Specs/2026-12-14-skill-upgrades-design.md`

## Global Constraints

- Assemblies: Core ← Runtime ← DevTools. Behaviours stay stateless assets; per-skill data lives in the state object.
- The table and prices of the spec's Section 2 are binding: 50, 100, 175, 275, 600 per skill.
- `damage × (1 + skill %) × (1 + permanent %) × (1 + passives %)`; cooldowns and areas likewise.
- Upgrade effects are appended to the `UpgradeEffect` enum, never inserted: assets store the order.
- No per-frame allocations once warm in the new paths. `///` summaries cite `TECHNICAL_DESIGN.md` sections. Text from `strings.txt`.
- Recompile with `unity recompile`, stop on any `error` line; then `unity command test run --mode editor --timeout 300`.
- Paths are relative to `Assets/_Project/`. Never commit `LiberationSans SDF - Fallback.asset` or the build-modified `ProjectSettings/ProjectSettings.asset`.

## Review Focus

1. **A skill evolves in the run:** its upgrade stays. Pinned in Task 2 (`AnEvolvedSkillKeepsItsUpgrades`).
2. **A pit under an enemy that the shard slowed for longer:** the longer slow is not cut. Pinned in Task 3 (`AnEqualSlowNeverShortensALongerOne`).
3. **A boomerang blade whose player ran away or stands still at the turn:** it ends, it never flies forever. Pinned in Task 3 (`AReturningBladeEndsAtThePlayer`).
4. **Skill upgrades must not leak into the player's own totals** (damage, area). Pinned in Task 1 (`SkillUpgradesDoNotCountForThePlayer`).
5. **A victory on Stage 2 pays 300, on Stage 1 100,** also after an abandoned won run. Pinned in Task 4 (`TheVictoryRewardComesFromTheStage`).

---

### Task 1: The definitions and totals per skill

**Files:** Modify `Code/Core/Progress/UpgradeDefinition.cs`, `UpgradeText.cs`, `Code/Runtime/Services/ProgressionService.cs`, `Localization/strings.txt`, `Content/ContentCatalog.asset`; create six assets in `Content/Upgrades/`. Tests: `UpgradeTests.cs`, `ProgressionServiceTests.cs`, `UpgradesScreenTests.cs`.

**Interfaces (produces):** effects `SkillDamagePercent, SkillCooldownPercent, SkillAreaPercent, SwingAngle, FullCircle, BurnChancePercent, BurnDamagePercent, BlastRadius, SlowSeconds, SlowPercent, IcePit, Pierce, RangePercent, Boomerang, Aftershock, HitIntervalPercent, BladeSizePercent, BladeBurst`; `UpgradeGroup.Skill`; `UpgradeDefinition.Skill` (`SkillDefinition`, null for the other groups); `ProgressionService.Totals(SkillDefinition skill = null)`.

- [ ] **Step 1: Failing tests:** the shipped table (effects, amounts, prices, skills); `SkillUpgradesDoNotCountForThePlayer`; a text for every effect.
- [ ] **Step 2: Recompile**, expect errors. **Step 3: Implement.** **Step 4: Run the suite.** **Step 5: Commit** "Add the skill upgrade definitions".

### Task 2: Upgrades reach the skills

**Files:** Modify `Code/Runtime/Skills/SkillSystem.cs`, `SkillInstance.cs`, `SkillTickContext.cs`, `MeleeArcView.cs`, `Behaviours/MeleeArcBehaviour.cs`, `FireballBehaviour.cs`, `IcicleShardBehaviour.cs`, `GaleBladeBehaviour.cs`, `TremorBehaviour.cs`, `OrbitingBladesBehaviour.cs`, `Code/Runtime/StageRoot.cs`. Tests: create `SkillUpgradeTests.cs`.

**Interfaces (produces):** `SkillSystem.UpgradesFor` (`Func<SkillDefinition, UpgradeTotals>`), `SkillInstance.Upgrades`, `SkillTickContext.Upgrades`; on `ProjectileSpec`: `bool Returns`, `float PitRadius`, `float PitSeconds`.

- [ ] **Step 1: Failing tests** in `SkillUpgradeTests`, one per effect of the table with the exact numbers (for example Fireball level 1 with everything: damage 12 × 1.2, burn chance 0.4, burn 2 × 1.2 × 1.3, blast 0.5), plus `TheGroupsMultiply`, `AnEvolvedSkillKeepsItsUpgrades`, `EveryFourthSwingIsAFullCircle`, `TheAftershockHitsWiderWithHalfTheDamageAndNoStun`, `TheBurstSweepsTheInnerRingOut`.
- [ ] **Step 2: Recompile**, expect errors. **Step 3: Implement.** Constants: aftershock 0.4 s, +1.5 units, half damage; burst 1 s of every 4 s, up to 2.2 × the orbit. **Step 4: Run the suite.** **Step 5: Commit** "Apply the skill upgrades to the skills".

### Task 3: Boomerang, ice pits and explosions

**Files:** Create `Code/Runtime/Projectiles/SkillEffectSystem.cs`, `SkillEffect.cs`, `Prefabs/SkillEffect.prefab`, `Tests/EditMode/SkillEffectSystemTests.cs`. Modify `ProjectileSystem.cs`, `Projectile.cs`, `Enemy.cs`, `RunSession.cs`, `StageRoot.cs`, `Scenes/Stage.unity`; test `ProjectileSystemTests.cs`, `EnemyStatusTests.cs`.

**Interfaces (produces):** `SkillEffectSystem(SkillEffect prefab, Transform container)` with `AddPit(Vector2 centre, float radius, float seconds, float slowFactor, float runTime)`, `Flash(Vector2 centre, float radius)`, `Tick(EnemySystem enemies, float runTime, float deltaTime)`, `int PitCount`; `ProjectileSystem.Tick(EnemySystem, float runTime, float deltaTime, Vector2 player = default)`.

- [ ] **Step 1: Failing tests:** `AReturningBladeHitsAgainOnItsWayBack`, `AReturningBladeEndsAtThePlayer`, `ABladeWithoutHitsLeftDoesNotReturn`; `AHitLeavesAPitThatSlows`, `AHitInsideAPitRenewsIt`, `TheOldestOfNinePitsGoes`, `APitEndsAfterItsTime`, `BossesAreSlowedHalfAsMuch`, `AnExplosionFlashes`, `TickAllocatesNothingOnceWarm`; `AnEqualSlowNeverShortensALongerOne`.
- [ ] **Step 2: Recompile**, expect errors. **Step 3: Implement.** Pits under the enemies (sorting order −5). **Step 4: Run the suite.** **Step 5: Commit** "Add the boomerang, ice pits and explosion visuals".

### Task 4: The Skills tab and the hard stage

**Files:** Modify `Code/Runtime/UI/Menu/UpgradesScreen.cs`, `StageCard.cs`, `Code/Core/Stages/StageDefinition.cs`, `Code/Core/Progress/EconomyConfig.cs`, `Code/Runtime/RunSession.cs`, `StageRoot.cs`, `Scenes/Menu.unity`, the stage assets, `strings.txt`. Tests: `UpgradesScreenTests.cs`, `MenuTests.cs`, `MenuSceneTests.cs`, `StageBossEncounterTests.cs`, `ProfileDataTests.cs`.

**Interfaces (produces):** `StageDefinition.VictoryReward`, `StageDefinition.IsHard`; `RunSession.Summarize(float bossTime, int victoryReward)`.

- [ ] **Step 1: Failing tests:** six cards in the Skills tab that stay on the screen in all six sizes; `AHardStageIsRedAndSaysSo`; `TheVictoryRewardComesFromTheStage`; Stage 2 pays 300.
- [ ] **Step 2: Recompile**, expect errors. **Step 3: Implement and build the scene.** **Step 4: Run the suite, look at both screens in both orientations.** **Step 5: Commit** "Open the Skills tab and mark the hard stage".

### Task 5: Tune Stage 2, documents and final checks

- [ ] **Step 1: Measure** with the play-mode bot: Stage 1 without upgrades (known from 5c), Stage 2 with every upgrade at two or three pairs of factors, Stage 2 without any. Choose the factors so that the health lost per second, relative to the maximum, matches. Measure the time nearby enemies are stunned with Tremor at its strongest.
- [ ] **Step 2: Look at every fifth level** in play mode.
- [ ] **Step 3: Update the documents** named in Section 10 of the spec.
- [ ] **Step 4: Compile with the Tester profile**, return to Dev, run the whole suite and read the console. **Step 5: Commit.**
