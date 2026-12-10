# Acquired Skills Part 2 Implementation Plan (Phase 3b-2)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (the project default, CLAUDE.md) to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Tremor, Orbiting Blades, the Haste and Expanse passives, placeholder icons for every skill and passive, and a developer "Spawn Tank" button.

**Architecture:**
- **Multipliers:** `PlayerStats` gains cooldown and area multipliers. They travel through `RunSession` and `SkillTickContext` like the damage multiplier, and every skill applies them.
- **Skills:** Tremor and Orbiting Blades are stateless `SkillTickBehaviour`s.
- **Skill views:** created when a skill joins the run, from an optional view prefab on its `SkillDefinition`, through a `SkillSystem.Added` event.
- **Icons:** sprites on the definitions, shown by the cards and slot rows.

**Tech Stack:** Unity 6000.3.11f1, C#, uGUI, NUnit EditMode tests, Unity CLI.

**Spec:** `Docs/Specs/2026-12-10-skills-area-design.md`

## Global Constraints

**Process:**
- Work on branch `feature/skills-area`. Keep commits focused, stage explicitly with `.meta` files, and add no AI attribution lines.
- **No push and no PR until the user has answered all Editor and device tests and their fixes are done.**
- Never commit `Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset`.

**Architecture rules:**
- Core ← Runtime ← DevTools.
- Behaviours keep only private serialized configuration, enforced by `StatelessBehaviourRulesTests`.
- No allocations per frame once warm.
- No modifier framework.
- Cards show base values, without the multipliers.

**Haste:**
- `PassiveStat.Cooldown`; the asset `Haste` (id `haste`, key `passive.haste`) has 0.06 per level.
- `CooldownMultiplier = 1 − Σ bonus` (0.7 at level 5).
- It applies to every skill's cooldown, the basic attack included, and to the Orbiting Blades inactive time.
- Card line: `stat.cooldown` "-6%" per level ("-12%" at level 2). Use an ASCII hyphen; the font lacks U+2212.

**Expanse:**
- `PassiveStat.Area`; the asset `Expanse` (id `expanse`, key `passive.expanse`) has 0.08 per level.
- `AreaMultiplier = 1 + Σ bonus`. Card line: `stat.area` "+8%".
- It scales:
  - the basic attack's reach;
  - Tremor's radius;
  - Orbiting Blades' orbit radius and blade hit radius and size;
  - the Fireball explosion radius;
  - every projectile's `Radius` and `Size`.
- Targeting ranges and shot ranges do **not** grow.

**Tremor:**
- id `tremor`, key `skill.tremor`.
- It fires on its cooldown even with no enemies. Every living enemy whose centre is within the radius takes damage × Might and the stun.
- Visual: `Activated(Vector2.right, radius, 360, 0.3)`.

| Level | Damage | Radius | Stun | Cooldown |
|---|---|---|---|---|
| 1 | 8 | 2.5 | 0.5 s | 3.0 s |
| 2 | 11 | 2.5 | 0.5 s | 3.0 s |
| 3 | 11 | 3.0 | 0.5 s | 3.0 s |
| 4 | 11 | 3.0 | 0.8 s | 2.6 s |
| 5 | 15 | 3.5 | 0.8 s | 2.6 s |

**Orbiting Blades:**
- id `orbiting_blades`, key `skill.orbiting_blades`.
- Blade hit radius 0.35. Each enemy is hit at most once every 0.5 s, by whichever blade.
- An inactive time of 0 means always active.
- The blades start active when acquired. A level change applies count, damage, radius and speed at once, and the durations from the next phase change.

| Level | Blades | Damage | Active | Inactive | Radius | Rotation |
|---|---|---|---|---|---|---|
| 1 | 2 | 6 | 3 s | 2 s | 1.8 | 180°/s |
| 2 | 3 | 6 | 3 s | 2 s | 1.8 | 180°/s |
| 3 | 3 | 8 | 4 s | 1 s | 1.8 | 180°/s |
| 4 | 4 | 8 | 4 s | 1 s | 1.8 | 240°/s |
| 5 | 4 | 10 | always | 0 | 2.1 | 240°/s |

**Tank:** `EnemySystem.Spawn(definition, position, float healthMultiplier = 1f)`. The overlay's "Spawn Tank" uses 10.

**New strings** (English column):
- `stat.area` Area; `stat.radius` Radius; `stat.stun` Stun; `stat.blades` Blades; `stat.active` Active; `stat.always_active` Always active;
- `skill.tremor` Tremor; `skill.orbiting_blades` Orbiting Blades;
- `passive.haste` Haste; `passive.expanse` Expanse.

**Commands** (run from the project root):
- `unity recompile`
- `unity command test run --mode editor [--filter <single partial name>] --timeout 300`
- `unity command console status` (expect `consoleErrors: 0`)
- Edit scenes and assets through the running Editor with targeted saves, only while play mode is stopped and the scene is clean.

## Review Focus

1. **Dead enemies:** Tremor and the blades must skip enemies killed earlier in the same frame. Pinned in Task 3 (`TremorIgnoresDeadEnemies`) and Task 4 (`BladesIgnoreDeadEnemies`).
2. **Mid-cycle level-ups:** levelling Orbiting Blades during a phase changes the blades at once but keeps the current phase's end. Pinned in Task 4 (`LevelChangeKeepsTheCurrentPhase`).
3. **One view per skill:** a skill's view is created once, when it joins the run, never on a level-up; and only for skills with a view prefab. Pinned in Task 3 (`AddedIsRaisedOnlyWhenASkillJoins`).
4. **Card versus play:** with Haste and Expanse owned, cards must still show base values while play uses the multiplied ones. Pinned in Task 1 (`DescribeLevelIgnoresTheMultipliers`).
5. **Pool reset after a tank:** a normal Chaser spawned after a tank must have normal health. Pinned in Task 2 (`PooledEnemyAfterATankHasNormalHealth`).

---

### Task 1: Haste, Expanse and the multipliers

**Files** (paths under `Assets/_Project/`):
- Modify:
  - `Code/Core/Progress/PassiveStat.cs`, `PlayerStats.cs`, `StatLines.cs`;
  - `Code/Runtime/RunSession.cs`, `Code/Runtime/Skills/SkillTickContext.cs`, `Code/Runtime/StageRoot.cs` (`ApplyStats`);
  - `Code/Runtime/Skills/Behaviours/MeleeArcBehaviour.cs`, `Code/Runtime/Skills/ProjectileSkillBehaviour.cs`, and the three projectile behaviours;
  - `Content/ContentCatalog.asset`, `Localization/strings.txt`.
- Create `Content/Passives/{Haste,Expanse}.asset`.
- Tests: additions to `Tests/EditMode/PlayerStatsTests.cs`, `StatLinesTests.cs`, `MeleeArcBehaviourTests.cs` and `ProjectileSkillTests.cs`.

**Interfaces — Produces:**
- `PassiveStat.Cooldown` and `PassiveStat.Area`, appended to the enum.
- `PlayerStats.CooldownMultiplier` and `PlayerStats.AreaMultiplier`.
- `RunSession.CooldownMultiplier` and `RunSession.AreaMultiplier`, both settable and defaulting to 1.
- `SkillTickContext(..., System.Random random = null, float cooldownMultiplier = 1f, float areaMultiplier = 1f)`, with matching properties.

- [ ] **Step 1: Write the failing tests:**
  - `HasteAndExpanseScaleTheirMultipliers`: Haste level 5 → `CooldownMultiplier` 0.7; Expanse level 5 → `AreaMultiplier` 1.4. Both use a bonus of 0.06/0.08 via `CreatePassive`.
  - `HasteAndExpanseLines`: Haste level 2 → `("stat.cooldown", "-12%")`; Expanse level 2 → `("stat.area", "+16%")`.
  - `MeleeArcFollowsCooldownAndArea`: multipliers 0.5 and 1.5. The next swing comes 0.6 s after the first, and an enemy at 2.8 (reach 2 × 1.5 = 3) is hit.
  - `ProjectileSizeFollowsAreaButRangeDoesNot`: Fireball L5 with area 1.5 → `Radius` 0.45, `ExplosionRadius` 1.8, `Range` 10, `Size` 0.9.
  - `ProjectileCooldownFollowsHaste`: Fireball with cooldown multiplier 0.5 → a second shot at 0.7 s.
  - `DescribeLevelIgnoresTheMultipliers`: `MeleeArcBehaviour.DescribeLevel(1)` still reads reach "2" and cooldown "1.2 s". It takes no context, so this guards against the multiplier being baked into the table.
- [ ] **Step 2: Run** the four test classes' filters. Expected: compile failure / FAIL.
- [ ] **Step 3: Implement.**
  - Multiply the cooldown in `MeleeArcBehaviour` and `ProjectileSkillBehaviour.Tick`, and the reach in `MeleeArcBehaviour` (pass the scaled reach to `Activated`).
  - The projectile behaviours scale `Radius`, `Size` and `ExplosionRadius`.
  - `StageRoot.ApplyStats` sets the two `RunSession` multipliers.
  - Create the two assets and add them to the catalog's passives. Add the strings.
- [ ] **Step 4: Run** the filters, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Add the Haste and Expanse passives`.

### Task 2: Tough enemy for testing

**Files:**
- Modify `Code/Runtime/Enemies/EnemySystem.cs`, `Code/Runtime/Enemies/Enemy.cs` (`Initialize` takes the multiplier), `Code/DevTools/DevToolsOverlay.cs`.
- Test: additions to `Tests/EditMode/EnemyDamageTests.cs`.

**Interfaces — Produces:** `EnemySystem.Spawn(EnemyDefinition definition, Vector2 position, float healthMultiplier = 1f)`.

- [ ] **Step 1: Write the failing tests:**
  - `HealthMultiplierScalesSpawnedHealth`: 10 health × 10 → `CurrentHealth` 100.
  - `PooledEnemyAfterATankHasNormalHealth`: spawn a tank, despawn it, spawn normally → the same instance, with 10 health.
- [ ] **Step 2: Run** `--filter EnemyDamageTests`. Expected: compile failure.
- [ ] **Step 3: Implement.** Add "Spawn Tank" to the Enemies tab next to "Spawn Chaser", with a cached delegate and a spawn point like `SpawnTestEnemy`. Include its label in the panel-width calculation.
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Add a developer button that spawns a tough enemy`.

### Task 3: Tremor and skill views

**Files:**
- Create:
  - `Code/Runtime/Skills/Behaviours/TremorBehaviour.cs`;
  - `Code/Runtime/Skills/ISkillView.cs`;
  - the assets `Content/Skills/{Tremor,TremorBehaviour}.asset`;
  - the prefab `Prefabs/TremorView.prefab` (a `MeleeArcView` with its fade on and an earthy colour).
- Modify:
  - `Code/Core/Skills/SkillDefinition.cs` (`GameObject m_ViewPrefab`, exposed as `ViewPrefab`);
  - `Code/Runtime/Skills/SkillSystem.cs` (`event Action<SkillInstance> Added`, raised in `Add`);
  - `Code/Runtime/Skills/MeleeArcView.cs` (implements `ISkillView`; an optional `m_FadeOut` that fades the fan's alpha over its duration without allocating);
  - `Code/Runtime/StageRoot.cs`;
  - `Content/ContentCatalog.asset`, `Localization/strings.txt`.
- Test `Tests/EditMode/TremorBehaviourTests.cs`.

**Interfaces — Produces:**
- `interface ISkillView { void Initialize(SkillInstance skill); }`
- `SkillSystem.Added`.
- **`StageRoot`:** subscribes before adding the basic attack. For each added skill whose definition has a `ViewPrefab`, it instantiates the prefab under the player's transform and calls `Initialize` on its `ISkillView`.
- The basic attack keeps its existing scene view.

**Tremor:**
- `TremorBehaviour.Level { Damage, Cooldown, Radius, StunSeconds }`, defaults per Global Constraints.
- `DescribeLevel` lines: `stat.damage` "8", `stat.cooldown` "3.0 s", `stat.radius` "2.5", `stat.stun` "0.5 s".

- [ ] **Step 1: Write the failing tests:**
  - `TremorDamagesAndStunsEnemiesInRadius`: enemies at 2 and 3 → the first takes 8 and is stunned; the second is untouched.
  - `TremorFiresWithoutEnemies`: `Activated` is raised at time 0 with reach 2.5 and angle 360.
  - `TremorIgnoresDeadEnemies`.
  - `TremorFollowsHasteAndExpanse`: multipliers 0.5 and 1.4 → an enemy at 3.4 is hit, and the next pulse comes at 1.5 s.
  - `TremorScalesDamageWithMight`.
  - `TremorDescribesLevels`: L1 lines as above; L4 stun "0.8 s" and cooldown "2.6 s".
  - `AddedIsRaisedOnlyWhenASkillJoins`: `Add` raises it once; setting `Level` raises nothing.
- [ ] **Step 2: Run** `--filter TremorBehaviourTests`. Expected: compile failure.
- [ ] **Step 3: Implement.** Then, through the Editor, create the assets and the prefab, set Tremor's `ViewPrefab`, add Tremor to the catalog's skills, and add the strings.
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Add the Tremor skill and per-skill views`.

### Task 4: Orbiting Blades

**Files:**
- Create:
  - `Code/Runtime/Skills/Behaviours/OrbitingBladesBehaviour.cs`;
  - `Code/Runtime/Skills/OrbitingBladesView.cs`;
  - the assets `Content/Skills/{OrbitingBlades,OrbitingBladesBehaviour}.asset`;
  - the prefab `Prefabs/OrbitingBladesView.prefab` (the existing placeholder circle sprite, stretched and silver).
- Modify `Content/ContentCatalog.asset`.
- Test `Tests/EditMode/OrbitingBladesTests.cs`.

**Interfaces — Produces:**
- `OrbitingBladesBehaviour.Level { Damage, Blades, ActiveSeconds, InactiveSeconds, Radius, DegreesPerSecond }`.
- `public readonly struct BladeSnapshot { bool Active; int Count; float AngleRadians; float Radius; float BladeRadius; }`.
- `public BladeSnapshot Snapshot(SkillInstance skill)`, read by the view and the tests. Radius and blade radius are the values used in the last tick, so they include Expanse.
- **State:** angle, `Active`, `PhaseEndTime`, `Started`, the last radii, and a `Dictionary<Enemy, float>` of next-hit times, created with capacity 128 and never pruned (keys are pooled enemy instances).
- **Phases:** on the first tick, active until `RunTime + ActiveSeconds`. At the phase end, switch: becoming inactive lasts `InactiveSeconds × CooldownMultiplier`. With `InactiveSeconds` 0 the skill never becomes inactive. The angle advances every tick.
- **Hits** (active only): blade `i` sits at `player + R·(cos, sin)(angle + 2πi/n)`. An enemy is hit when it is alive, within `BladeRadius + CollisionRadius` of a blade, and its next-hit time has passed. Then damage × Might, and next-hit = `RunTime + 0.5`.
- **`DescribeLevel`:** `stat.damage` "6", `stat.blades` "2", `stat.radius` "1.8", then either `stat.active` "3 s / 2 s" or, at level 5, `stat.always_active` with an empty value.
- **View:** creates up to 8 child `SpriteRenderer`s once. In `LateUpdate` it positions the first `Count` at the blade offsets and hides them all when inactive. Size from `BladeRadius`.

- [ ] **Step 1: Write the failing tests:**
  - `BladeHitsAnEnemyOncePerHalfSecond`: an enemy placed on a blade's position each frame for 0.6 s → hit twice (at 0 and 0.5).
  - `NoHitsWhileInactive`: at 3.0–5.0 s on level 1, an enemy kept on a blade takes nothing.
  - `PhasesFollowTheTable`: level 1 → active at 2.9, inactive at 3.1 and at 4.9, active at 5.1; level 3 → inactive only between 4 and 5.
  - `HasteShortensTheInactiveTime`: cooldown multiplier 0.5 → active again at 4.1.
  - `LevelFiveIsAlwaysActive`: active at 3.5, 10 and 30 s.
  - `LevelChangeKeepsTheCurrentPhase`: level 1 at 1 s, set level 3 → `Count` 3 at once; still active until 3 s (the level 1 phase end is kept); inactive from 3 s to 4 s (level 3's 1 s); then active until 8 s (level 3's 4 s).
  - `BladeCountAndRadiusFollowLevelAndExpanse`: level 4 with area 1.5 → `Count` 4, `Radius` 2.7, `BladeRadius` 0.525.
  - `BladesIgnoreDeadEnemies`.
  - `BladesScaleDamageWithMight`.
  - `BladesDescribeLevels`: L1 and L5 lines as above.
  - `BladeTickAllocatesNothingOnceWarm`.
- [ ] **Step 2: Run** `--filter OrbitingBladesTests`. Expected: compile failure.
- [ ] **Step 3: Implement.** Then, through the Editor, create the assets and the prefab, set `ViewPrefab`, and add the skill to the catalog's skills.
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Verify in play mode.** Grant Tremor and Orbiting Blades from the Skills tab and spawn tanks. Capture the game view: the ring, the blades and the grey stun should show, and the console should stay clean.
- [ ] **Step 6: Commit** `Add the Orbiting Blades skill`.

### Task 5: Icons

**Files:**
- Modify `Code/Core/Skills/SkillDefinition.cs`, `Code/Core/Progress/PassiveDefinition.cs` (`Sprite m_Icon`, exposed as `Icon`), `Code/Runtime/UI/LevelUpCard.cs`, `Code/Runtime/UI/SlotRowsView.cs`.
- Create twelve PNGs under `Art/Icons/`, imported as single sprites, and assign them to the six skill and six passive definitions.
- Test `Tests/EditMode/IconTests.cs`.

**Display:** cards and slots show `Icon` in white when it is set, and otherwise today's colour square. The level-up card's Heal and Gold keep their colours.

- [ ] **Step 1: Write the failing test.** `EveryOfferedItemHasAnIcon` loads `Content/ContentCatalog.asset` and `Content/Skills/BasicAttack.asset` through `AssetDatabase`, and asserts that every skill and passive has a non-null `Icon`.
- [ ] **Step 2: Run** `--filter IconTests`. Expected: compile failure.
- [ ] **Step 3: Implement the fields and the display.**
  - Draw the icons with a one-off Editor script (not committed) into 128 × 128 `Texture2D`s, using simple shapes per spec Section 7.5. Save them with `EncodeToPNG`.
  - Set the importer to Sprite (single), then assign the icons.
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Look at the result.** Open a level-up in play mode and capture it: the icons must be readable on the cards and in the slots.
- [ ] **Step 6: Commit** `Give every skill and passive a placeholder icon`.

### Task 6: Documentation and wrap-up

- [ ] **Step 1:** Update the documents and bump their versions:
  - **`GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`:**
    - the Orbiting Blades on/off cycle and level-1 damage 6;
    - the Haste and Expanse scopes;
    - the Tremor and Orbiting Blades tables [Open].
  - **`TECHNICAL_DESIGN.md`:**
    - §7.2: the cooldown and area multipliers;
    - §7.6: Tremor, Orbiting Blades and skill views;
    - §7.9: icons;
    - §17: rulings and deferred findings. Close "Burn and the explosion cannot be seen yet".
- [ ] **Step 2:** Run the whole suite, `console status` and a clean compile.
- [ ] **Step 3: Commit** `Record the phase 3b-2 decisions in the design documents`.
- [ ] **Step 4:** Final whole-branch review on opus, then one fix pass.
- [ ] **Step 5:** Build the Android Dev APK (Stage only). Detect and verify the Redmi Note 8 Pro, then `adb install -r`.
- [ ] **Step 6:** Present the A and B tests. Push and open the PR only after the user's answers and fixes.
