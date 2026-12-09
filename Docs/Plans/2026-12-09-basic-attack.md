# Basic Attack Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (the project default, CLAUDE.md) to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The warrior's built-in basic attack, an automatic melee arc in the facing direction, plus enemy health, hit flash and death, on a minimal skill structure that phase 3 extends.

**Architecture:** Pure geometry (`ArcRules`) and `Health.Reset` live in `Game.Core`, test-first. Skills mirror the enemy behaviour pattern: a stateless `SkillBehaviour` asset creates per-skill state, `SkillSystem` (owned by `RunSession`) ticks the instances in step 4. All enemy damage goes through `EnemySystem.ApplyDamage`; dead enemies stay registered until `EnemySystem.RemoveDead()` in step 7.

**Tech Stack:** Unity 6000.3.11f1, C#, URP 2D, NUnit EditMode tests, Unity CLI (`unity` with `com.unity.pipeline`).

**Spec:** `Docs/Specs/2026-12-09-basic-attack-design.md`

## Global Constraints

- Branch `feature/basic-attack`; focused commits; stage explicit paths; include `.meta` files; no AI attribution lines.
- Assemblies: Core ← Runtime ← DevTools. Runtime never references DevTools. No interface with a single implementation, no skill-composition or stat-modifier framework, no knockback, no projectiles, no `RunEvents`/`EnemyKilled`/XP.
- `///` summaries reference the relevant `TECHNICAL_DESIGN.md` section, as in the existing code.
- No per-object `Update()` for gameplay; `RunSession.Tick` drives gameplay. No allocations in the per-frame skill or damage path.
- Level 1 prototype values: damage 10, cooldown 1.2 s, reach 2.0, angle 120°. Levels 2–5 hold the same values as placeholders (only Level 1 is used; values are [Open]).
- Feedback: swing visual about 0.15 s, translucent, exactly the hit area, drawn below enemies (enemy sorting order is −1, background −10); enemy white flash about 0.1 s of run time.
- Run commands from the project root. Tests: `unity command test run --mode editor [--filter <name>] --timeout 300`. Compile: `unity recompile`. Console: `unity command console status` (`consoleErrors: 0`). Check the open scene is not dirty before test runs.
- Scene and asset edits go through the running Editor (Unity CLI `script eval` or by hand), then targeted saves; never edit scene YAML directly.

## Review Focus

1. A long frame (a 1 s hitch) must not fire a burst of catch-up swings: at most one swing per tick, next swing at `runTime + cooldown`. Pinned in Task 3 (`AtMostOneSwingPerTick`).
2. A player who has not moved yet swings toward the default facing (`Vector2.right`), at run start. Pinned in Task 3 (`FirstSwingHappensAtRunStart`) and Task 4.
3. An enemy reused from the pool after dying comes back alive, at full health, with its tint (not stuck white). Pinned in Task 2 (`PooledEnemyReturnsAliveAtFullHealthWithItsTint`).
4. Several enemies killed by one swing are all removed in the same tick, and none deal contact damage first. Pinned in Task 2 (`RemoveDeadRemovesEveryDeadEnemyAndKeepsTheLiving`) and Task 4 (`SwingKillsAndRemovesEnemiesInTheSameTick`).
5. A second hit on an already dead (not yet removed) enemy changes nothing and returns 0. Pinned in Task 2 (`DeadEnemyTakesNoFurtherDamage`).

---

### Task 1: Arc geometry and Health.Reset (Core, test-first)

**Files:**
- Create: `Assets/_Project/Code/Core/Combat/ArcRules.cs`
- Modify: `Assets/_Project/Code/Core/Combat/Health.cs` (`Maximum` gets a private setter)
- Test: `Assets/_Project/Tests/EditMode/ArcRulesTests.cs`, `Assets/_Project/Tests/EditMode/HealthTests.cs`

**Interfaces:**
- Produces: `public static bool ArcRules.Contains(Vector2 origin, Vector2 facing, float reach, float cosHalfAngle, Vector2 point)`; `public void Health.Reset(float maximum)`.

- [ ] **Step 1: Write the failing tests.** `ArcRulesTests` (origin zero, facing right, reach 2, cos of 60° = 0.5): `ContainsPointInFront` ((1,0) → true); `ExcludesPointBeyondReach` ((2.01,0) → false); `ExcludesPointOutsideTheAngle` ((0,1) → false; (−1,0) → false); `BoundariesAreInclusive` ((2,0) → true; the point at 60° and distance 1.5, `(cos60°·1.5, sin60°·1.5)` → true); `PointAtOriginIsInside` → true; `FullCircleContainsEveryPointWithinReach` (cosHalfAngle = cos 180° = −1: (−1.9,0) and (0,−1.9) → true). Add to `HealthTests`: `ResetRestoresFullHealthAndClearsDeath` (kill a `Health(10)`, `Reset(25)` → `Current` 25, `Maximum` 25, `IsDead` false, and it takes damage again); `ResetWithNonPositiveMaximumThrows` (`Reset(0)` and `Reset(-1)` throw `ArgumentOutOfRangeException`).
- [ ] **Step 2: Run** `unity command test run --mode editor --filter "ArcRulesTests|HealthTests" --timeout 300`. Expected: compile failure / FAIL for the new tests.
- [ ] **Step 3: Implement.** `Contains`: squared distance ≤ reach²; a point at the origin returns true; otherwise `Vector2.Dot(facing, offset) >= cosHalfAngle * offset.magnitude` (one square root, no trigonometry; compare with a small tolerance, 1e-5, so exact boundary points pass). `Reset` validates like the constructor, then sets `Maximum`, `Current` and clears `IsDead`.
- [ ] **Step 4: Run** the same command. Expected: all PASS.
- [ ] **Step 5: Commit** `Add the arc containment rule and Health.Reset`.

### Task 2: Enemy health, damage, hit flash and death removal

**Files:**
- Modify: `Assets/_Project/Code/Runtime/Enemies/Enemy.cs`, `Assets/_Project/Code/Runtime/Enemies/EnemySystem.cs`
- Test: `Assets/_Project/Tests/EditMode/EnemyDamageTests.cs` (fixture set up like `EnemyContactTests`: prefab with a `SpriteRenderer` added before `Enemy`, `TestStillBehaviour`, a definition with `m_MaxHealth` 10 and a non-white `m_Tint`)

**Interfaces:**
- Consumes: `Health.Reset` (Task 1).
- Produces: `public bool Enemy.IsDead`; `public float EnemySystem.ApplyDamage(Enemy enemy, float damage, float runTime)` (returns damage taken); `public void EnemySystem.RemoveDead()`; `internal const float Enemy.k_HitFlashSeconds = 0.1f`.

- [ ] **Step 1: Write the failing tests:** `DamageReducesEnemyHealth` (ApplyDamage 4 → returns 4, `CurrentHealth` 6); `LethalHitMarksDeadButKeepsTheEnemyRegistered` (ApplyDamage 10 → `IsDead`, `ActiveCount` 1, `IsActive`); `DeadEnemyTakesNoFurtherDamage` (second ApplyDamage returns 0); `RemoveDeadRemovesEveryDeadEnemyAndKeepsTheLiving` (spawn 4, kill indices 0, 1 and 3 → after `RemoveDead` `ActiveCount` 1 and the survivor is the living one, still `IsActive`); `DeadEnemyDealsNoContactDamage` (enemy at the player, killed, then `Tick` → player still at 100); `HitFlashesWhiteThenReturnsToTint` (ApplyDamage 1 at run time 5 → renderer white; Tick at 5.05 → still white; Tick at 5.1 → the definition's tint); `PooledEnemyReturnsAliveAtFullHealthWithItsTint` (kill, `RemoveDead`, spawn again → same instance from the pool, not dead, health 10, renderer colour = tint).
- [ ] **Step 2: Run** `unity command test run --mode editor --filter EnemyDamageTests --timeout 300`. Expected: compile failure / FAIL.
- [ ] **Step 3: Implement.** `Enemy`: replace the `m_CurrentHealth` float with a `Health` created on the first `Initialize` and `Reset(definition.MaxHealth)` afterwards; `CurrentHealth`/`IsDead` read it (0 / false while pooled). `Initialize` also caches `m_Renderer` from `GetComponent` when null (Awake does not run in EditMode) and clears the flash. `internal float TakeDamage(float damage, float runTime)` applies `Health.ApplyDamage(damage, 0f)` (enemy defence is a non-goal), and when damage was taken sets the renderer white and the flash end to `runTime + k_HitFlashSeconds`. `Tick` first ends an elapsed flash (restore the tint), then returns if dead (no behaviour, no contact). `ResetForPool` clears the flash. `EnemySystem.ApplyDamage` returns 0 for a null, inactive, despawn-pending or dead enemy, otherwise forwards to `TakeDamage`. `RemoveDead` iterates the registry backwards and despawns each dead enemy (immediate swap-remove, outside the tick).
- [ ] **Step 4: Run** `EnemyDamageTests`, then the whole EditMode suite. Expected: all PASS (existing contact tests unchanged).
- [ ] **Step 5: Commit** `Give enemies health, a hit flash and deferred death removal`.

### Task 3: Skill structure and the melee arc behaviour

**Files:**
- Create (Core, `Assets/_Project/Code/Core/Skills/`): `SkillBehaviourState.cs`, `SkillBehaviour.cs`, `SkillDefinition.cs`
- Create (Runtime, `Assets/_Project/Code/Runtime/Skills/`): `SkillTickBehaviour.cs`, `SkillTickContext.cs`, `SkillInstance.cs`, `SkillSystem.cs`, `Behaviours/MeleeArcBehaviour.cs`
- Create assets: `Assets/_Project/Content/Skills/MeleeArcBehaviour.asset`, `Assets/_Project/Content/Skills/BasicAttack.asset` (ID `basic_attack`)
- Rename + modify: `Tests/EditMode/EnemyBehaviourRulesTests.cs` → `Tests/EditMode/StatelessBehaviourRulesTests.cs`
- Test: `Assets/_Project/Tests/EditMode/MeleeArcBehaviourTests.cs`

**Interfaces:**
- Consumes: `ArcRules.Contains` (Task 1); `EnemySystem.ApplyDamage`, `Enemy.IsDead` (Task 2).
- Produces:
  - `abstract class SkillBehaviourState` (Core, `[Serializable]`); `abstract class SkillBehaviour : ScriptableObject { abstract SkillBehaviourState CreateState(); }`; `SkillDefinition : ScriptableObject` with `string Id`, `SkillBehaviour Behaviour`.
  - `abstract class SkillTickBehaviour : SkillBehaviour { abstract void Tick(SkillInstance skill, SkillBehaviourState state, in SkillTickContext context, float deltaTime); }`
  - `readonly struct SkillTickContext(Vector2 playerPosition, Vector2 facing, EnemySystem enemies, float runTime)` with matching properties `PlayerPosition`, `Facing`, `Enemies`, `RunTime`.
  - `SkillInstance`: `SkillDefinition Definition`, `int Level` (1), `SkillBehaviourState State`, `event Action<Vector2, float, float> Activated` (direction, reach, angle in degrees), `internal void RaiseActivated(Vector2 direction, float reach, float angleDegrees)`.
  - `SkillSystem`: `SkillInstance Add(SkillDefinition definition)` (logs an error and returns null if the behaviour is not a `SkillTickBehaviour`), `IReadOnlyList<SkillInstance> Instances`, `void Tick(in SkillTickContext context, float deltaTime)`.
  - `MeleeArcBehaviour : SkillTickBehaviour` with `[Serializable] public struct Level { public float Damage, Cooldown, Reach, AngleDegrees; }`, private serialized `Level[] m_Levels` (5 entries, defaults per Global Constraints), `public Level GetLevel(int level)` (clamped to 1..length). Its state holds `float NextSwingTime` (starts at 0).

- [ ] **Step 1: Write the failing tests.** Rename the rule test class to `StatelessBehaviourRulesTests` and turn its three tests into `[TestCase(typeof(EnemyBehaviour))]` / `[TestCase(typeof(SkillBehaviour))]` cases (call `CreateState` through reflection). `MeleeArcBehaviourTests` (a behaviour instance with Level 1 = 10 / 1.2 / 2.0 / 120°, enemies of 10 health on `TestStillBehaviour`, player at origin, facing right): `HitsEnemiesInsideTheArcOnly` (enemies at (1,0) and (1.5,0.5) die; at (−1,0), (0,1.5) and (2.5,0) keep 10 health); `SwingsTowardTheFacingDirection` (facing up: (0,1) dies, (1,0) survives); `FirstSwingHappensAtRunStart` (Tick at run time 0 → `Activated` raised once with direction right, reach 2, angle 120); `RespectsItsCooldown` (swings at 0; no swing at 1.19; swings at 1.2); `AtMostOneSwingPerTick` (Tick at 0, then one Tick at run time 5 with deltaTime 5 → `Activated` count 2, the next swing at 6.2 not earlier); `SwingsWithNoEnemyInside` (empty registry → `Activated` raised); `GetLevelClampsToTheTable` (`GetLevel(0)` and `GetLevel(9)` return levels 1 and 5).
- [ ] **Step 2: Run** `unity command test run --mode editor --filter "MeleeArcBehaviourTests|StatelessBehaviourRulesTests" --timeout 300`. Expected: compile failure / FAIL.
- [ ] **Step 3: Implement** the types above. The swing: when `context.RunTime >= state.NextSwingTime`, compute `cos(angle/2)` once, iterate `context.Enemies.ActiveEnemies` by index, call `ApplyDamage` for each living enemy that `ArcRules.Contains`, set `NextSwingTime = RunTime + Cooldown`, then `skill.RaiseActivated(context.Facing, reach, angle)`. `SkillSystem.Tick` iterates `Instances` by index. Create the two assets through the Editor, with `BasicAttack.asset` pointing at `MeleeArcBehaviour.asset`.
- [ ] **Step 4: Run** the same filter, then the whole suite. Expected: all PASS.
- [ ] **Step 5: Commit** `Add the minimal skill structure and the melee arc basic attack`.

### Task 4: Wire skills and death resolution into the run tick

**Files:**
- Modify: `Assets/_Project/Code/Runtime/RunSession.cs`, `Assets/_Project/Code/Runtime/StageRoot.cs`, `Assets/_Project/Scenes/Stage.unity` (assign `BasicAttack.asset`)
- Test: `Assets/_Project/Tests/EditMode/RunSessionTests.cs`

**Interfaces:**
- Consumes: `SkillSystem`, `SkillTickContext` (Task 3); `EnemySystem.RemoveDead` (Task 2).
- Produces: `RunSession(PlayerMovement movement, PlayerHealth health, EnemySystem enemies, SkillSystem skills)`, `public SkillSystem RunSession.Skills`; `StageRoot` serialized `SkillDefinition m_BasicAttack`.

- [ ] **Step 1: Write the failing tests** in `RunSessionTests` (SetUp passes a `SkillSystem` holding a basic attack built from a test `MeleeArcBehaviour` with Level 1 values; enemies use `TestStillBehaviour` with 10 health and no contact damage): `SwingKillsAndRemovesEnemiesInTheSameTick` (two enemies at (1,0) and (1,0.3), one at (−1,0); one `Tick(0.016f)` → `ActiveCount` 1, the survivor is the one behind); existing tests updated to the new constructor.
- [ ] **Step 2: Run** `unity command test run --mode editor --filter RunSessionTests --timeout 300`. Expected: compile failure / FAIL.
- [ ] **Step 3: Implement.** `RunSession.Tick`: after the enemy tick, `Skills.Tick(new SkillTickContext(m_Movement.Position, m_Movement.FacingDirection, Enemies, RunTime), deltaTime)` (step 4), then `Enemies.RemoveDead()` (step 7), then the defeat check (step 8); update the class remarks' tick list. `StageRoot`: require `m_BasicAttack`, create the `SkillSystem`, `Add(m_BasicAttack)`, pass it to `RunSession`. Assign the asset on the Stage scene's StageRoot through the Editor and save the scene.
- [ ] **Step 4: Run** the whole suite and `unity command console status`. Expected: all PASS, 0 console errors.
- [ ] **Step 5: Commit** `Tick the basic attack and remove dead enemies in the run tick`.

### Task 5: Swing visual and developer row

**Files:**
- Create: `Assets/_Project/Code/Runtime/Skills/MeleeArcView.cs`, a material `Assets/_Project/Art/Placeholder/MeleeArc.mat` (shader `Universal Render Pipeline/2D/Sprite-Unlit-Default`)
- Modify: `Assets/_Project/Code/Runtime/StageRoot.cs`, `Assets/_Project/Scenes/Stage.unity` (child object `MeleeArcView` under the player with `MeshFilter`, `MeshRenderer`, sorting order −5), `Assets/_Project/Code/DevTools/DevToolsOverlay.cs`
- Test: `Assets/_Project/Tests/EditMode/MeleeArcViewTests.cs`

**Interfaces:**
- Consumes: `SkillInstance.Activated` (Task 3), `ArcRules.Contains` (Task 1), `MeleeArcBehaviour.GetLevel` (Task 3), `RunSession.Skills` (Task 4).
- Produces: `public static void MeleeArcView.BuildFan(Mesh mesh, float reach, float angleDegrees, int segments)`; `public void MeleeArcView.Initialize(SkillInstance skill)`; `StageRoot` serialized `MeleeArcView m_MeleeArcView`.

- [ ] **Step 1: Write the failing test** `FanMeshMatchesTheHitArea`: `BuildFan(mesh, 2f, 120f, 16)` → 18 vertices (centre + 17 rim), 16 triangles, every vertex `ArcRules.Contains(origin, right, 2, cos60°, v)`, and the rim's first and last vertices at ±60° on distance 2 (within 1e-4). The fan is built facing local +X.
- [ ] **Step 2: Run** `unity command test run --mode editor --filter MeleeArcViewTests --timeout 300`. Expected: compile failure / FAIL.
- [ ] **Step 3: Implement.** `MeleeArcView`: on `Activated`, rebuild the mesh only when reach or angle changed, rotate to the direction (`Mathf.Atan2`), enable the renderer and the component, hide after 0.15 s (`Time.time`, as `PlayerHitFeedback`), then disable the component. Translucent white vertex colour (alpha about 0.25; tune by eye in linear colour space). Unsubscribe in `OnDestroy`. `StageRoot` requires `m_MeleeArcView` and initializes it with the basic attack instance. DevTools: a read-only row in the expanded panel, `Atk 10 · 1.2s · R2 · 120°`, read from the first skill instance whose behaviour is a `MeleeArcBehaviour`; cached string rebuilt only when the values change (no per-frame allocation). Wire the scene objects through the Editor and save.
- [ ] **Step 4: Run** the whole suite, `unity recompile`, `unity command console status`; enter Play mode briefly and capture the Game view. Expected: all PASS, 0 console errors, the arc visible in the capture.
- [ ] **Step 5: Commit** `Show the melee swing and the basic attack values in the developer panel`.

### Task 6: Final verification

- [ ] **Step 1:** Whole EditMode suite, clean compile, clean Console; Stage scene saved and not dirty.
- [ ] **Step 2:** Play-mode check in the Editor: spawn about 20 Chasers through the developer panel; a moving player survives and kills, a still player is overwhelmed from behind. Tune Level 1 values in the Inspector only if clearly wrong, and record any change in the spec.
- [ ] **Step 3:** Final whole-branch review, fix pass, PR. Report A. Unity Editor and B. Android device manual tests (device test recommended; tell the user to connect the phone before building).
