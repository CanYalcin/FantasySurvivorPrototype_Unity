# XP Pickups Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (the project default, CLAUDE.md) to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Killed enemies drop XP pickups that the player collects with a pickup radius; XP fills a top-of-screen bar and raises the level (level-ups queued for phase 3); the health bar moves above the player.

**Architecture:** `RunState` (Core) holds level and XP with a pure XP curve from `EconomyConfig`. `PickupSystem` (Runtime) mirrors `EnemySystem`: pooled `Pickup` objects, a registry, a central tick in step 6 (magnet, collection, bounded merging). `RunSession` resolves deaths in step 7 (drops, `RunEvents.EnemyKilled`) and stops the frame when the player dies in step 3. All XP goes through `RunSession.AddXp`, which raises `RunEvents.LevelGained`.

**Tech Stack:** Unity 6000.3.11f1, C#, URP 2D, uGUI + TextMeshPro, NUnit EditMode tests, Unity CLI.

**Spec:** `Docs/Specs/2026-12-09-xp-pickups-design.md`

## Global Constraints

- Branch `feature/xp-pickups`; focused commits; explicit staging with `.meta` files; no AI attribution lines.
- Core ← Runtime ← DevTools. No interface with a single implementation, no StatBlock, no level-up interface, no timer/pause, no Gold.
- `///` summaries reference `TECHNICAL_DESIGN.md` sections. No per-object gameplay `Update()`. No per-frame allocations in pickup, XP or HUD paths.
- Starting values, all [Open]: XP curve base 5, growth 3; pickup radius 1.5; collect radius 0.3; pulled speed starts at 5 and accelerates to max 12 units/s; soft cap 300; merge distance 10; merge radius 1.5; at most 4 merges per frame; candidate budget 16 per frame; Chaser XP reward 1; tier thresholds 5 and 20.
- Drawing order: background −10, melee arc −5, pickups −2, enemies −1, player 0, health bar 10/11.
- Commands from the project root: `unity recompile`; `unity command test run --mode editor [--filter <single partial name>] --timeout 300`; `unity command console status` (`consoleErrors: 0`). Check the open scene is not dirty before test runs. Scene/asset edits through the running Editor (`script eval`), targeted saves.

## Review Focus

1. A pickup reused from the pool after being pulled must start still and with its new value. Pinned in Task 2 (`ReusedPickupIsNotPulledAndHasItsNewValue`).
2. One large (merged) pickup crossing several thresholds: value 40 at level 1 gives level 5 with 2 XP left and 4 pending. Pinned in Task 1 (`OneLargeGainCrossesSeveralLevels`).
3. A pulled pickup must catch a player running straight away at full speed. Pinned in Task 2 (`PulledPickupCatchesAFleeingPlayer`).
4. While over the cap, on-screen, nearby or pulled pickups never merge. Pinned in Task 2 (`OnlyCandidatesMerge`).
5. An enemy whose XP reward is 0 drops nothing (later content, distant-removal semantics). Pinned in Task 3 (`ZeroRewardDropsNoPickup`).

---

### Task 1: Run progress and XP curve (Core), RunPhase rename

**Files:**
- Modify: `Code/Runtime/RunController.cs` (enum `RunState` → `RunPhase`, property `State` → `Phase`), `Code/Runtime/RunSession.cs`, `Code/Runtime/UI/DefeatOverlay.cs` if it reads `State`, `Tests/EditMode/RunControllerTests.cs`, `Tests/EditMode/RunSessionTests.cs`
- Create: `Code/Core/Progress/XpCurve.cs`, `Code/Core/Progress/EconomyConfig.cs`, `Code/Core/Progress/RunState.cs`, asset `Content/EconomyConfig.asset`
- Test: `Tests/EditMode/RunStateTests.cs`

(All paths under `Assets/_Project/`.)

**Interfaces:**
- Produces: `public static int XpCurve.ToNextLevel(int level, int baseXp, int growth)`; `EconomyConfig : ScriptableObject` with private serialized `m_XpBase = 5`, `m_XpGrowth = 3` and `int XpToNextLevel(int level)`; `RunState(EconomyConfig economy)` with `int Level`, `int Xp`, `int XpToNextLevel`, `int PendingLevelUps`, `event Action XpChanged`, `int AddXp(int amount)` (returns levels gained; raises `XpChanged` when anything changed).

- [ ] **Step 1: Rename** the enum and property (mechanical; compile + whole suite green, then commit `Rename the run lifecycle enum to RunPhase`).
- [ ] **Step 2: Write the failing tests** `RunStateTests`: `CurveStepsAreFiveEightEleven` (`ToNextLevel(1/2/3, 5, 3)` → 5, 8, 11); `StartsAtLevelOneWithNoXp` (Level 1, Xp 0, XpToNextLevel 5, Pending 0); `GainBelowThresholdKeepsLevel` (AddXp 3 → returns 0, Xp 3); `ExactThresholdLevelsUp` (AddXp 5 → returns 1, Level 2, Xp 0, XpToNextLevel 8, Pending 1); `SurplusCarriesOver` (AddXp 7 → Level 2, Xp 2); `OneLargeGainCrossesSeveralLevels` (AddXp 40 → returns 4, Level 5, Xp 2, Pending 4); `NonPositiveAmountIsIgnored` (AddXp 0 and −3 → nothing changes, `XpChanged` not raised); `XpChangedIsRaisedOncePerGain`.
- [ ] **Step 3: Run** `--filter RunStateTests`. Expected: compile failure.
- [ ] **Step 4: Implement**; create `Content/EconomyConfig.asset` through the Editor.
- [ ] **Step 5: Run** `RunStateTests`, then the whole suite. Expected: PASS.
- [ ] **Step 6: Commit** `Add run progress with a temporary XP curve`.

### Task 2: Pickup system

**Files:**
- Create: `Code/Runtime/Pickups/Pickup.cs`, `Code/Runtime/Pickups/PickupSystem.cs`, `Code/Runtime/Pickups/PickupSettings.cs`, `Code/Runtime/Pickups/PickupTickContext.cs`, `Code/Core/Progress/PickupTiers.cs`; prefab `Prefabs/Pickup.prefab` (Circle sprite, sorting −2)
- Test: `Tests/EditMode/PickupSystemTests.cs`

**Interfaces:**
- Produces:
  - `[Serializable] struct PickupSettings` with public fields and the Global Constraints defaults via `static PickupSettings Default`: `PickupRadius 1.5`, `CollectRadius 0.3`, `StartSpeed 5`, `Acceleration 20`, `MaxSpeed 12`, `SoftCap 300`, `MergeDistance 10`, `MergeRadius 1.5`, `MaxMergesPerFrame 4`, `CandidateBudget 16`.
  - `static int PickupTiers.TierFor(int value)` → 0 below 5, 1 below 20, else 2.
  - `Pickup : MonoBehaviour`: `int Value`, `bool IsPulled`, `Vector2 Position`, `bool IsActive`; serialized per-tier colours and scales; `internal` registry index and despawn-pending like `Enemy`.
  - `readonly struct PickupTickContext(Vector2 playerPosition, Rect visibleWorldArea)`.
  - `PickupSystem(Pickup prefab, Transform container, PickupSettings settings)`: `Pickup Spawn(int value, Vector2 position)` (null for value ≤ 0), `IReadOnlyList<Pickup> ActivePickups`, `int ActiveCount`, `int TotalXpDropped` (sum of spawned values), `int Tick(in PickupTickContext context, float deltaTime)` (returns XP collected this frame), `void DespawnAll()`.

- [ ] **Step 1: Write the failing tests** (pickups spawned with `PickupSettings.Default`, player at origin, visible area `Rect(-5,-3,10,6)` unless stated): `TierThresholds` (1→0, 4→0, 5→1, 19→1, 20→2); `ZeroValueSpawnsNothing`; `PickupInsideRadiusIsPulled` ((1,0) moves toward origin after one tick; (3,0) stays); `PulledPickupKeepsComingAfterThePlayerLeaves` (pull at origin, then player at (−4,0): it keeps moving and is collected within 2 s of ticks); `PulledPickupCatchesAFleeingPlayer` (pulled at (1.4,0); player moves away along −x at 5 u/s each tick; collected within 3 s); `CollectionReturnsItsXpAndDespawns` (pickup of 3 at (0.2,0) → Tick returns 3, ActiveCount 0); `ReusedPickupIsNotPulledAndHasItsNewValue`; `NothingMergesAtOrBelowTheCap`; `MergingPreservesTotalXp` (cap lowered to 2 in a test settings copy; 6 candidates of value 1 in pairs 1 unit apart at x ≥ 20 → after enough ticks the sum of values is still 6 and the count dropped); `OnlyCandidatesMerge` (cap 0; an on-screen pair, a pair within merge distance of the player but off-screen, and a pulled pair never merge); `AtMostFourMergesPerFrame` (cap 0; 20 candidate pairs → after one tick count dropped by ≤ 4); `NoCandidatePairDeletesNothing` (cap 0; candidates 5 units apart → count unchanged); `TotalXpDroppedCountsSpawnedValues`.
- [ ] **Step 2: Run** `--filter PickupSystemTests` and `--filter PickupTiers` (part of the same file). Expected: compile failure.
- [ ] **Step 3: Implement.** Mirror `EnemySystem` (ObjectPool, swap-remove registry, deferred despawn while ticking). Tick per pickup: if not pulled and within `PickupRadius`, mark pulled with `StartSpeed`; if pulled, `speed = min(speed + Acceleration·dt, MaxSpeed)` and move toward the player; collect when within `CollectRadius` (also for pickups spawned inside it). Merging runs after movement only while `ActiveCount > SoftCap`: a rotating cursor examines up to `CandidateBudget` pickups; for a candidate (outside `visibleWorldArea`, distance > `MergeDistance`, not pulled) search the registry for another candidate within `MergeRadius`, add the donor's value to the receiver (update its tier), despawn the donor; stop after `MaxMergesPerFrame`. Create the prefab through the Editor.
- [ ] **Step 4: Run** the filter, then the whole suite. Expected: PASS.
- [ ] **Step 5: Commit** `Add pooled XP pickups with magnet, collection and bounded merging`.

### Task 3: Run events, drops and the run tick

**Files:**
- Create: `Code/Runtime/RunEvents.cs`
- Modify: `Code/Core/Enemies/EnemyDefinition.cs` (`m_XpReward`, int, default 1, `Min(0)`), `Code/Runtime/Enemies/EnemySystem.cs` (`RemoveDead(Action<Enemy> onKilled)`), `Code/Runtime/RunSession.cs`, `Code/Runtime/StageRoot.cs`, `Stage.unity`
- Test: `Tests/EditMode/RunSessionTests.cs`, `Tests/EditMode/EnemyDamageTests.cs` (RemoveDead signature)

**Interfaces:**
- Consumes: `RunState`, `EconomyConfig` (Task 1); `PickupSystem`, `PickupTickContext`, `PickupSettings` (Task 2).
- Produces: `RunEvents` with `event Action<EnemyDefinition, Vector2> EnemyKilled`, `event Action<int> LevelGained` and internal raise methods; `RunSession(PlayerMovement, PlayerHealth, EnemySystem, SkillSystem, PickupSystem, RunState, RunEvents)`; `RunSession.Pickups`, `RunSession.Progress` (the `RunState`), `RunSession.Events`; `void RunSession.Tick(float deltaTime, Rect visibleWorldArea)`; `int RunSession.AddXp(int amount)` (raises `LevelGained(newLevel)` once per level gained).

- [ ] **Step 1: Write the failing tests** in `RunSessionTests` (enemies with 10 health on `TestStillBehaviour`): `KillsDropPickupsAndRaiseEnemyKilled` (two enemies in the arc → after one tick 2 pickups of value 1 at their positions, `EnemyKilled` raised twice); `ZeroRewardDropsNoPickup`; `DeathFrameGrantsNothing` (player health set low via `TakeDamage(99.5f)`, an enemy with contact damage 5 at the player and one in the arc → after one tick: run `Ended`, the arc enemy still has 10 health, 0 pickups, `Progress.Xp` 0); `CollectingRaisesLevelGained` (pickup of value 5 spawned at the player → after one tick `Progress.Level` 2, `LevelGained(2)` raised once); `AddXpRaisesLevelGainedPerLevel` (`AddXp(13)` → `LevelGained` with 2 then 3). Update existing tests to the new constructor and `Tick` signature.
- [ ] **Step 2: Run** `--filter RunSessionTests`. Expected: compile failure.
- [ ] **Step 3: Implement.** `RunSession.Tick`: step 3 enemies, then `if (PlayerHealth.IsDead) { EndRun(Defeat); return; }`; step 4 skills; step 6 `AddXp(Pickups.Tick(...))`; step 7 `Enemies.RemoveDead(m_OnEnemyKilled)` with a delegate cached in the constructor (raises `EnemyKilled`, spawns `definition.XpReward` at the position); step 8 defeat check. Update the class remarks. `StageRoot`: serialized `EconomyConfig m_Economy`, `Pickup m_PickupPrefab`, `Transform m_PickupContainer`, `PickupSettings m_PickupSettings = PickupSettings.Default`; creates `RunEvents`, `RunState`, `PickupSystem`; computes the visible area from `Camera.main` (orthographic size × aspect) each `Update`. Wire the scene (Pickups container, prefab, EconomyConfig) through the Editor and save.
- [ ] **Step 4: Run** the whole suite; `unity command console status`. Expected: PASS, 0 errors.
- [ ] **Step 5: Commit** `Drop XP pickups on kills, stop the death frame, and raise run events`.

### Task 4: HUD — health bar above the player, XP bar

**Files:**
- Modify: `Code/Runtime/UI/HealthBar.cs` (drive a world-space fill `Transform` instead of a UI image), `Tests/EditMode/HealthBarTests.cs`, `Stage.unity`, `Code/Runtime/StageRoot.cs`
- Create: `Code/Runtime/UI/XpBar.cs`, sprite `Art/Placeholder/Square.png` (white, 4×4)
- Test: `Tests/EditMode/XpBarTests.cs`

**Interfaces:**
- Consumes: `RunState.XpChanged`, `Level`, `Xp`, `XpToNextLevel` (Task 1).
- Produces: `HealthBar` with serialized `Transform m_Fill` (left-anchored: `localScale.x = fraction`, x position keeps the left edge fixed); `XpBar.Initialize(RunState progress)` with serialized `RectTransform m_Fill` and `TMP_Text m_LevelText`; `StageRoot` serialized `XpBar m_XpBar`.

- [ ] **Step 1: Write the failing tests.** Adapt `HealthBarTests` to the fill `Transform` (`ShowsTheHealthFraction` → `localScale.x` 0.5, and the left edge stays at the same x; the regeneration tests unchanged in intent). `XpBarTests`: `StartsEmptyAtLevelOne` (fill `anchorMax.x` 0, text "Lv 1"); `FillFollowsXp` (AddXp 2 → 0.4); `LevelUpResetsFillAndUpdatesText` (AddXp 6 → text "Lv 2", fill 1/8).
- [ ] **Step 2: Run** `--filter HealthBarTests` and `--filter XpBarTests`. Expected: FAIL / compile failure.
- [ ] **Step 3: Implement.** `XpBar` uses `SetText("Lv {0}", level)`. Scene through the Editor: remove the screen-space health bar; under the player add `HealthBar` (background and fill `SpriteRenderer`s with Square.png, about 1.2 × 0.15 units, about 0.75 above the player centre, sorting 10/11, dark background, red fill); under SafeAreaRoot add a full-width XP bar at the top (about 24 canvas units tall, blue fill, "Lv 1" TMP text at its right end, LiberationSans SDF). `StageRoot` initializes `m_XpBar` with the run's `RunState`.
- [ ] **Step 4: Run** the whole suite, console, then a Play-mode capture. Expected: PASS, 0 errors, the health bar above the player and the XP bar at the top.
- [ ] **Step 5: Commit** `Move the health bar above the player and add the XP bar`.

### Task 5: Developer tools

**Files:**
- Modify: `Code/DevTools/DevToolsOverlay.cs`

**Interfaces:**
- Consumes: `RunSession.AddXp`, `Progress`, `Pickups.ActiveCount`, `Pickups.TotalXpDropped`, `Pickups.Spawn` (Tasks 2–3); `XpBar` (Task 4).

- [ ] **Step 1: Implement.**
  - Top inset: when a `XpBar` exists in the loaded scene, the overlay's top edge sits a margin below the XP bar's bottom, read from its `RectTransform` world corners (screen pixels for an overlay canvas); otherwise the existing 16 dp margin.
  - Row: `Lv 3  XP 4/11  pending 2` readout + "+XP 10" button (`RunSession.AddXp(10)`).
  - Row: `Pickups 312  dropped 1450 XP` readout + "Spawn 50 pickups" button (50 × value 1 at `RandomPointOutsideView`).
  - Cached strings rebuilt only when values change.
- [ ] **Step 2: Verify:** recompile, whole suite, console; Play-mode capture with the panel expanded in landscape. Expected: 0 errors, overlay below the XP bar.
- [ ] **Step 3: Commit** `Add XP and pickup developer controls and move the overlay below the XP bar`.

### Task 6: Documentation and final verification

- [ ] **Step 1: Docs** per spec Section 7.7: GDD and SCOPE HUD layout and queued level-ups; TECH Sections 6 (tick order with the death-frame stop), 7.8 (starting values, [Open]), 7.9 (HUD placement), the `RunPhase` name; Section 17 (close "kills in the defeat frame", move "enemies stay white" to the art phase, keep the pause row, add this slice's rulings and deferred minors).
- [ ] **Step 2:** Whole suite, clean compile and Console, Stage scene saved. Commit `Record the XP pickups decisions in the design documents`.
- [ ] **Step 3:** Final whole-branch review, one fix pass, push, PR. Android Dev build installed on the verified Redmi Note 8 Pro. Report A. Editor and B. device manual tests (spec Section 8).
