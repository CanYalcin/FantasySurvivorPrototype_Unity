# Stage Boss, Elites, Exploder and Victory Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A fire boss at 15:00 inside a ring of fire, elite escorts, an exploder and a winnable run, on a modular boss-attack structure that lets later bosses be built from assets.

**Architecture:**
- **`BossBehaviour` runs a list of `BossAttack` assets.** The mini-boss moves to it first, guarded by its existing tests.
- **New hazard kinds and a wide shot** carry the stage boss's attacks. The attack assets only decide where and when.
- **`StageWorld` gains a circular arena** for the player and bosses.
- **`StageBossEncounter`**, owned by `RunSession`, runs the finale: ring, crowd, waves and the victory sequence.
- **Elites** are a spawn option of `EnemySystem`. The exploder is an ordinary enemy with its own behaviour.

**Tech Stack:** Unity 6000.3.11f1, C#, URP 2D, NUnit EditMode tests, the Unity CLI (`unity command …`).

**Spec:** `Docs/Specs/2026-12-13-stage-boss-design.md`

## Global Constraints

**Process:**
- Assemblies: Core ← Runtime ← DevTools. Core never references Runtime. Runtime has no `InternalsVisibleTo`.
- Behaviour and attack ScriptableObjects hold only private `[SerializeField]` config. Per-enemy data lives in the enemy's state object.
- No per-frame allocations once warm in any tick path. Pin it with `Is.Not.AllocatingGCMemory()` for each new system tick.
- `///` summaries cite `TECHNICAL_DESIGN.md` sections.
- Recompile with `unity recompile` and stop on any `error` line: after a failed compile, the test command silently runs the old assembly. Test command: `unity command test run --mode editor --timeout 300`.
- Paths below are relative to `Assets/_Project/` (`Code/…`, `Tests/EditMode/…`).
- Never commit `LiberationSans SDF - Fallback.asset` or a build-modified `ProjectSettings/ProjectSettings.asset`.

**Fairness:** player speed 5, player radius 0.5, no dash. Every attack can be escaped on foot. Warnings last at least 0.9 s and are not shortened below half health.

**Values ([Open]):** Sections 7.2 to 7.7 of the spec are binding. Each task repeats only the ones it needs.

## Review Focus

1. **The player dies in the frame in which the boss would die:** the run is lost, not won. Pinned in Task 8 (`DeathInTheSameFrameBeatsVictory`).
2. **The boss dies while hidden, for example from a burn during a teleport:** it is removed, its landing strike vanishes, and victory starts. Pinned in Task 3 (`BurnCanKillAHiddenBoss`).
3. **The stage boss arrives while the player stands in a corner of the map:** the ring fits inside the area, and the player and boss are inside it. Pinned in Task 4 (`ArenaFitsInsideTheAreaCorner`).
4. **A pooled enemy that was an elite or hidden comes back as an ordinary one:** normal size, damage and visibility, and no golden ring. Pinned in Tasks 3 and 5 (`ReusedEnemyIsVisible`, `ReusedEliteIsOrdinaryAgain`).
5. **A level-up is pending when the last boss dies:** the victory is not interrupted by the level-up screen. Pinned in Task 8 (`NoLevelUpScreenDuringVictory`).

---

### Task 1: Modular boss attacks, with the mini-boss on top

**Files:**
- Create in `Code/Runtime/Enemies/Bosses/`: `BossBehaviour.cs`, `BossAttack.cs`, `BossAttackState.cs`, `StrikeAttack.cs`, `ChargeAttack.cs`, `MeteorAttack.cs`
- Delete: `Code/Runtime/Enemies/Behaviours/MiniBossBehaviour.cs`
- Assets: `Content/Enemies/BossAttacks/` with `Slam`, `Charge` and `Meteors`; `Content/Enemies/MiniBossBehaviour.asset` recreated as a `BossBehaviour`; `MiniBoss.asset` points to it
- Test: rename `MiniBossBehaviourTests.cs` → `BossBehaviourTests.cs`; modify `StatelessBehaviourRulesTests.cs`, `EnemyContactRulesTests.cs`, `StageContentTests.cs`

**Interfaces:**
- **Produces:**
  - `enum BossPhase { Approach, Attack, Recover, Rest }`
  - `enum BossAttackOrder { Fixed, Shuffled }`
  - `BossBehaviour : EnemyTickBehaviour`:
    - config: stopping distance, gap seconds, `BossAttack[]` attacks, order, attacks per rest (0 = never), rest seconds, low-health fraction, low-health gap seconds;
    - `float StoppingDistance`, `IReadOnlyList<BossAttack> Attacks`, `BossPhase Phase(Enemy)`, `BossAttack CurrentAttack(Enemy)`.
  - `abstract class BossAttack : ScriptableObject`:
    - config: `float RecoverSeconds`, `bool MayStartOffScreen`, `BossAttack NotAfter`;
    - `virtual bool CanBegin(Enemy boss, in EnemyTickContext context)`, default true;
    - `abstract void Begin(Enemy boss, BossAttackState state, in EnemyTickContext context)`;
    - `abstract bool Tick(Enemy boss, BossAttackState state, in EnemyTickContext context, float deltaTime)`, true when finished.
  - `sealed class BossAttackState`, part of the boss's per-enemy state and reset before each `Begin`: `float EndTime`, `float NextTime`, `int Count`, `Vector2 Direction`, `Vector2 Target`, `float Remaining`. Not reset: `int Casts`, `bool IsLowHealth`.
- **Choosing an attack, when the gap is over:**
  - On screen, every attack is a candidate. Off screen, only those that may start there.
  - Fixed: the next one in the list. Shuffled: random among the candidates, without the last attack and without those whose `NotAfter` is the last attack.
  - A candidate whose `CanBegin` is false is left out.
  - Off screen, the last attack and `NotAfter` are allowed.
  - Without a candidate the boss keeps chasing.
- **Randomness:** one `System.Random` per enemy state, seeded with `SpawnSerial`.

- [ ] **Step 1: Port the mini-boss tests.** Build the behaviour in `SetUp` with three attack instances, Fixed, no rest. Keep every time, position, radius and damage from the current tests. Replace `MiniBossPhase` by `BossPhase` plus `CurrentAttack`.
- [ ] **Step 2: Write the new failing tests** with a test-only `TestAttack` (configurable length, `CanBegin` result and flags; counts its begins)
  - `ShuffledOrderNeverRepeatsAndUsesEveryAttack`: 60 attacks from 4.
  - `NotAfterIsRespected`: 60 attacks; A never directly follows B.
  - `RestsAfterFiveAttacks`: phase `Rest` for 2 s after attacks 5 and 10 only, also below half health.
  - `LowHealthShortensTheGap`: 1.6 s above and 1.1 s at or below half health.
  - `RefusedAttackIsReplaced`.
  - `OffScreenOnlyAllowedAttacksStart`: off screen, only the allowed one starts, and it may repeat.
  - `StatelessBehaviourRulesTests`: add `BossAttack` to the first two rule cases.
- [ ] **Step 3: Run.** Expected: compile errors for the missing types.
- [ ] **Step 4: Implement.** `StrikeAttack` config: count, offset, radius, delay, damage. Circle i lies at `offset` in the direction to the player turned by `i × 360° / count`; with offset 0 it lies on the boss. The boss stands still during the delay. Charge and meteors keep today's logic, including the lane length of distance plus body radius.
- [ ] **Step 5: Recreate the assets** with a script eval, keeping the mini-boss values: gap 2.5, stop 1.2; slam 4 / 1.4 s / 15, recovery 1.2; charge 0.9 s / 8 / 14, recovery 1.0; meteors 12 / 0.12 s / 1.0 s / 1.1 / 6 / 10, recovery 0.8. Extend `StageContentTests.MiniBossDefinition` to check the attack list and the fixed order.
- [ ] **Step 6: Run the whole suite.** Expected: PASS. Check one full cycle in play mode.
- [ ] **Step 7: Commit** `Build bosses from a list of attack assets`.

### Task 2: Lava pools, lane markers and growing waves

**Files:**
- Modify: `Code/Runtime/Enemies/EnemyHazard.cs`, `EnemyHazardSystem.cs`, `EnemyShot.cs`, `EnemyProjectileSystem.cs`, `Code/Runtime/StageRoot.cs`, `Prefabs/EnemyHazard.prefab`, `Scenes/Stage.unity`
- Create: `Prefabs/FlameWave.prefab` (an `EnemyShot` with a crescent sprite) and `Art/Placeholder/Crescent.png`, drawn by a one-off Editor script
- Test: `EnemyHazardSystemTests.cs`, `EnemyProjectileSystemTests.cs`

**Interfaces:**
- **Produces:**
  - `EnemyHazardKind` gains `Pool` and `Lane`.
  - `EnemyHazard Pool(Vector2 centre, float radius, float delay, float duration, float interval, float damage, Enemy owner = null)`
  - `EnemyHazard Lane(Vector2 from, Vector2 direction, float length, float width, float seconds, Enemy owner = null)`
  - `int CountActive(EnemyHazardKind kind)`
  - `EnemyProjectileSystem(EnemyShot prefab, Transform container, EnemyShot wavePrefab = null)`
  - `EnemyShot FireWave(Vector2 position, Vector2 velocity, float damage, float range, float halfWidth, float growthPerUnit, float maxHalfWidth, Enemy owner = null)`
- **Hit rules:**
  - Pool: from the end of its delay, every `interval` while the player's centre is within `radius`, the first time at once. The interval runs per pool.
  - Wave: the front is a segment across the flight direction, `2 × half-width` long. It hits once if the player's circle touches the area the front swept this frame, relative to the player's movement.
  - Owner cancel for both, with the owner's `SpawnSerial`, as for strikes.

- [ ] **Step 1: Write the failing tests**
  - `PoolBurnsOnlyAfterItsWarning`, `PoolBurnsEveryIntervalWhileInside` (4 damage every 0.5 s: after 1.6 s inside, 4 hits), `LeavingThePoolStopsTheBurn`, `PoolTestsThePlayersCentre` (at radius + 0.3 → no damage), `PoolEndsAfterItsDuration`, `PoolVanishesWithItsOwner`.
  - `LaneNeverHits`.
  - `WaveGrowsWithDistance`: after 8 units the half-width is 1.0 + 8 × 0.15 = 2.2.
  - `WaveHitsAcrossItsWidth`: after 8 units a player 2.5 beside the centre line is hit (2.2 + 0.5), one 3.0 beside it is not.
  - `FastWaveDoesNotTunnel`, `WaveHitsOnce`, `WaveVanishesWithItsOwner`.
  - Both ticks allocate nothing once warm with the new kinds active.
- [ ] **Step 2: Run.** Expected: compile errors.
- [ ] **Step 3: Implement.** Waves use a second pool inside the system. A burning pool is a steady orange fill that fades during its last second.
- [ ] **Step 4: Wire the scene, run the whole suite, check the Console.** Expected: PASS, no new errors.
- [ ] **Step 5: Commit** `Add lava pools, lane markers and growing waves`.

### Task 3: The stage boss's attacks

**Files:**
- Create in `Code/Runtime/Enemies/Bosses/`: `TeleportAttack.cs`, `FlameWaveAttack.cs`, `LavaAttack.cs`
- Modify:
  - `Code/Runtime/Enemies/Enemy.cs`, `EnemySystem.cs`, `EnemyTickContext.cs`
  - `Code/Runtime/Skills/SkillTargeting.cs`, `Code/Runtime/Projectiles/ProjectileSystem.cs`, and the melee, Tremor and Orbiting Blades behaviours: use `IsTargetable` where they check `!IsDead` to choose or hit a target
  - `Code/Runtime/UI/BossHealthBar.cs`, `OffscreenBossArrows.cs`
- Test: new `StageBossAttackTests.cs`; `EnemyStatusTests.cs`, `ProjectileSystemTests.cs`, `OffscreenBossArrowsTests.cs`

**Interfaces:**
- **Consumes:** Task 1's `BossAttack`; Task 2's `Pool`, `Lane`, `FireWave`, `CountActive`.
- **Produces:**
  - `bool Enemy.IsHidden`, `internal void Enemy.SetHidden(bool)`, and `bool Enemy.IsTargetable`, which is `IsActive && !IsDead && !IsHidden`.
  - A hidden enemy:
    - is not drawn, deals no contact damage, and takes no damage or new status through `EnemySystem`;
    - still runs its behaviour and a burn that is already active;
    - becomes visible on `Initialize` and `ResetForPool`.
  - `EnemyTickContext.Arena`: a `Circle?` (Core struct with `Vector2 Centre`, `float Radius`), null until Task 4 supplies it.

- [ ] **Step 1: Write the failing tests**
  - **Hidden:** `HiddenEnemyTakesNoDamageOrStatus`, `HiddenEnemyIsNotTargetedOrHitByProjectiles`, `HiddenEnemyDealsNoContactDamage`, `BurnCanKillAHiddenBoss`, `ReusedEnemyIsVisible`, `HiddenBossHasNoArrow`.
  - **Teleport:** `TeleportLandsWhereThePlayerStood` (a strike of radius 2.5 there, 1.0 s; the boss moves there when it lands), `BossIsHiddenOnlyUntilItLands`, `StandsHalfASecondAfterLanding`.
  - **Four strikes** (a `StrikeAttack` with count 4, offset 4, radius 1.9): `FourStrikesSurroundTheBoss` (toward the player, opposite, both sides), `DiagonalsAreSafeWithinMeleeReach` (2.5 units from the boss on a diagonal → no damage; on the axis → damage).
  - **Flame wave:** `OneWaveAtThePlayer`, `SixWavesBelowHalfHealth` (60° apart, one at the player), `LanesShowTheDirectionsFirst` (0.9 s).
  - **Lava,** over 50 casts with different seeds and player positions inside an arena of radius 20:
    - `PoolsNeverStartOnThePlayer`: at least radius + 1 from the player's centre;
    - `PoolsStayInsideTheArenaAndNearThePlayer`: fully inside, centres within 10 units of the player;
    - `PoolsLeaveAPath`: at least 1.5 between edges, including pools that are still burning;
    - `NoMoreThanNinePools`: the attack refuses to begin at 9.
- [ ] **Step 2: Run.** Expected: compile errors.
- [ ] **Step 3: Implement.**
  - Teleport: hide and mark at `Begin`; at 1.0 s move to the target, show, finish.
  - Lava: rejection sampling, at most 20 tries per pool with the boss state's random; skip a pool that finds no place. Without an arena, only the distance rules apply.
- [ ] **Step 4: Run the whole suite.** Expected: PASS.
- [ ] **Step 5: Commit** `Add the stage boss's teleport, flame wave and lava`.

### Task 4: The ring of fire

**Files:**
- Create: `Code/Core/World/Circle.cs` (if not created in Task 3), `Code/Runtime/Stages/ArenaRingView.cs` next to `ObstacleView.cs`
- Modify: `Code/Core/World/StageWorld.cs`, `ObstacleField.cs`, `CollisionRules.cs`, `Code/Runtime/RunSession.cs` (the player is confined), `Code/Runtime/Enemies/Enemy.cs` (non-`Ordinary` roles are confined), `ObstacleView.cs`, `StageRoot.cs`, `Scenes/Stage.unity`
- Test: `StageWorldTests.cs`, `CollisionRulesTests.cs`, `EnemyObstacleTests.cs`

**Interfaces:**
- **Produces:**
  - `Circle? StageWorld.Arena`
  - `Circle StageWorld.RaiseArena(Vector2 centre, float radius)`: shifts the centre so that the circle fits the area, removes every obstacle that touches it, raises `ArenaChanged`, and returns the circle.
  - `void StageWorld.LowerArena()`; the obstacles do not come back.
  - `event Action ArenaChanged`
  - `Vector2 StageWorld.Resolve(Vector2 position, float radius, bool confined = false)`: confined circles also stay inside the arena.
  - `Vector2 StageWorld.FindSpawnPoint(…, bool confined = false)`: the point is also clamped into the arena. `SpawnDirector` passes it when it spawns or relocates a boss.

- [ ] **Step 1: Write the failing tests**
  - `ArenaConfinesOnlyConfinedCircles`.
  - `ArenaFitsInsideTheAreaCorner`: area 300 × 300 and centre (149, 149) → the circle lies inside the area and contains the player's position.
  - `ObstaclesInTheArenaAreGoneAndOthersRemain`: `PushOut` and `IsValidSpawn` both agree.
  - `LoweringFreesTheMovement`.
  - `BossStaysInTheArenaAndAChaserMayLeave`.
  - `ConfinedSpawnPointIsInTheArena`.
- [ ] **Step 2: Run.** Expected: compile errors.
- [ ] **Step 3: Implement.** `ArenaRingView` draws the limit with a `LineRenderer` (orange, width 0.5) that rises over 1 s. `ObstacleView` hides the obstacles the arena touched.
- [ ] **Step 4: Run the whole suite.** Expected: PASS.
- [ ] **Step 5: Commit** `Add a ring of fire that confines the player and bosses`.

### Task 5: Elites and escorts

**Files:**
- Create: `Code/Core/Enemies/EliteSettings.cs` (ScriptableObject), `Content/EliteSettings.asset`, `Code/Runtime/Enemies/EliteMarkerPool.cs`, `Prefabs/EliteMarker.prefab` (`Ring.png`, gold)
- Modify:
  - `Code/Runtime/Enemies/EnemySystem.cs`, `Enemy.cs`
  - every use of `Definition.CollisionRadius`, `Definition.ContactRange` and `Definition.Scale` on a living enemy → the enemy's own values: projectile, melee, Tremor, blades, `SpawnDirector`, `BossHealthBar`, `OffscreenBossArrows`, `ChargeAttack`
  - `Code/Core/Stages/SpawnSettings.cs`, `Code/Runtime/Spawning/SpawnDirector.cs`, `RunSession.cs`, `StageRoot.cs`
- Test: new `EliteTests.cs`; `SpawnDirectorTests.cs`, `RunSessionTests.cs`

**Interfaces:**
- **Produces:**
  - `EliteSettings`: health ×4, damage ×1.5, size ×1.3, stun ×0.5, XP ×5, Gold ×5 (certain), health-drop chance 0.25.
  - `EnemySystem(Enemy prefab, Transform container, EliteSettings elites = null, EliteMarkerPool markers = null)`
  - `Enemy EnemySystem.Spawn(EnemyDefinition definition, Vector2 position, float healthMultiplier = 1f, float damageMultiplier = 1f, bool elite = false)`
  - `bool Enemy.IsElite`, `float Enemy.CollisionRadius`, `float Enemy.ContactRange`, `float Enemy.Scale`, `int EnemySystem.EliteCount`
  - `struct Escort { EnemyDefinition Enemy; int Count; }` and `Escort[] BossEvent.Escorts`
  - `event Action<Enemy> SpawnDirector.BossSpawned`
  - `void SpawnDirector.SpawnEscorts(Escort[] escorts, Rect view)`

- [ ] **Step 1: Write the failing tests**
  - `EliteMultipliersApply`: a Heavy becomes 240 health × the minute, contact damage 6, scale and collision ×1.3.
  - `EliteStunLastsHalfAsLong`.
  - `EliteRewards`: XP ×5, certain Gold ×5.
  - `EliteCarriesAMarkerAndReturnsIt`.
  - `ReusedEliteIsOrdinaryAgain`.
  - `ElitesAreNotCulledButRelocated` and `ElitesDoNotCountTowardTheTarget`.
  - `EscortsArriveWithTheirBoss`: 2 at 600, none at 300.
- [ ] **Step 2: Run.** Expected: compile errors.
- [ ] **Step 3: Implement**, and set Stage01's 600 event to 2 elite Heavies. Content test `SecondMiniBossHasTwoEliteHeavies`.
- [ ] **Step 4: Run the whole suite and capture the 10:00 arrival in play mode.** Expected: PASS.
- [ ] **Step 5: Commit** `Add elites and bring two with the second mini-boss`.

### Task 6: Exploder

**Files:**
- Create: `Code/Runtime/Enemies/Behaviours/ExploderBehaviour.cs`, `Content/Enemies/Exploder.asset`, `ExploderBehaviour.asset`
- Modify: `EnemyTickBehaviour.cs`, `EnemyTickContext.cs`, `RunSession.cs`, `SpawnSettings.cs`, `SpawnSchedule.cs`, `SpawnDirector.cs`, `Stage01.asset`, `ContentCatalog.asset`
- Test: new `ExploderBehaviourTests.cs`; `SpawnDirectorTests.cs`, `StageContentTests.cs`

**Interfaces:**
- **Produces:**
  - `virtual void EnemyTickBehaviour.OnKilled(Enemy enemy, EnemyHazardSystem hazards)`, empty by default. `RunSession`'s kill handler calls it. Culling and clearing do not.
  - `EnemySystem EnemyTickContext.Enemies`, so a behaviour can despawn its own enemy.
  - `bool SpawnEntry.NotDuringBosses`: the refill skips the entry while a boss lives.

- [ ] **Step 1: Write the failing tests**
  - `StopsAndMarksAtTheTriggerDistance`: at 1.8 units, an ownerless strike of radius 2.5, 1.0 s, 12 × its damage multiplier.
  - `ExplodesAndIsGoneWithoutRewards`.
  - `KilledEarlyLeavesOneExplosion`, `KilledWhilePrimedLeavesNoSecondExplosion`.
  - `CulledExploderDoesNotExplode`.
  - `EntryPausesWhileABossLives`.
  - Content: exploder from 360, weight 0.5, `MaxShare` 0.03, `NotDuringBosses`; health 15, speed 3.4, contact damage 0, XP 2.
- [ ] **Step 2: Run.** Expected: compile errors.
- [ ] **Step 3: Implement; create the assets** (id `exploder`, scale 0.9, collision 0.45, tint (0.9, 0.1, 0.1)).
- [ ] **Step 4: Run the whole suite and capture an explosion in play mode.** Expected: PASS.
- [ ] **Step 5: Commit** `Add the exploder`.

### Task 7: Stage boss encounter

**Files:**
- Create: `Code/Core/Stages/StageBossSettings.cs`, `Code/Runtime/Spawning/StageBossEncounter.cs`, `Content/Enemies/StageBoss.asset`, `StageBossBehaviour.asset`, `Content/Enemies/BossAttacks/` `Teleport`, `FourStrikes`, `FlameWave`, `Lava`, and `Prefabs/StageBoss.prefab` (a variant of `Enemy.prefab` with a health bar)
- Modify: `StageDefinition.cs`, `SpawnDirector.cs`, `RunSession.cs`, `StageRoot.cs`, `Stage01.asset`, `ContentCatalog.asset`
- Test: new `StageBossEncounterTests.cs`; `StageContentTests.cs`

**Interfaces:**
- **Consumes:** `RaiseArena`, `BossSpawned`, `SpawnEscorts`, `Spawn(…, elite)`.
- **Produces:**
  - `StageBossSettings` on `StageDefinition`: ring radius 20, keep nearest 20, refill target 20, entries (Chaser weight 6, Charger weight 1), wave interval 30, waves (24 Chasers, 24 Runners, alternating), skip above 40.
  - `StageBossEncounter`: `bool IsActive`, `void Begin(Enemy boss, Vector2 player, Rect view)`, `void Tick(float runTime, float deltaTime, Vector2 player, Rect view)`, `void End()`.
  - `bool SpawnDirector.IsEncounterActive`: while true there is no refill, swarm or breather; culling, relocation and boss events go on.
  - `StageBossEncounter RunSession.Encounter`; it begins on `BossSpawned` with the `StageBoss` role.

- [ ] **Step 1: Write the failing tests**
  - `RingRisesAroundThePlayerWithTheBossInside`.
  - `CrowdIsBurntDownToTheNearestTwenty`: 60 Chasers, 10 ranged enemies and 3 exploders → the 20 nearest Chasers remain, with no rewards and no explosions.
  - `LivingMiniBossIsBroughtInside`.
  - `EscortsStayAndAreNotBurnt`.
  - `RefillHoldsTwenty`.
  - `WavesAlternateEveryThirtySeconds`, `WaveIsSkippedAboveForty`.
  - `NoGoldFromOrdinaryEnemiesOrElites`; a boss still gives its Gold.
  - `BeginTwiceIsHarmless` (a second stage boss from the developer tools).
  - Content: the stage boss at 900 with 4 elite Heavies and 2 elite Chargers; its role, resistances, attack list, shuffled order and rest of 2 s after 5; Lava and Teleport name each other in `NotAfter`.
- [ ] **Step 2: Run.** Expected: compile errors.
- [ ] **Step 3: Implement; create the assets** with the values of spec Section 7.2 (stopping distance 1.4, tint (1, 0.35, 0.05), telegraph width 2.6).
- [ ] **Step 4: Run the whole suite.** Expected: PASS.
- [ ] **Step 5: Commit** `Run the stage boss fight inside the ring`.

### Task 8: Victory and developer tools

**Files:**
- Modify: `RunSession.cs`, `Code/Runtime/LevelUp/LevelUpFlow.cs`, `StageBossEncounter.cs`, `DevToolsOverlay.cs`, `Assets/_Project/Localization/strings.txt` (`victory.title`, English "Victory", Turkish "Zafer"), `Scenes/Stage.unity`
- Rename: `DefeatOverlay.cs` → `RunEndOverlay.cs`, with one root per outcome
- Test: `RunSessionTests.cs`, `LevelUpFlowTests.cs`, `HudFeedbackTests.cs`, wherever the overlay is tested

**Interfaces:**
- **Produces:**
  - `bool RunSession.IsVictoryPending`
  - `const float RunSession.k_VictorySeconds = 1.5f`
  - `void RunSession.ClearEnemies()`, used by the developer Clear: despawns enemies, shots and hazards, and ends the encounter

- [ ] **Step 1: Write the failing tests**
  - `LastBossDeathWinsAfterTheDelay`: pending at once, `Ended(Victory)` after 1.5 s, not before.
  - `LivingMiniBossHoldsVictoryBack`.
  - `ClearDoesNotWin`.
  - `VictoryClearsTheFieldWithoutRewards`: no enemies, shots, hazards or arena; XP, Gold and kill events come only from the boss.
  - `PlayerCannotBeHurtWhilePending`, `DeathInTheSameFrameBeatsVictory`.
  - `NoLevelUpScreenDuringVictory`.
  - `OverlayShowsTheOutcome` for both outcomes.
  - `ClearEndsTheEncounter`: the arena is gone and the normal refill is back.
- [ ] **Step 2: Run.** Expected: FAIL or compile errors.
- [ ] **Step 3: Implement.** Add buttons for the stage boss, the exploder, an elite Heavy and an elite Charger to the Enemies tab, two per row. Check that the panel still fits a portrait screen.
- [ ] **Step 4: Run the whole suite and check the Console.** Expected: PASS.
- [ ] **Step 5: Commit** `Win the run when the last boss falls`.

### Task 9: Play-mode verification and tuning

- [ ] **Step 1: Capture** each attack, six waves, lava with a path, the ring, an elite, the victory.
- [ ] **Step 2: Measure the fight's length** with the play-mode bot at 15:00: levels 32–35, the full encounter, and a bot that walks out of markers and lava. At least 8 runs. Set the base health so that they take 60–90 s. Record the numbers.
- [ ] **Step 3: Measure again** the mini-boss at 10:00 with its two elites. Target 45–90 s.
- [ ] **Step 4: Run the whole suite and commit** `Tune the stage boss's health to a 60–90 s fight`.

### Task 10: Documentation and wrap-up

- [ ] **Step 1: Update the documents** as listed in spec Section 10 and bump their versions. Record all rulings and deferred findings in `TECHNICAL_DESIGN.md` Section 17 with a check-when trigger.
- [ ] **Step 2: Run the whole suite, a clean compile and `console status`.**
- [ ] **Step 3: Commit** `Record the phase 4c-2 decisions in the design documents`.
- [ ] **Step 4: Run the final whole-branch review on opus, then one fix pass.**
- [ ] **Step 5: Build the Android Dev APK** (Stage only). Verify the Redmi Note 8 Pro, then `adb install -r`.
- [ ] **Step 6: Present the A and B tests.** Push and open the PR only after the user's answers and fixes.
