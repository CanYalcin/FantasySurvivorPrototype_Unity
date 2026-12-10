# Acquired Skills Part 1 Implementation Plan (Phase 3b-1)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (the project default, CLAUDE.md) to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fireball, Icicle Shard and Gale Blade as acquirable skills, together with the pooled projectile system and the burn, slow and stun statuses they need. The level-up screen offers the new skills while a skill slot is free.

**Architecture:**
- **Statuses** are per-enemy state in `Enemy`. They are applied through `EnemySystem` and updated in the enemy's own tick.
- **`ProjectileSystem`** (Runtime) is pooled and ticked by `RunSession` in step 5. Its hit test is a relative swept segment-versus-circle test against the enemy registry, so a projectile and an enemy that cross each other within one frame still meet.
- **The three skills** are stateless `SkillTickBehaviour` assets. They spawn projectiles from a `ProjectileSpec` that already carries the Might multiplier.
- **Level-up** gains a `NewSkill` choice fed by a skill pool in `ContentCatalog`.

**Tech Stack:** Unity 6000.3.11f1, C#, NUnit EditMode tests, Unity CLI.

**Spec:** `Docs/Specs/2026-12-10-skills-projectiles-design.md`

## Global Constraints

**Process:**
- Work on branch `feature/skills-projectiles`. Keep commits focused, stage explicitly with `.meta` files, and add no AI attribution lines.
- **No push and no PR until the user has answered all Editor and device tests and their fixes are done.**
- Never commit `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset`.

**Architecture rules:**
- Core ← Runtime ← DevTools.
- Behaviours keep only private serialized configuration; per-instance state lives in `CreateState()`. `StatelessBehaviourRulesTests` enforces this.
- No allocations per frame once warm.
- Projectiles ignore obstacles.
- No generic status framework.
- Keep the `///` summaries that cite TECHNICAL_DESIGN sections.

**Projectiles:**
- `MaxHits` is the total number of enemies a projectile can hit. A non-piercing projectile has 1; "pierces N" means `MaxHits = N`.
- Fireball and Icicle Shard fly straight at where their target was when fired. A shot that misses despawns after travelling 10 units. Gale Blade has a range of 8.

**Status rules:**
- Burn ticks every 0.5 s. The first tick lands 0.5 s after it is applied, and each tick deals rate × 0.5.
- Re-burning replaces the rate and end time but keeps the tick schedule. Burns never stack. Burn ticks do not flash.
- A slow at least as strong as the active one replaces it (factor and end time). A weaker slow is ignored while the stronger one lasts.
- A stunned enemy neither moves nor deals contact damage.
- **Tint priority:** hit flash (white) > stun grey (0.6, 0.6, 0.6) > slow pale blue (0.55, 0.8, 1) > burn orange (1, 0.55, 0.2) > the definition's tint.

**Damage:**
- Might scales all skill damage: direct hits, explosions and burn.
- The burn rate is fixed when the burn is applied.
- `ProjectileSystem` rolls the burn chance on every hit with its own `System.Random`. The impact and each explosion victim roll independently (user decision). A burn applies at the spec's rate and duration.
- **Fireball level 5 explosion:** it goes off only on a hit. Every *other* living enemy whose centre is within 1.2 of the impact point takes half the fireball's damage once and rolls the burn chance.

**Targeting:**
- Fireball and Icicle Shard target living enemies within 9 units. With no target they do not fire, and the cooldown stays ready.
- Gale Blade always fires along the facing direction.
- Fireball's second ball goes at the next nearest enemy, or at the same enemy if only one exists.
- Icicle Shard picks distinct random targets, and repeats targets only when fewer enemies than shards exist.

**Level tables** ([Open] starting values). Fireball: speed 9, radius 0.3. Icicle Shard: speed 11, radius 0.2. Gale Blade: speed 10, radius 0.5.

**Fireball**

| Level | Damage | Cooldown | Balls | Burn chance | Burn rate | Burn duration | Explosion |
|---|---|---|---|---|---|---|---|
| 1 | 12 | 1.4 | 1 | 0.30 | 2/s | 3 s | 0 |
| 2 | 15 | 1.4 | 1 | 0.30 | 2/s | 3 s | 0 |
| 3 | 15 | 1.4 | 2 | 0.30 | 2/s | 3 s | 0 |
| 4 | 15 | 1.4 | 2 | 0.45 | 3/s | 3 s | 0 |
| 5 | 15 | 1.4 | 2 | 0.45 | 3/s | 3 s | 1.2 |

**Icicle Shard**

| Level | Damage | Cooldown | Shards | Slow | Slow duration |
|---|---|---|---|---|---|
| 1 | 6 | 1.6 | 2 | 0.30 | 1.5 s |
| 2 | 6 | 1.6 | 3 | 0.30 | 1.5 s |
| 3 | 6 | 1.6 | 3 | 0.40 | 2 s |
| 4 | 9 | 1.6 | 3 | 0.40 | 2 s |
| 5 | 9 | 1.6 | 4 | 0.40 | 2 s |

**Gale Blade**

| Level | Damage | Cooldown | Pierce | Backward blade |
|---|---|---|---|---|
| 1 | 10 | 1.5 | 3 | no |
| 2 | 10 | 1.5 | 5 | no |
| 3 | 14 | 1.5 | 5 | no |
| 4 | 14 | 1.5 | 5 | yes |
| 5 | 18 | 1.5 | 8 | yes |

- Each behaviour's code defaults equal its table, so tests use `ScriptableObject.CreateInstance` with no setup.
- Vitality becomes +15% per level (asset value 0.15).

**Commands** (run from the project root):
- `unity recompile`
- `unity command test run --mode editor [--filter <single partial name>] --timeout 300`
- `unity command console status` (expect `consoleErrors: 0`)
- Before test runs, check the scene is not dirty and play mode is stopped. Edit scenes and assets through the running Editor with targeted saves.

## Review Focus

1. **Dead enemies:** a projectile meeting an enemy that was killed earlier in the same frame (dead, awaiting removal) must neither spend a hit nor stop. Pinned in Task 2 (`DeadEnemiesAreIgnored`).
2. **Burn kills:** a burn that kills must lead to exactly one removal with its XP and kill event, like any other death. Pinned in Task 1 (`BurnCanKillAndTheKillIsResolvedOnce`).
3. **Pooled enemies:** an enemy returned to the pool while burning, slowed or stunned must come back clean. Pinned in Task 1 (`RespawnedEnemyHasNoStatus`).
4. **Range limit:** a projectile that reaches its range part-way through a frame must not hit an enemy beyond that range. Pinned in Task 2 (`DoesNotHitBeyondItsRange`).
5. **Full slots:** with four skills owned, no new-skill card appears and the developer grant refuses a fifth. Pinned in Task 4 (`NoNewSkillWhenSkillSlotsAreFull`, `GrantRefusesANewSkillWhenSlotsAreFull`).

---

### Task 1: Enemy status effects

**Files** (paths under `Assets/_Project/`):
- Modify `Code/Runtime/Enemies/Enemy.cs`, `Code/Runtime/Enemies/EnemySystem.cs`, `Code/Runtime/Enemies/Behaviours/ChaseBehaviour.cs`.
- Test `Tests/EditMode/EnemyStatusTests.cs`.

**Interfaces — Produces:**
- `EnemySystem.ApplyBurn(Enemy, float damagePerSecond, float duration, float runTime)`, `ApplySlow(Enemy, float factor, float duration, float runTime)` and `ApplyStun(Enemy, float duration, float runTime)`. All three ignore inactive, despawning and dead enemies.
- `Enemy.MoveSpeedMultiplier`: 0 while stunned, `1 − slow` while slowed, otherwise 1.
- `Enemy.PreviousPosition`: the position at the start of the enemy's last tick, or the spawn position.
- `Enemy.IsStunned`, `IsSlowed`, `IsBurning`.
- `internal float Enemy.TakeDamage(float damage, float runTime, bool flash = true)`.

**How it works:**
- At the start of `Enemy.Tick`, in this order:
  1. record `PreviousPosition`;
  2. expire statuses whose end time has passed;
  3. deal due burn ticks with `flash: false`;
  4. refresh the tint.
- Then the existing death check runs. A stunned enemy returns before its behaviour and before contact damage.
- `Initialize` and `ResetForPool` clear every status.
- `ChaseBehaviour` multiplies `MoveSpeed` by `enemy.MoveSpeedMultiplier`.

- [ ] **Step 1: Write the failing tests.** Use enemies with 100 health, a `SpriteRenderer` on the prefab, and `TestStillBehaviour`, or the Content `ChaseBehaviour` for movement.
  - `BurnTicksEveryHalfSecondForItsDuration`: rate 2 for 3 s applied at 0. After ticking to 3.0 the enemy has taken 6 damage; still 6 at 3.5.
  - `ReburningRefreshesWithoutStacking`: a second burn at 2.0 → total 10 by 5.0, never more than 1 damage per tick.
  - `BurnTicksDoNotFlash`: the renderer shows burn orange, not white, right after a tick.
  - `BurnCanKillAndTheKillIsResolvedOnce`: 1 health, rate 4 → `IsDead` after 0.5 s; `RemoveDead` calls back once.
  - `StrongestSlowWins`: 0.3/1.5 s, then 0.2/5 s → multiplier 0.7; then 0.4/2 s → 0.6; after expiry → 1.
  - `StunStopsMovementAndContactDamage`: a chasing enemy 3 units away with contact damage, stunned 0.5 s, does not move and deals no damage. It moves after expiry.
  - `ChaseSpeedFollowsTheSlow`: with slow 0.5, one tick moves half the normal step.
  - `TintFollowsStatusPriority`: burn + slow → pale blue; + stun → grey; a hit → white, then back to grey after the flash.
  - `RespawnedEnemyHasNoStatus`.
  - `StatusTickAllocatesNothingOnceWarm`: `Is.Not.AllocatingGCMemory()`.
- [ ] **Step 2: Run** `--filter EnemyStatusTests`. Expected: compile failure.
- [ ] **Step 3: Implement** as above.
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS (all earlier tests still green).
- [ ] **Step 5: Commit** `Add burn, slow and stun statuses to enemies`.

### Task 2: Projectile system

**Files:**
- Create `Code/Runtime/Projectiles/ProjectileSpec.cs`, `Code/Runtime/Projectiles/Projectile.cs`, `Code/Runtime/Projectiles/ProjectileSystem.cs`.
- Modify `Code/Runtime/RunSession.cs` and `Code/Runtime/Skills/SkillTickContext.cs`.
- Test `Tests/EditMode/ProjectileSystemTests.cs`.

**Interfaces:**
- **Consumes:** Task 1's status API and `Enemy.PreviousPosition`.
- **Produces:**
  - `struct ProjectileSpec`, with public fields: `Vector2 Position, Velocity`; `float Radius, Damage, Range`; `int MaxHits`; `float BurnChance, BurnDps, BurnDuration, SlowFactor, SlowDuration, ExplosionRadius`; `Sprite Sprite`; `Color Color`; `Vector2 Size`.
  - `ProjectileSystem(Projectile prefab, Transform container, System.Random random)`, with:
    - `Projectile Spawn(in ProjectileSpec spec)`;
    - `void Tick(EnemySystem enemies, float runTime, float deltaTime)`;
    - `IReadOnlyList<Projectile> ActiveProjectiles`, `ActiveCount`, `PooledCount`.
  - `Projectile.Position`.
  - `RunSession(..., StageWorld world = null, ProjectileSystem projectiles = null)` with a `Projectiles` property, ticked in step 5 between skills and pickups.
  - `SkillTickContext(..., float damageMultiplier = 1f, ProjectileSystem projectiles = null, System.Random random = null)` with `Projectiles` and `Random`. `RunSession` passes its projectiles and one `new System.Random()` that it owns.

**Algorithm (`Tick`):** for each active projectile, iterating backwards with swap-remove:
1. Clip the step to the remaining range: `step = velocity × min(dt, remaining / speed)`, giving the segment `P0 → P1`.
2. For each living enemy not yet in the projectile's hit set, test the relative segment `(P0 − enemy.PreviousPosition) → (P1 − enemy.Position)`. If its closest distance to the origin is ≤ projectile radius + enemy `CollisionRadius`, record `(t, enemy)` in a reusable list. `t` is the clamped segment parameter.
3. Insertion-sort the hits by `t`. In that order, until `MaxHits` is reached:
   - damage the enemy through `ApplyDamage`;
   - if it is still alive, apply the burn when `BurnDps > 0` and a roll succeeds (`random.NextDouble() < BurnChance`), and the slow when `SlowFactor > 0`;
   - add it to the hit set.
4. On the hit that uses the last of `MaxHits`:
   - set the impact point to `P0 + t (P1 − P0)`;
   - if `ExplosionRadius > 0`, damage every other living enemy whose centre is within that radius for `Damage × 0.5`, and give each survivor its own burn roll;
   - despawn the projectile.
5. Otherwise move the projectile to `P1`, and despawn it once its travelled distance reaches `Range`.

**Pooling and visuals:**
- Pool as `EnemySystem` does: default 64, max 256.
- `Spawn` clears the hit set and travelled distance, sets sprite, colour, scale (`Size`) and rotation (the velocity angle), and positions the projectile.
- Add a `shortcut:` comment that a recycled enemy is not re-hit by the same projectile.

- [ ] **Step 1: Write the failing tests:**
  - `HitsAnEnemyOnItsPath`: speed 5 along +x, enemy at (2, 0), 30 frames → 1 hit with damage.
  - `FastProjectileDoesNotTunnel`: one 3-unit step over an enemy at (1.5, 0).
  - `MeetsAnEnemyComingTowardsIt`: the enemy's `PreviousPosition` is ahead of `P0` and its `Position` behind `P1` after the enemy tick → hit.
  - `NonPiercingStopsAtFirstHit`: two enemies in a line → only the nearer is hit; projectile despawned.
  - `PiercesUpToMaxHitsAndNeverTwice`: `MaxHits` 3, four enemies in a line → the first three hit once each, the fourth untouched. Run extra frames with an enemy kept on the path to confirm no second hit.
  - `DespawnsAtItsRange`: no enemies, range 10 → despawned once 10 units are travelled, and `PooledCount` rose.
  - `DoesNotHitBeyondItsRange`: range 2, enemy at (2.6, 0), radius 0.2 → never hit.
  - `DeadEnemiesAreIgnored`: a dead enemy in front of a live one → the live one is hit with `MaxHits` 1.
  - `ReusedProjectileComesBackClean`: spawn, hit, despawn, spawn again → can hit the same enemy; travelled distance is 0.
  - `ExplosionHitsOthersOnceForHalfDamage`: damage 20, radius 1.2, a target plus one enemy 1 unit and one 2 units from the impact → target −20, near −10, far −0.
  - `AppliesBurnAndSlowOnHit`: burn chance 1 → burning; burn chance 0 → not burning; slow always applies.
  - `ExplosionVictimsRollBurnIndependently`: chance 1 → every survivor in the radius burns; chance 0 → none does.
  - `ProjectileTickAllocatesNothingOnceWarm`.
- [ ] **Step 2: Run** `--filter ProjectileSystemTests`. Expected: compile failure.
- [ ] **Step 3: Implement**; wire step 5 into `RunSession` and update its remarks (tick order now includes 5).
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Add the pooled projectile system with swept hits, pierce and explosions`.

### Task 3: Fireball, Icicle Shard and Gale Blade

**Files:**
- Create:
  - `Code/Runtime/Skills/SkillTargeting.cs`;
  - `Code/Runtime/Skills/Behaviours/FireballBehaviour.cs`, `IcicleShardBehaviour.cs`, `GaleBladeBehaviour.cs`;
  - assets `Content/Skills/{Fireball,IcicleShard,GaleBlade}.asset` (`SkillDefinition`, ids `fireball`, `icicle_shard`, `gale_blade`);
  - their behaviour assets.
- Modify `Localization/strings.txt`.
- Test `Tests/EditMode/ProjectileSkillTests.cs`.

**Interfaces:**
- **Consumes:** `ProjectileSystem.Spawn(in ProjectileSpec)`, `SkillTickContext.Projectiles`, `.Random` and `.DamageMultiplier` (Task 2).
- **Produces:**
  - `static Enemy SkillTargeting.Nearest(IReadOnlyList<Enemy> enemies, Vector2 from, float range, Enemy exclude = null)`, which ignores dead enemies;
  - `static int SkillTargeting.InRange(IReadOnlyList<Enemy> enemies, Vector2 from, float range, List<Enemy> results)`;
  - each behaviour's public `Level GetLevel(int level)` and `DescribeLevel` (see below).

**Behaviour rules:**
- Each behaviour serializes its level table (defaults per Global Constraints), its speed, radius and ranges, and its look: `Sprite`, `Color` and `Size`.
- State holds `NextFireTime`. Fire when `RunTime ≥ NextFireTime` and a target exists (Gale Blade always fires), then set `NextFireTime = RunTime + Cooldown`.
- Direction is towards the target. If the target sits exactly on the player, use the facing direction.
- Damage and burn rate are multiplied by `DamageMultiplier` at spawn. The burn chance is passed through and rolled on hit.

**Stat lines** (≤ 5, invariant culture; the burn and slow formats include their parentheses):

| Skill | Lines |
|---|---|
| Fireball | `stat.damage` "12", `stat.cooldown` "1.4 s", `stat.projectiles` "1", `stat.burn` "30% (2/s, 3 s)", and `stat.explosion` "1.2" only when > 0 |
| Icicle Shard | `stat.damage`, `stat.cooldown`, `stat.projectiles`, `stat.slow` "30% (1.5 s)" |
| Gale Blade | `stat.damage`, `stat.cooldown`, `stat.pierce` "3", `stat.projectiles` "1" or "2", `stat.range` "8" |

**New strings** (English column):
- `stat.projectiles` Projectiles; `stat.burn` Burn; `stat.slow` Slow; `stat.pierce` Pierce; `stat.range` Range; `stat.explosion` Explosion;
- `skill.fireball` Fireball; `skill.icicle_shard` Icicle Shard; `skill.gale_blade` Gale Blade.

- [ ] **Step 1: Write the failing tests** (seeded `System.Random(1)`, real `ProjectileSystem`):
  - `FireballTargetsTheNearestEnemyInRange`: enemies at 3 and 6 → one projectile whose velocity points at the nearer one.
  - `FireballHoldsFireWithoutATarget`: none, or only one beyond 9 → no projectile.
  - `FiresAsSoonAsATargetAppears`: an enemy spawned later → fires on that frame.
  - `FireballLevelThreeFiresAtTwoTargets` and `...SameTargetWhenAlone`.
  - `FireballSpecCarriesItsBurn`: level 1 with multiplier 1.5 → `BurnChance` 0.3, `BurnDps` 3, `BurnDuration` 3.
  - `FireballLevelFiveCarriesTheExplosion`.
  - `IcicleShardPicksDistinctTargets`: 5 enemies, level 1 → 2 projectiles towards 2 different enemies.
  - `IcicleShardRepeatsOnlyWhenTooFewTargets`: 1 enemy, level 5 → 4 projectiles at it.
  - `GaleBladeAlwaysFiresForwardAndPierces`: no enemies → 1 projectile along the facing direction with `MaxHits` 3 and range 8.
  - `GaleBladeLevelFourAddsABackwardBlade`.
  - `SkillDamageScalesWithMight`: multiplier 1.5 → Fireball spec damage 18.
  - `RespectsCooldown`: no second shot before 1.4 s.
  - `DescribesLevels`: Fireball L1 and L5 lines as specified; Gale Blade L4 projectiles "2".
- [ ] **Step 2: Run** `--filter ProjectileSkillTests`. Expected: compile failure.
- [ ] **Step 3: Implement**, then create the assets through the Editor with the defaults.
  - **Looks:** use the project's existing placeholder sprite, the one enemies use.
  - **Fireball:** orange (1, 0.5, 0.15), size 0.6.
  - **Icicle Shard:** pale blue (0.7, 0.9, 1), size 0.5 × 0.25.
  - **Gale Blade:** white at 0.85 alpha, size 0.35 × 1.2, stretched across its direction.
  - Add the strings.
- [ ] **Step 4: Run** the filter, then the whole suite (`StatelessBehaviourRulesTests` included). Expected: PASS.
- [ ] **Step 5: Commit** `Add the Fireball, Icicle Shard and Gale Blade skills`.

### Task 4: New skills on level-up

**Files:**
- Modify:
  - `Code/Core/Progress/LevelUpChoice.cs` (`NewSkill` first in the enum);
  - `Code/Core/Progress/LevelUpService.cs`;
  - `Code/Core/ContentCatalog.cs` (`SkillDefinition[] m_Skills`, "The acquirable skills offered on level-up", exposed as `Skills`; assign the three assets);
  - `Code/Runtime/LevelUp/LevelUpFlow.cs`, `Code/Runtime/UI/LevelUpCard.cs`.
- Tests: additions to `Tests/EditMode/LevelUpServiceTests.cs` and `LevelUpFlowTests.cs`. Update existing call sites with an empty skill pool.

**Interfaces — Produces:**
- `LevelUpService.CountCandidates(Loadout, IReadOnlyList<SkillDefinition> skillPool, IReadOnlyList<PassiveDefinition> passivePool)`.
- `LevelUpService.Generate(Loadout, IReadOnlyList<SkillDefinition> skillPool, IReadOnlyList<PassiveDefinition> passivePool, System.Random, List<LevelUpChoice>)`.
- **Candidates:** upgrades of owned skills, then unowned pool skills as `NewSkill` (0 → 1) while `Skills.Count < SkillSlots`, then passives as today.
- `Apply(NewSkill)` → `SetSkillLevel(skill, 1)`.
- `LevelUpFlow(run, pause, loadout, stats, IReadOnlyList<SkillDefinition> skillPool, IReadOnlyList<PassiveDefinition> passivePool, economy, seed)`:
  - applying `NewSkill` also calls `m_Run.Skills.Add(choice.Skill)`;
  - `IReadOnlyList<SkillDefinition> SkillPool`;
  - `bool GrantSkill(SkillDefinition skill)`: for developer tools. It applies `NewSkill` or `UpgradeSkill` through the same apply path and returns false when the skill is maxed or no slot is free.
- **Card:** `NewSkill` shows the skill colour, name, "levelup.new", every line of `DescribeLevel(1)`, and 1 pip.

- [ ] **Step 1: Write the failing tests:**
  - `OffersNewSkillsWhileASkillSlotIsFree`;
  - `NoNewSkillWhenSkillSlotsAreFull`: four owned skills plus a fifth in the pool → never offered;
  - `ApplyingANewSkillAddsItAtLevelOne`.
  - Flow tests:
    - `ChoosingANewSkillAddsItToTheRun`: `Skills.Instances` grows; the loadout level is 1;
    - `GrantAddsThenLevelsASkill`;
    - `GrantRefusesANewSkillWhenSlotsAreFull`.
  - The card's `NewSkill` case is a display-only switch branch with no existing card tests. Verify it in Task 5's play-mode check instead of a test.
- [ ] **Step 2: Run** `--filter LevelUp`. Expected: compile failure.
- [ ] **Step 3: Implement**; update the `StageRoot` call to pass `App.Services.ContentCatalog.Skills`.
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Offer the new skills on level-up`.

### Task 5: Stage wiring, Vitality and the developer Skills tab

**Files:**
- Create the prefab `Prefabs/Projectile.prefab` (`SpriteRenderer` + `Projectile`, sorting order one above the enemy prefab's).
- Modify:
  - `Code/Runtime/StageRoot.cs` (`m_ProjectilePrefab` and `m_ProjectileContainer`, both required; the `ProjectileSystem`, with its own `new System.Random()`, is passed to `RunSession`);
  - `Scenes/Stage.unity` (a `Projectiles` container and the references);
  - `Content/Passives/Vitality.asset` (0.15);
  - `Code/DevTools/DevToolsOverlay.cs`.

**Skills tab:**
- A new tab named "Skills".
- One button per `LevelUp.SkillPool` entry, labelled `"<id> Lv <n>"`, that calls `LevelUp.GrantSkill`.
- Labels are rebuilt only on `Loadout.Changed`. Delegates are cached like the existing tabs.

- [ ] **Step 1: Implement** the code, then wire the scene and prefab through the Editor and save them, targeted.
- [ ] **Step 2: Verify:** `unity recompile`, then the whole suite and `console status`. Expected: PASS, 0 errors.
- [ ] **Step 3: Verify in play mode.** Grant each skill from the Skills tab and spawn enemies. Capture the game view and confirm:
  - a level-up shows a "New" skill card with all its level-1 lines;
  - projectiles fly and hit;
  - tints show;
  - the console stays clean.
- [ ] **Step 4: Commit** `Wire projectiles into the stage, add the developer Skills tab and set Vitality to 15%`.

### Task 6: Documentation and wrap-up

- [ ] **Step 1:** Update the documents and bump their versions:
  - **`GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`:**
    - the full 3b content: five skills and six passives, values [Open];
    - "effects belong to skills, not elements";
    - the status rules;
    - Vitality at 15%.
  - **`TECHNICAL_DESIGN.md`:**
    - §9.2: the implemented relative swept test;
    - §7.6: the projectile skills, `ProjectileSpec` and statuses;
    - §6: tick step 5 is live;
    - §17: this slice's rulings and deferred findings, each with a check-when trigger.
- [ ] **Step 2:** Run the whole suite, `console status` and a clean compile.
- [ ] **Step 3: Commit** `Record the phase 3b-1 decisions in the design documents`.
- [ ] **Step 4:** Final whole-branch review on opus, then one fix pass.
- [ ] **Step 5:** Build the Android Dev APK (Stage only). Detect and verify the Redmi Note 8 Pro, then `adb install -r`.
- [ ] **Step 6:** Present the A (Editor) and B (device) tests. Push and open the PR only after the user's answers and fixes.
