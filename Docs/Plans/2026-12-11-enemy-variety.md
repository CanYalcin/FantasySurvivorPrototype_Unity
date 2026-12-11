# Enemy Variety Implementation Plan (Phase 4b)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (the project default, CLAUDE.md) to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ranged, charger, heavy and runner enemies, with dodgeable enemy shots, on the stage schedule.

**Architecture:**
- **Enemy shots:** a small pooled `EnemyProjectileSystem`, ticked right after the enemy tick, sweeps each shot against the player's movement that frame.
- **New behaviours:** `RangedBehaviour` and `ChargerBehaviour` are stateless `EnemyTickBehaviour`s. They read the visible area and the shot system from `EnemyTickContext`.
- **Data-only enemies:** the runner and the heavy reuse the chase behaviour.
- **The charger's warning** is a hidden child on the enemy prefab.

**Tech Stack:** Unity 6000.3.11f1, C#, NUnit EditMode tests, Unity CLI.

**Spec:** `Docs/Specs/2026-12-11-enemy-variety-design.md`

## Global Constraints

**Process:**
- Work on branch `feature/enemy-variety`. Keep commits focused, stage explicitly with `.meta` files, and add no AI attribution lines.
- **No push and no PR until the user has answered all Editor and device tests and their fixes are done.**
- Never commit the TMP fallback font asset or the build-modified `ProjectSettings.asset`.

**Architecture rules:**
- Core ← Runtime ← DevTools.
- Behaviours keep only private serialized configuration, enforced by `StatelessBehaviourRulesTests`.
- No allocations per frame.

**Enemies** ([Open] values):

| Enemy | Health | Speed | Contact | Scale | Tint | Notes |
|---|---|---|---|---|---|---|
| Runner | 5 | 4.0 | 1 | 0.8 | light orange (1, 0.7, 0.4) | chase |
| Heavy | 60 | 1.6 | 4 | 1.6 | dark purple (0.45, 0.25, 0.6) | chase; collision radius 0.65 |
| Ranged | 15 | 2.2 | 0 | 1 | green (0.35, 0.85, 0.45) | hold distance 6 |
| Charger | 25 | 2.0 | 5 | 1 | yellow (1, 0.85, 0.25) | dash 12 |

**Ranged shot:** 3 damage × the spawning enemy's damage multiplier; speed 6; radius 0.25; range 12. It ignores obstacles.

**Rewards:**

| Enemy | XP | Gold chance | Gold amount | Health drop |
|---|---|---|---|---|
| Runner | 1 | 0.05 | 1 | 0.0025 |
| Chaser | 1 | 0.1 | 1 | 0.005 |
| Ranged | 2 | 0.15 | 1 | 0.005 |
| Charger | 2 | 0.15 | 1 | 0.005 |
| Heavy | 4 | 0.3 | 2 | 0.01 |

**On screen:** the enemy's centre is inside the visible area shrunk by 0.5 on each side. A zero-size area, as in tests that pass none, counts as on screen.

**Ranged behaviour:**
- It moves toward the player while farther than 6 **or** off screen.
- It fires every 2 s only while on screen.
- The first shot is delayed by `Repeat(RegistryIndex × 0.618, 1) × 2` s, so a group does not fire in sync.

**Charger behaviour:**

| Phase | Behaviour | Ends |
|---|---|---|
| Approach | chases | within 6, on screen and the cooldown is ready |
| Wind-up | stops; the direction locks; the warning shows; it continues off screen | after 0.6 s |
| Dash | moves along the locked direction at 12 × `MoveSpeedMultiplier` | after 0.45 s |
| Recover | stops | after 0.8 s; the next charge waits 3 s from the recover's end |

The warning is hidden while stunned, on death and on despawn.

**Schedule:**

| Enemy | From | Weight |
|---|---|---|
| Chaser | 0–∞ | 6 |
| Ranged | 90 s–∞ | 2 |
| Charger | 180 s–∞ | 1.5 |
| Heavy | 300 s–∞ | 1 |

- **Stampedes:** all three are Runners, ×30.
- **Rings:** 2:00 is the Chaser ×24; 6:00 is the Heavy ×14; 11:00 is the Heavy ×16.

**Commands:**
- `unity recompile`
- `unity command test run --mode editor [--filter X] --timeout 300`
- `unity command console status`
- Script-eval output ends with a blank line: use `grep -v '^$'`.
- Edit scenes and assets only with play mode stopped and the scene clean.

## Review Focus

1. **Death by shot:** a shot that kills the player ends the frame before skills, pickups and kill rewards run, exactly like a contact death. Pinned in Task 1 (`ShotDeathStopsTheFrame`).
2. **Off-screen ranged enemy at the hold distance:** in landscape, a ranged enemy 6 units straight above the player keeps approaching and never fires until it is on screen. Pinned in Task 2 (`ApproachesUntilOnScreenEvenWithinHoldDistance`).
3. **Charger stunned mid-wind-up:** the warning hides, the phase pauses, and the dash still follows the locked direction when the stun ends. Pinned in Task 3 (`StunDuringWindUpHidesTheWarningAndKeepsTheDirection`).
4. **Pooled charger reused while warning:** a charger despawned mid-wind-up comes back with no warning and in the Approach phase. Pinned in Task 3 (`RespawnedChargerStartsCleanWithoutWarning`).
5. **Shots left after the run ends:** shots stop with the run tick, like player projectiles; noted for the results screen (4d).

---

### Task 1: Enemy shots

**Files** (paths under `Assets/_Project/`):
- Create `Code/Runtime/Enemies/EnemyShot.cs` (a pooled component) and `Code/Runtime/Enemies/EnemyProjectileSystem.cs`.
- Modify `Code/Runtime/RunSession.cs`:
  - constructor parameter `EnemyProjectileSystem shots = null`, after `spawner`, with a `Shots` property;
  - record the player's position before `m_Movement.Tick`;
  - tick the shots right after `Enemies.Tick` and before the death check.
- Test `Tests/EditMode/EnemyProjectileSystemTests.cs`.

**Interfaces — Produces:**
- `EnemyProjectileSystem(EnemyShot prefab, Transform container)`;
- `EnemyShot Fire(Vector2 position, Vector2 velocity, float damage, float range)` (radius 0.25 fixed);
- `void Tick(Vector2 playerPrevious, Vector2 playerCurrent, float playerRadius, PlayerHealth player, float deltaTime)`;
- `int ActiveCount`, `int PooledCount`, `IReadOnlyList<EnemyShot> ActiveShots`, `void DespawnAll()`.

**Hit test:** the relative segment `(start − playerPrevious) → (end − playerCurrent)` against radius `0.25 + playerRadius`. A hit calls `player.TakeDamage(damage)` and despawns the shot; reaching the range despawns it. Iterate backwards with swap-remove.

- [ ] **Step 1: Write the failing tests:**
  - `ShotHitsAStillPlayerOnItsPath`: from (−3, 0) at 6/s toward a player at the origin with radius 0.5 → within 0.5 s the player loses 3 and the shot is gone.
  - `FastShotDoesNotTunnel`: a 3-unit step over the player → hit.
  - `SidestepMisses`: the player moves to (0, 2) before the shot arrives → no damage, and the shot later despawns at its range.
  - `PlayerMovingIntoAShotIsHit`: previous (0, 2), current (0, 0) in one frame while the shot sits at (0, 1) → hit.
  - `RangeDespawnsTheShot`.
  - `ReusedShotComesBackClean`.
  - `ShotTickAllocatesNothingOnceWarm`.
  - `ShotDeathStopsTheFrame` (a `RunSession` test): the player has 1 health and a shot is already at the player → after `Tick` the run phase is Ended and no pickup is spawned by a kill in the same frame.
- [ ] **Step 2: Run** the filters. Expected: compile failure.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the filters, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Add dodgeable enemy shots`.

### Task 2: Ranged behaviour

**Files:**
- Modify `Code/Runtime/Enemies/EnemyTickContext.cs`: optional `Rect visibleArea = default` and `EnemyProjectileSystem shots = null` parameters at the end; `VisibleArea` and `Shots` properties; `bool IsOnScreen(Vector2 position)` per Global Constraints.
- Modify `RunSession` to pass `visibleWorldArea` and `Shots`.
- Create `Code/Runtime/Enemies/Behaviours/RangedBehaviour.cs`.
- Test `Tests/EditMode/RangedBehaviourTests.cs`.

**Interfaces — Produces:** `RangedBehaviour` (configuration: hold 6, fire interval 2, shot speed 6, damage 3, range 12; state: next fire time).

- [ ] **Step 1: Write the failing tests** (view 20 × 10 around the origin):
  - `ApproachesToTheHoldDistanceAndStops`: from (9, 0), after 3 s, about 6 from the player.
  - `ApproachesUntilOnScreenEvenWithinHoldDistance`: from (0, 5.8) → still moving toward the player until y ≤ 4.5; no shot fired before that.
  - `FiresEveryTwoSecondsWhileOnScreen`: on screen at (5, 0) → shots at the first-delay time, then +2 s and +4 s; velocity points at the player; damage 3 × the enemy's damage multiplier (spawned with 1.5 → 4.5).
  - `DoesNotFireWhenStunned`.
  - `SlowedRangedMovesSlower`.
- [ ] **Step 2: Run** `--filter RangedBehaviourTests`. Expected: compile failure.
- [ ] **Step 3: Implement.** `Enemy` exposes `float DamageMultiplier` for the shot damage.
- [ ] **Step 4: Run** the filter, then the whole suite, including `StatelessBehaviourRulesTests`. Expected: PASS.
- [ ] **Step 5: Commit** `Add the ranged enemy behaviour`.

### Task 3: Charger behaviour and warning

**Files:**
- Create `Code/Runtime/Enemies/Behaviours/ChargerBehaviour.cs`.
- Modify `Code/Runtime/Enemies/Enemy.cs`:
  - `[SerializeField] SpriteRenderer m_Telegraph`, optional;
  - `void ShowTelegraph(Vector2 direction, float length)`, `void HideTelegraph()`, `bool IsTelegraphing`;
  - hide the warning on `Initialize`, `ResetForPool`, when dead, and at the stun early-return in `Tick`.
- Modify the `Prefabs/Enemy.prefab` asset: a disabled child "Telegraph" with a square sprite, red (1, 0.2, 0.2, 0.6), sorting order below enemies.
- Test `Tests/EditMode/ChargerBehaviourTests.cs`.

**Interfaces — Produces:** `ChargerBehaviour` with a public read of the phase for tests (`Phase(Enemy) → ChargerPhase { Approach, WindUp, Dash, Recover }`).

- [ ] **Step 1: Write the failing tests:**
  - `PhasesFollowTheirTimings`: on screen at 5 → WindUp at once, Dash at 0.6 s, Recover at 1.05 s, Approach at 1.85 s, and the next WindUp not before 4.85 s.
  - `DashDirectionIsLockedAtWindUp`: the player moves during the wind-up → the dash still follows the original direction.
  - `DashCoversAboutFiveUnits`: about 5.4 ± 0.3.
  - `WindUpStartsOnlyOnScreen`: within 6 but off screen → Approach.
  - `WindUpContinuesOffScreen`: the view moves away mid-wind-up → the dash still happens.
  - `WarningShowsOnlyDuringWindUp`.
  - `StunDuringWindUpHidesTheWarningAndKeepsTheDirection`.
  - `RespawnedChargerStartsCleanWithoutWarning`.
- [ ] **Step 2: Run** `--filter ChargerBehaviourTests`. Expected: compile failure.
- [ ] **Step 3: Implement**, then add the warning child to the prefab through the Editor and assign it.
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Add the charger enemy with a dash warning`.

### Task 4: Content, schedule, stage wiring and developer buttons

**Files:**
- Create the assets `Content/Enemies/{Runner,Heavy,Ranged,Charger}.asset`, `RangedBehaviour.asset` and `ChargerBehaviour.asset`, with values per Global Constraints. The Runner and the Heavy use the existing `ChaseBehaviour.asset`.
- Update `Chaser.asset` rewards, which are unchanged except the health drop already at 0.005.
- Update `ContentCatalog.asset` (enemies) and `Stages/Stage01.asset` (entries and swarms).
- Create `Prefabs/EnemyShot.prefab`: `SpriteRenderer` with the circle sprite, green (0.4, 1, 0.5), scale 0.5; sorting above enemies.
- Modify `Code/Runtime/StageRoot.cs` (`m_EnemyShotPrefab` and a container, required; an `EnemyProjectileSystem` passed to `RunSession`) and the Stage scene.
- Modify `Code/DevTools/DevToolsOverlay.cs`: Enemies-tab buttons "Spawn Runner", "Spawn Heavy", "Spawn Ranged" and "Spawn Charger", by catalog id, wrapping rows.
- Test `Tests/EditMode/StageContentTests.cs`.

- [ ] **Step 1: Write the failing test.** `StageScheduleUsesTheEnemyMix` loads Stage01 and checks:
  - the entry enemies and windows per Global Constraints;
  - the stampedes are Runners;
  - the rings are Chaser, Heavy and Heavy with counts 24, 14 and 16;
  - Runner and Heavy values match.
- [ ] **Step 2: Run** it. Expected: FAIL.
- [ ] **Step 3: Implement.** Create the assets, prefab and scene wiring through the Editor, then the overlay buttons.
- [ ] **Step 4: Run** the whole suite and the console. Expected: PASS, 0 errors.
- [ ] **Step 5: Verify in play mode:**
  - spawn each type: the ranged enemy holds and fires, and shots damage; the charger warns then dashes;
  - "+1 min" to 6:00 → Heavy ring; 4:00 → Runner stampede;
  - captures, and a clean console.
- [ ] **Step 6: Commit** `Put the new enemies on the stage schedule`.

### Task 5: Documentation and wrap-up

- [ ] **Step 1:** Update the documents and bump their versions:
  - **`PROTOTYPE_SCOPE.md` and `GAME_DESIGN_OVERVIEW.md`:**
    - the four behaviours and the runner, values [Open];
    - contact damage relative to the Chaser;
    - the visible-area rule applied to the ranged enemy and the charger;
    - the enemy mix and the swarm assignment;
    - the exploder idea for bodyguards.
  - **`TECHNICAL_DESIGN.md`:**
    - §6: enemy shots right after the enemy tick;
    - §7.4: the behaviours and the warning;
    - §9.2: the enemy-shot sweep; close the "revisit with the ranged enemy" row;
    - §17: rulings and deferred findings, including the note on shots at run end.
- [ ] **Step 2:** Run the whole suite, `console status` and a clean compile.
- [ ] **Step 3: Commit** `Record the phase 4b decisions in the design documents`.
- [ ] **Step 4:** Final whole-branch review on opus, then one fix pass.
- [ ] **Step 5:** Build the Android Dev APK (Stage only). If the Redmi Note 8 Pro is connected and verified, `adb install -r`.
- [ ] **Step 6:** Present the A and B tests. Push and open the PR only after the user's answers and fixes.
