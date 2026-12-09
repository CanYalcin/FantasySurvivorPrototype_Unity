# Combat Health Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (the project default, CLAUDE.md) to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make the player vulnerable: contact damage from enemies, defence, regeneration, a health bar with readable damage feedback, and a minimal run end at zero health.

**Architecture:** Pure rules (`DamageRules`, `Health`) live in `Game.Core` and are built test-first. Thin Runtime components (`PlayerHealth`, HUD views) read Inspector values and raise plain C# events; `StageRoot` wires them. The contact check is shared in `Enemy`, after the behaviour's tick. `RunController` gives the run a Playing/Ended state.

**Tech Stack:** Unity 6000.3.11f1, C#, uGUI, NUnit EditMode tests, Unity CLI (`unity` with `com.unity.pipeline`).

**Spec:** `Docs/Specs/2026-12-09-combat-health-design.md`

## Global Constraints

- Branch `feature/combat-health`; focused commits; stage explicit paths; include `.meta` files; no AI attribution lines.
- Assemblies: Core ← Runtime ← DevTools. Runtime never references DevTools. No new interface with a single implementation; no stat framework; no `RunEvents` yet.
- `///` summaries reference the relevant `TECHNICAL_DESIGN.md` section, as in the existing code.
- No per-object `Update()` for gameplay; `RunSession.Tick` drives gameplay. Avoid allocations in per-frame paths.
- Prototype values (not balance decisions): player max health 100, regeneration 0.5/s, defence 0; Chaser contact damage 1 (lowered from 5 during implementation, see the spec Section 6.3), range 1.1, cooldown 1.0 s.
- Feedback constants: hit tint at most once per 0.3 s, lasting about 0.1 s; low-health threshold 30% of maximum; safe-area extra margin 16 dp (160 dpi fallback).
- Run commands from the project root `FantasySurvivorPrototype/`. Tests: `unity command test run --mode editor [--filter <name>]`. Compile: `unity recompile`. Console: `unity command console status` (groundTruth `consoleErrors: 0`).
- Scene edits (Stage.unity) are made through the running Editor (Unity CLI `script eval` or by hand) and the scene is saved; never edit scene YAML directly.

## Review Focus

1. Several enemies hit in the same frame as the killing blow: `Died` fires once and `EndRun` runs once. Pinned by Task 1 (`DeathHappensExactlyOnce`) and Task 2 (`SecondEndRunIsIgnored`).
2. An enemy reused from the pool must not keep its previous contact cooldown: it can hit on its first contact. Pinned by the reset in Task 4 Step 3 and checked in Task 6's manual test.
3. While developer invulnerability is on, damage changes nothing and shows no tint. Pinned in Task 4 (`TakeDamage` returns before reaching `Health`) and Task 6's manual test.
4. Regeneration never revives a dead player. Pinned by Task 1 (`DeadHealthIgnoresDamageHealingAndRegeneration`).
5. The Editor reports `Screen.dpi` as 0 on some setups: the safe-area margin must still be 16 dp at 160 dpi, not zero or infinite. Pinned by Task 5's `SafeAreaFitter` fallback and its Device Simulator check.

---

### Task 1: Damage rules and Health (Core, test-first)

**Files:**
- Create: `Assets/_Project/Code/Core/Combat/DamageRules.cs`
- Create: `Assets/_Project/Code/Core/Combat/Health.cs`
- Test: `Assets/_Project/Tests/EditMode/DamageRulesTests.cs`
- Test: `Assets/_Project/Tests/EditMode/HealthTests.cs`

**Interfaces:**
- Produces (namespace `Game.Core`):
  - `public static class DamageRules { public static float Reduce(float baseDamage, float defence); }`
  - `public sealed class Health` with `Health(float maximum)` (throws `ArgumentOutOfRangeException` if `maximum <= 0`), `float Current`, `float Maximum`, `bool IsDead`, `float ApplyDamage(float baseDamage, float defence)` (returns damage taken), `float Heal(float amount)` (returns amount healed), `float Regenerate(float ratePerSecond, float deltaTime)` (returns amount healed).

- [ ] **Step 1: Write the failing tests**

`DamageRulesTests`:
```csharp
[Test] public void ZeroDefenceTakesFullDamage() => Assert.That(DamageRules.Reduce(10f, 0f), Is.EqualTo(10f).Within(1e-5f));
[Test] public void HundredDefenceHalvesDamage() => Assert.That(DamageRules.Reduce(10f, 100f), Is.EqualTo(5f).Within(1e-5f));
[Test] public void TwoHundredDefenceLeavesAThird() => Assert.That(DamageRules.Reduce(9f, 200f), Is.EqualTo(3f).Within(1e-5f));
[Test] public void NegativeDefenceCountsAsZero() => Assert.That(DamageRules.Reduce(10f, -50f), Is.EqualTo(10f).Within(1e-5f));
[Test] public void NegativeBaseDamageCountsAsZero() => Assert.That(DamageRules.Reduce(-5f, 0f), Is.EqualTo(0f));
```

`HealthTests`:
- `StartsFull`: `new Health(100f)` → `Current == 100`, `Maximum == 100`, `!IsDead`.
- `DamageReducesHealthThroughDefence`: `ApplyDamage(10f, 100f)` returns 5 and leaves `Current == 95`.
- `HealthNeverGoesBelowZero`: on `new Health(10f)`, `ApplyDamage(50f, 0f)` returns 10 and `Current == 0`.
- `DeathHappensExactlyOnce`: after a lethal hit `IsDead`; a second `ApplyDamage(5f, 0f)` returns 0.
- `DeadHealthIgnoresDamageHealingAndRegeneration`: after death, `Heal(10f)` and `Regenerate(5f, 1f)` return 0 and `Current` stays 0.
- `HealingIsClampedToMaximum`: at 95/100, `Heal(20f)` returns 5 and `Current == 100`.
- `NegativeHealingDoesNothing`: `Heal(-5f)` returns 0.
- `RegenerationHealsRateTimesTime`: at 90/100, `Regenerate(0.5f, 4f)` returns 2 and `Current == 92`.
- `SmallHitsAccumulate`: 100 calls of `ApplyDamage(0.01f, 0f)` leave `Current` at 99 within 1e-3.
- `NonPositiveMaximumThrows`: `Assert.Throws<ArgumentOutOfRangeException>(() => new Health(0f))`.

- [ ] **Step 2: Run the tests to verify they fail**

Run: `unity recompile` → expected: compile errors naming `DamageRules` and `Health` (types not defined).

- [ ] **Step 3: Implement `DamageRules.Reduce` and `Health`**

`Reduce` = `max(0, baseDamage) × 100 / (100 + max(0, defence))`. `Health` holds `float` current and maximum; `ApplyDamage` uses `DamageRules.Reduce`; a dead instance returns 0 from every method. Summaries reference `TECHNICAL_DESIGN.md` Section 7.1.

- [ ] **Step 4: Run the tests to verify they pass**

Run: `unity command test run --mode editor --filter Health` and `--filter DamageRules` → expected: all PASS. Then the full EditMode run → all PASS.

- [ ] **Step 5: Commit**

```bash
git add Assets/_Project/Code/Core/Combat Assets/_Project/Code/Core/Combat.meta Assets/_Project/Tests/EditMode/DamageRulesTests.cs* Assets/_Project/Tests/EditMode/HealthTests.cs*
git commit -m "Add damage rules and health model"
```

---

### Task 2: Run controller (test-first)

**Files:**
- Create: `Assets/_Project/Code/Runtime/RunController.cs`
- Modify: `Assets/_Project/Tests/EditMode/Game.Tests.asmdef` (add `"Game.Runtime"` to `references`; technical design Section 3 allows it where needed)
- Test: `Assets/_Project/Tests/EditMode/RunControllerTests.cs`

**Interfaces:**
- Produces (namespace `Game.Runtime`):
  - `public enum RunState { Playing, Ended }`, `public enum RunOutcome { Victory, Defeat }`
  - `public sealed class RunController` with `RunState State` (starts `Playing`), `RunOutcome Outcome` (valid once ended), `event Action<RunOutcome> Ended`, `bool EndRun(RunOutcome outcome)` (true only for the first call).

- [ ] **Step 1: Write the failing tests**

- `StartsPlaying`: `new RunController().State == RunState.Playing`.
- `EndRunEndsTheRunWithTheOutcome`: `EndRun(RunOutcome.Defeat)` returns true; `State == Ended`; `Outcome == Defeat`; the `Ended` handler received `Defeat` once.
- `SecondEndRunIsIgnored`: after `EndRun(Defeat)`, `EndRun(Victory)` returns false, `Outcome` stays `Defeat`, and the handler was called exactly once.

- [ ] **Step 2: Run to verify failure**

Run: `unity recompile` → expected: compile errors for `RunController`.

- [ ] **Step 3: Implement `RunController`**

Plain class; summary references `TECHNICAL_DESIGN.md` Section 6 and states that settlement and Results are added in phase 4.

- [ ] **Step 4: Run to verify pass**

Run: `unity command test run --mode editor --filter RunController` → PASS; full EditMode run → all PASS.

- [ ] **Step 5: Commit**

```bash
git add Assets/_Project/Code/Runtime/RunController.cs* Assets/_Project/Tests/EditMode/Game.Tests.asmdef Assets/_Project/Tests/EditMode/RunControllerTests.cs*
git commit -m "Add a minimal run controller"
```

---

### Task 3: Enemy contact configuration and its rule test

**Files:**
- Modify: `Assets/_Project/Code/Core/Enemies/EnemyDefinition.cs`
- Modify: `Assets/_Project/Content/Enemies/Chaser.asset` (through the Editor)
- Modify: `Docs/TECHNICAL_DESIGN.md` Section 7.3
- Test: `Assets/_Project/Tests/EditMode/EnemyContactRulesTests.cs`

**Interfaces:**
- Produces on `EnemyDefinition`: `float ContactDamage` (serialized `m_ContactDamage`, `[Min(0)]`, default 0 = no contact damage), `float ContactRange` (`m_ContactRange`, `[Min(0)]`, default 1), `float ContactCooldown` (`m_ContactCooldown`, `[Min(0.05f)]`, default 1), under a `[Header("Contact")]`.
- Consumes: `ChaseBehaviour.StoppingDistance` (already public).

- [ ] **Step 1: Write the failing test**

`EnemyContactRulesTests`:
- `AtLeastOneContactEnemyExists`: among all `EnemyDefinition` assets (`AssetDatabase.FindAssets("t:EnemyDefinition")`), at least one has `ContactDamage > 0` (guards against a vacuous pass).
- `ContactRangeIsLongerThanStoppingDistance`: for every definition with `ContactDamage > 0` whose `Behaviour` is a `ChaseBehaviour`, `ContactRange > StoppingDistance`; the failure message lists the offending asset names.

- [ ] **Step 2: Run to verify failure**

Run: `unity recompile` → expected: compile errors for `ContactDamage` / `ContactRange`.

- [ ] **Step 3: Add the three fields to `EnemyDefinition`, then set the Chaser asset**

After recompiling, set `Chaser.asset` to damage 5 (later lowered to 1, see the spec Section 6.3), range 1.1, cooldown 1.0 through the Editor and save only that asset (`AssetDatabase.SaveAssetIfDirty`).

- [ ] **Step 4: Run to verify pass**

Run: `unity command test run --mode editor --filter EnemyContactRules` → PASS; full EditMode run → all PASS.

- [ ] **Step 5: Update `TECHNICAL_DESIGN.md` Section 7.3**

Replace the sentence about the Editor validation warning with: the rule is enforced by an EditMode content test, because `EnemyDefinition` (Core) cannot see the behaviour's stopping distance (Runtime).

- [ ] **Step 6: Commit**

```bash
git add Assets/_Project/Code/Core/Enemies/EnemyDefinition.cs Assets/_Project/Content/Enemies/Chaser.asset Assets/_Project/Tests/EditMode/EnemyContactRulesTests.cs* Docs/TECHNICAL_DESIGN.md
git commit -m "Add enemy contact settings and the contact range rule test"
```

---

### Task 4: Player health, contact damage and the run end in the tick

**Files:**
- Create: `Assets/_Project/Code/Runtime/Player/PlayerHealth.cs`
- Modify: `Assets/_Project/Code/Runtime/Enemies/EnemyTickContext.cs`
- Modify: `Assets/_Project/Code/Runtime/Enemies/Enemy.cs`
- Modify: `Assets/_Project/Code/Runtime/RunSession.cs`
- Modify: `Assets/_Project/Code/Runtime/StageRoot.cs`
- Modify: `Assets/_Project/Scenes/Stage.unity` (add `PlayerHealth` to Player; assign it on `StageRoot`)

**Interfaces:**
- Consumes: `Health`, `DamageRules` (Task 1); `RunController`, `RunOutcome`, `RunState` (Task 2); `EnemyDefinition.ContactDamage/ContactRange/ContactCooldown` (Task 3).
- Produces:
  - `PlayerHealth : MonoBehaviour` with serialized `m_MaxHealth = 100`, `m_RegenerationPerSecond = 0.5f`, `m_Defence = 0`; `float Current`, `float Maximum`, `bool IsDead`; `event Action<float, float> HealthChanged` (current, maximum); `event Action<float> Damaged` (damage taken, raised only when > 0); `event Action Died`; `void Tick(float deltaTime)`; `float TakeDamage(float baseDamage)`; `float Heal(float amount)`; inside `#if GAME_DEVTOOLS`: `bool IsInvulnerable { get; set; }`.
  - `EnemyTickContext(Vector2 playerPosition, IReadOnlyList<Enemy> activeEnemies, PlayerHealth player, float runTime)` with new fields `Player` and `RunTime`.
  - `RunSession(PlayerMovement movement, PlayerHealth health, EnemySystem enemies)` exposing `PlayerHealth PlayerHealth`, `RunController Controller`, `float RunTime`.

- [ ] **Step 1: Implement `PlayerHealth`**

Creates its `Health` in `Awake` from `m_MaxHealth`. `TakeDamage` returns 0 at once while invulnerable (development builds only) or dead; otherwise applies damage, raises `Damaged` and `HealthChanged`, and raises `Died` on the hit that kills. `Tick` regenerates and raises `HealthChanged` only when health actually changed. `Heal` raises `HealthChanged` when it heals. No `Update()`. Summary references `TECHNICAL_DESIGN.md` Sections 7.1 and 7.3.

- [ ] **Step 2: Extend `EnemyTickContext`** with `Player` and `RunTime` as listed above.

- [ ] **Step 3: Add the contact check to `Enemy`**

Add a serialized debug field `m_NextContactTime`, set to 0 in `Initialize` and `ResetForPool`. In `Tick`, after `m_Behaviour.Tick(...)`: if `ContactDamage > 0`, `context.RunTime >= m_NextContactTime`, and `(context.PlayerPosition - Position).sqrMagnitude <= ContactRange²`, call `context.Player.TakeDamage(ContactDamage)` and set `m_NextContactTime = context.RunTime + ContactCooldown`. The cooldown is scheduled even when invulnerability absorbed the hit.

- [ ] **Step 4: Update `RunSession` and `StageRoot`**

`RunSession.Tick(deltaTime)`: return at once unless `Controller.State == RunState.Playing`; `RunTime += deltaTime`; move the player; `PlayerHealth.Tick(deltaTime)`; tick enemies with the extended context; then the run-check step: if `PlayerHealth.IsDead`, `Controller.EndRun(RunOutcome.Defeat)`. Update the remarks' tick-order list. `StageRoot` gets a serialized `m_PlayerHealth`, includes it in the null check and passes it to `RunSession`.

- [ ] **Step 5: Wire the scene**

Add `PlayerHealth` to the Player object, assign `StageRoot.m_PlayerHealth`, save `Stage.unity`.

- [ ] **Step 6: Verify**

Run: `unity recompile`, then the console check → 0 errors; full EditMode run → all PASS. In Play mode, spawn Chasers with the existing DevTools button and stand still: the Player's `PlayerHealth` drops in the Inspector at about the contact damage per touching Chaser per second, and gameplay freezes when it reaches 0.

- [ ] **Step 7: Commit**

```bash
git add Assets/_Project/Code/Runtime/Player/PlayerHealth.cs* Assets/_Project/Code/Runtime/Enemies/EnemyTickContext.cs Assets/_Project/Code/Runtime/Enemies/Enemy.cs Assets/_Project/Code/Runtime/RunSession.cs Assets/_Project/Code/Runtime/StageRoot.cs Assets/_Project/Scenes/Stage.unity
git commit -m "Add player health, enemy contact damage and the defeat run end"
```

---

### Task 5: Health bar, damage feedback, defeat overlay and safe-area margin

**Files:**
- Create: `Assets/_Project/Code/Runtime/UI/HealthBar.cs`
- Create: `Assets/_Project/Code/Runtime/UI/LowHealthOverlay.cs`
- Create: `Assets/_Project/Code/Runtime/UI/DefeatOverlay.cs`
- Create: `Assets/_Project/Code/Runtime/Player/PlayerHitFeedback.cs`
- Modify: `Assets/_Project/Code/Runtime/UI/SafeAreaFitter.cs`
- Modify: `Assets/_Project/Code/Runtime/StageRoot.cs`
- Modify: `Assets/_Project/Scenes/Stage.unity`

**Interfaces:**
- Consumes: `PlayerHealth` events (Task 4), `RunController.Ended` (Task 2).
- Produces: `HealthBar.Initialize(PlayerHealth health)`, `LowHealthOverlay.Initialize(PlayerHealth health)`, `DefeatOverlay.Initialize(RunController controller)`, `PlayerHitFeedback.Initialize(PlayerHealth health)`. Each unsubscribes in `OnDestroy`. `StageRoot` calls all four after creating the `RunSession`.

- [ ] **Step 1: `HealthBar`** — serialized `Image m_Fill`; shows `current / maximum` on `HealthChanged` and once in `Initialize`. No `Update()`. (As built: the fill's right anchor follows the fraction instead of `fillAmount`, and steps under 0.5% are not redrawn; see the ledger rulings.)

- [ ] **Step 2: `PlayerHitFeedback`** — on the Player; serialized `SpriteRenderer m_Renderer`, `Color m_HitColor` (a strong red). On `Damaged`: if at least 0.3 s of `Time.time` have passed since the last tint started, store the original colour, apply the hit colour and enable the component; `LateUpdate` restores the original colour after 0.1 s and disables the component again, so it runs only while a tint is showing.

- [ ] **Step 3: `LowHealthOverlay`** — serialized `Image m_Overlay` (`raycastTarget = false`). In `Awake` it builds a soft red edge gradient once (a small `Texture2D`, alpha rising from 0 in the centre to about 0.45 at the edges, wrapped in a `Sprite`); the texture and sprite are destroyed in `OnDestroy`. It shows the overlay while `current / maximum < 0.3` and hides it otherwise, changing state only when the threshold is crossed. No animation.

- [ ] **Step 4: `DefeatOverlay`** — serialized `GameObject m_Root` (inactive by default) holding a centred "Defeated" text (as built: TextMeshPro, after importing TMP Essential Resources at the user's request); activates it when `Ended` reports `RunOutcome.Defeat`. Summary marks it as temporary placeholder UI that the Results screen replaces in phase 4.

- [ ] **Step 5: `SafeAreaFitter` margin** — serialized `float m_ExtraMarginDp = 16f`. Margin in canvas units = `m_ExtraMarginDp × (Screen.dpi > 0 ? Screen.dpi : 160) / 160 / canvas.scaleFactor` (canvas from `GetComponentInParent<Canvas>()`, factor 1 if none); `offsetMin = (m, m)`, `offsetMax = (-m, -m)`. Re-applied under the same change check as now.

- [ ] **Step 6: Scene setup and wiring**

In `Stage.unity`:
- Under `SafeAreaRoot`: a health bar anchored top left, as in the spec (background plus filled foreground). The DevTools overlay moves to a collapsible panel in the top-right corner in Task 6, so the two do not overlap.
- Under `SafeAreaRoot`: the inactive "Defeated" overlay, centred.
- Directly under the HUD canvas, as the first child (drawn behind the HUD) and stretched full screen: the low-health overlay image, inactive.
- On the Player: `PlayerHitFeedback` with its `SpriteRenderer`.
- On `StageRoot`: serialized references to the four components, null-checked like the others.

Save the scene.

- [ ] **Step 7: Verify**

Compile and console check → 0 errors; full EditMode run → all PASS. Play mode with about 20 Chasers: the bar falls, the tint flickers no faster than about three times a second, the edge tint appears below 30 health, "Defeated" appears at 0. Device Simulator (one notched phone, both orientations): the bar sits inside the safe area with a visible margin.

- [ ] **Step 8: Commit**

```bash
git add Assets/_Project/Code/Runtime/UI Assets/_Project/Code/Runtime/Player/PlayerHitFeedback.cs* Assets/_Project/Code/Runtime/StageRoot.cs Assets/_Project/Scenes/Stage.unity
git commit -m "Add the health bar, damage feedback, defeat overlay and safe-area margin"
```

---

### Task 6: Developer tools and final verification

**Files:**
- Modify: `Assets/_Project/Code/DevTools/DevToolsOverlay.cs`

**Interfaces:**
- Consumes: `RunSession.PlayerHealth`, `PlayerHealth.TakeDamage/Heal/Current/Maximum/IsInvulnerable` (Task 4).

- [ ] **Step 1: Make the overlay a collapsible panel in the top-right corner** (agreed with the user, 2026-12-09)
  - Starts collapsed: a small box in the top-right corner of the safe area showing only the current FPS as a whole number (e.g. `60`), updated with the existing sample window.
  - Tapping the box opens the panel, anchored to the top-right corner of the safe area, with all existing rows (full FPS reading, orientation, enemy row) plus the player row from Step 2, and a `✕` button in its top-right corner that collapses it back to the box. If the font lacks `✕`, use `X`.
  - Hit-testing follows the existing `PressAt` pattern; rects of hidden elements are cleared so taps on them do nothing.

- [ ] **Step 2: Add a player row** below the enemy row, following the existing pattern (rects measured in `EnsureStyle`, drawn in `OnGUI`, hit-tested in `PressAt`, shown only while a run exists): a readout `HP 000/000` (rebuilt only when the rounded value changes), `Hurt 10`, `Heal 25`, `Invuln` (selected style while on), `Restart` (`SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex)`). Update the class summary.

- [ ] **Step 3: Verify everything**

Compile, console 0 errors, full EditMode run all PASS. The overlay starts collapsed in the top-right corner, opens on tap, collapses with `✕`, and never covers the health bar. Then the spec's Editor manual test: about 50 Chasers, health falls at about the contact damage per touching Chaser per second; tint rate limit; edge tint below 30%; defeat at 0; Restart starts a fresh run with full health; with `Invuln` on, health stays and no tint appears; a Chaser despawned with Clear and respawned hits on first contact.

- [ ] **Step 4: Commit, push and open the PR**

```bash
git add Assets/_Project/Code/DevTools/DevToolsOverlay.cs
git commit -m "Make the developer overlay collapsible and add player health controls"
git push -u origin feature/combat-health
gh pr create --base main --title "Combat health: player health, contact damage and defeat" --body "<summary, verification results, A/B manual tests>"
```

Before building an APK, ask the user whether to run the recommended device test (spec Section 7).
