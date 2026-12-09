# Combat Health — Design

**Status:** Approved (2026-12-09)
**Date:** 2026-12-09
**Branch:** `feature/combat-health`
**Phase:** Remaining part of phase 2 (combat core), `TECHNICAL_DESIGN.md` Section 16
**Rules:** `GAME_DESIGN_OVERVIEW.md` Sections 5 (Damage and enemy contact, Health and defence, Gameplay HUD and player feedback) and `PROTOTYPE_SCOPE.md` Sections 5.2, 5.3 and 5.15. Agreed in the 2026-12-09 design review.

## 1. Intent

The player can currently move, and Chasers crowd around them, but nothing can hurt the player. This slice makes the player vulnerable: enemies deal contact damage, defence reduces it, health regenerates slowly, and the run ends when health reaches zero. Together with the next slices (basic attack, XP), this completes the short playable loop of phase 2.

## 2. Goals

1. The player has health with fractional precision, a maximum, baseline regeneration, and defence.
2. All damage to the player goes through one path that applies `DamageTaken = BaseDamage × 100 / (100 + Defence)`.
3. Each enemy type defines a contact range, contact damage and contact cooldown. An enemy damages the player when it is within contact range and its own cooldown has expired. There is no global post-hit invulnerability.
4. Damage feedback stays readable when many enemies hit in quick succession: a short tint on the player sprite only, rate-limited to one per 0.3 seconds, and a static red screen-edge tint below 30% health.
5. The HUD shows a health bar inside the safe area plus a 16 dp margin.
6. Reaching zero health ends the run through a minimal run-end path that later phases complete.

## 3. Non-goals

- Health pickups and drops (with the pickup system), the Heal fallback (phase 3), and shop or passive upgrades to health, regeneration or defence (with the stat model, Section 7.2 of the technical design).
- Changes to maximum health during a run. The agreed rule (current health rises by the same amount) is implemented when the first source of maximum health exists.
- Results screen, Gold settlement, `SaveService`, pause menu and `PauseController` (phase 4 and later).
- `RunEvents`. Plain C# events on the owning object are enough for the two or three listeners in this slice (technical design, Section 5).
- Other HUD elements (XP bar, level, Gold, timer, icons, pause button, boss bar and indicators). Each arrives with its own system.
- Stronger feedback for boss hits (with the bosses).

## 4. Anti-goals

- Damage feedback that flashes the whole screen, shakes the camera on ordinary hits, or flashes more than three times per second.
- A contact rule that never lets a stopped Chaser hit.
- *(Revised 2026-12-09: the original anti-goal "a whole surrounding ring of enemies hits at once" was dropped; see Section 6.3.)*
- A generic stat or modifier framework, or a dependency-injection mechanism, introduced for this slice.
- Changing the accepted Chaser crowd behaviour or the joystick feel.

## 5. Approaches

### 5.1 Where the health rules live

| Approach | Trade-off |
|---|---|
| **A. A plain C# `Health` class in `Game.Core`, held by a thin `PlayerHealth` component in `Game.Runtime` (chosen)** | Rules (damage reduction, clamping, regeneration, single death) are covered by fast EditMode tests; the component only reads Inspector values and raises events. Matches the architecture rule that pure, testable rules live in Core, and the common practice of keeping game rules apart from engine components. |
| B. Everything in one MonoBehaviour | Fewer files, but the rules can only be tested in Play mode. |

The user chose A after asking for the current industry practice.

### 5.2 Where the contact check lives

| Approach | Trade-off |
|---|---|
| **A. Shared in `Enemy`, after the behaviour's tick (chosen)** | One rule for every melee enemy; matches technical design Section 9.1 ("each enemy performs its contact check during its tick, after its movement"). An enemy with zero contact damage skips it, which covers ranged and special enemies. |
| B. Each behaviour handles its own contact | Flexible, but the same code is repeated in every behaviour. |

The user chose A.

### 5.3 What happens at zero health

| Approach | Trade-off |
|---|---|
| **A. A minimal run end (chosen)** | `RunController` with Playing and Ended states; `EndRun(Defeat)` freezes gameplay and shows a temporary "Defeated" overlay; developer tools can restart the run. These are parts of the agreed architecture; phase 4 adds settlement and Results. |
| B. Only raise a death event | Least work, but death cannot be tested as an experience. |
| C. The full defeat flow | Needs Results, settlement and save services that do not exist yet; the slice would grow far beyond its purpose. |

The user chose A.

## 6. Design

### 6.1 Core rules (`Game.Core`, test-first)

- **`DamageRules.Reduce(baseDamage, defence)`** returns `baseDamage × 100 / (100 + max(0, defence))`. Negative base damage counts as zero.
- **`Health`** (plain class):
  - Created with a maximum; starts full.
  - `ApplyDamage(baseDamage, defence)` reduces health by the reduced amount, never below zero, and returns the damage actually taken.
  - `Heal(amount)` raises health up to the maximum; any excess is wasted. Returns the amount actually healed.
  - `Regenerate(ratePerSecond, deltaTime)` heals `rate × deltaTime`.
  - `IsDead` becomes true exactly once, when health reaches zero. A dead `Health` ignores damage, healing and regeneration.
  - Health is a `float`, so small hits and regeneration are never lost to rounding.

### 6.2 Player (`Game.Runtime`)

- **`PlayerHealth`** component on the Player object, beside `PlayerMovement`.
  - Serialized prototype values: maximum health 100, regeneration 0.5 per second, defence 0. They are prototype values, not balance decisions, and follow the existing `PlayerMovement` pattern until the stat model exists.
  - `Tick(deltaTime)` regenerates; it is called by `RunSession` in tick step 2, after movement.
  - `TakeDamage(baseDamage)` is the single damage path. It applies the defence reduction through `Health`.
  - Events on the component: health changed (current and maximum), damaged (damage taken), died.
  - A development-only invulnerability flag, compiled only when `GAME_DEVTOOLS` is defined, makes `TakeDamage` ignore damage. Runtime code never references developer tools; the tools set the flag.

### 6.3 Enemy contact

- **`EnemyDefinition`** gains contact damage (0 means no contact damage), contact range and contact cooldown.
  - Chaser prototype values: damage 1, range 1.1, cooldown 1.0 second.
  - Range 1.1 lies just beyond the Chaser's stopping distance (1.0), so a Chaser that reaches the player can hit.
  - **Revised during implementation (2026-12-09, approved by the user):** the original assumption was that only the front row of a crowd would be in range. Measured in the Editor, 31 of 50 Chasers stood exactly at the stopping distance and 38 within 1.1, because the accepted crowd overlaps. Every touching enemy may therefore hit, as is standard in the genre; being surrounded is the main threat, escaped by moving, and its danger is balanced through the contact damage value (lowered from 5 to 1) rather than an attacker limit.
- **`Enemy`** stores the run time at which its next contact is allowed. It is reset when the enemy is reused from the pool.
- After the behaviour's tick, the enemy checks its squared distance to the player against its contact range. If the player is within range and the cooldown has expired, it calls `PlayerHealth.TakeDamage` and schedules its next contact.
- **`EnemyTickContext`** gains the `PlayerHealth` reference and the current run time. Run time is accumulated from the gameplay tick's delta time, so cooldowns never advance while gameplay is not ticking.
- **Rule check:** an EditMode content test loads every `EnemyDefinition` asset. For each one with contact damage whose behaviour has a stopping distance, the test fails if the contact range is not longer than the stopping distance. This replaces the Editor warning planned in technical design Section 7.3: `EnemyDefinition` is in `Game.Core` and cannot see the `ChaseBehaviour` in `Game.Runtime`, and a failing test is a stronger guarantee than a warning.

### 6.4 Minimal run end

- **`RunController`** (plain class in `Game.Runtime`, owned by `RunSession`): states Playing and Ended; `EndRun(outcome)` moves to Ended exactly once (a second call is ignored) and raises an Ended event with the outcome (Victory or Defeat).
- **Tick order:** `RunSession` checks for player death in the run-check step, after enemies (and, later, after resolution). If the player died, it calls `EndRun(Defeat)`. Because the level-up interface will open only after this step, the agreed rule that a run end takes precedence over a same-frame level-up holds from the start.
- `StageRoot` ticks the run only while it is Playing. After the run ends nothing simulates.
- **Defeat overlay:** a temporary, centred "Defeated" text on the HUD canvas, shown when the run ends in defeat. It is placeholder UI: it is replaced by the Results screen in phase 4 and is not localized.

### 6.5 Feedback and HUD

- **Health bar:** a horizontal bar under the safe-area root, top-left in landscape as a placeholder position (the final layout is open). Bar only, without a number. The fill's width follows the health fraction; it updates when health changes visibly (steps under 0.5% from regeneration are not redrawn), never every frame.
- **Player hit tint:** when the player takes damage and at least 0.3 seconds have passed since the last tint started, the player sprite is tinted red for about 0.1 seconds and then restored to its original colour. Hits during the rate-limit window show no extra tint. No full-screen flash, no screen shake.
- **Low-health edge tint:** a full-screen, non-interactive overlay with a soft red edge gradient, shown while health is below 30% of the maximum and hidden otherwise. It changes only when health crosses the threshold and does not animate. The gradient texture is generated once at startup, so no art asset is needed.
- **Safe area:** `SafeAreaFitter` adds a fixed 16 dp margin inside `Screen.safeArea`, converted to canvas units using the screen density (160 dpi if the device reports none) and the canvas scale factor.

### 6.6 Developer tools (`Game.DevTools`)

A player section in the existing overlay:
- current and maximum health readout;
- damage the player by 10 and heal the player by 25;
- invulnerability toggle;
- restart the run by reloading the Stage scene (the agreed way to start a new run: one run per Stage-scene load).

### 6.7 Documentation

- `TECHNICAL_DESIGN.md` Section 7.3: replace the planned Editor validation warning with the EditMode content test (Section 6.3 above).

## 7. Testing and verification

**EditMode tests (written first):**
- `DamageRules`: zero defence; 100 defence halves damage; 200 defence reduces it to a third; negative defence counts as zero; negative base damage counts as zero.
- `Health`: damage reduces health and never below zero; death happens exactly once; a dead `Health` ignores damage, healing and regeneration; healing is clamped to the maximum; regeneration over time; small fractional hits accumulate.
- `RunController`: a second `EndRun` call is ignored and raises no second event.
- Content: every contact-damage enemy's range is longer than its behaviour's stopping distance.

**Completion:** all EditMode tests pass, a clean compile, and a clean Unity Console.

**A. Unity Editor manual tests:** spawn about 50 Chasers and stand still: health falls at roughly 1 per touching Chaser per second, the health bar drops, the tint appears at most about three times a second, the edge tint appears below 30%, the run ends at zero health with the overlay, and Restart starts a fresh run. Check the health bar with the safe-area margin in Device Simulator profiles with cutouts, in both orientations.

**B. Android device test:** recommended once at the end, because this is the first HUD element on a real cutout and the first damage feedback to judge in the hand. Confirmed with the user before building.

## 8. Left to the builder

- Exact class and file names within the existing folder structure, and how the placeholder overlay and health bar are laid out in the scene.
- The exact tint colour and the edge-gradient falloff, within the rules above.
- Whether the content test finds stopping distances through `ChaseBehaviour` directly or through a small shared accessor, as long as no new interface is added for a single implementation.
