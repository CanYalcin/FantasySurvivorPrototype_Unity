# Enemy Variety — Design (Phase 4b)

**Status:** Approved (2026-12-11)
**Date:** 2026-12-11
**Branch:** `feature/enemy-variety`
**Phase:** Phase 4. Slices: 4a spawning (done), **4b this slice**, 4c bosses, elites and victory, 4d run end, save and results.
**Rules:**
- `PROTOTYPE_SCOPE.md` Section 5.7: four ordinary behaviour samples, namely swarm, ranged, heavy and special.
- `TECHNICAL_DESIGN.md` Sections 6, 7.4, 7.5, 9.2 and 17.

## 1. Intent

The run has one enemy so far. This slice completes the prototype's four ordinary enemy behaviours and puts them on the stage schedule:
- **Swarm (Chaser):** already exists.
- **Ranged:** a new behaviour.
- **Heavy:** a new enemy definition.
- **Special: a charger.**

It also adds a **Runner** for stampedes. Rings get heavies, and stampedes get runners (the user's note from 4a).

The charger keeps the player from standing still. The ranged enemy forces dodging.

## 2. Decisions made with the user (2026-12-11)

**The special enemy is a charger**, an ordinary enemy; mini-bosses and the boss come in 4c. The exploder is kept as an idea for boss bodyguards later.

**Enemies** ([Open] starting values):

| Enemy | Behaviour | Health | Speed | Contact damage | Look |
|---|---|---|---|---|---|
| **Runner** | Chase (as the Chaser) | 5 | 4.0 | 1 | small (×0.8), light orange |
| **Heavy** | Chase | 60 | 1.6 | 4 | large (×1.6), dark purple; collision radius 0.65 |
| **Ranged** | Approaches until it is within about 6 units **and on screen**, then holds; every 2 s, **only while on screen**, fires a shot at the player's current position | 15 | 2.2 | 0 | green |
| **Charger** | Chases; within 6 units **and on screen** it stops and shows a red direction line for 0.6 s, then dashes about 5 units along it, recovers, and waits 3 s before charging again | 25 | 2.0 (12 while dashing) | 5 | yellow |

**Ranged shot:**
- 3 damage, 6 units per second, 12 units of range.
- It hits the player along its path, is dodged by stepping aside, and ignores obstacles.

**Contact damage relative to the Chaser** (user decision after the builder check): the Chaser deals 1 per touch, and its danger is in numbers. So the Runner deals 1, the Heavy 4, the Charger 5 and a ranged shot 3. The per-minute damage tables multiply all of these.

**Visible area** (an already agreed rule in `GAME_DESIGN_OVERVIEW.md` and `TECHNICAL_DESIGN.md` Section 7.3: ranged attacks never hit from outside the visible play area):
- The ranged enemy fires only while it is on screen.
- The charger starts its warning only while on screen. Once started, the wind-up and the dash continue even if the player moves away and the charger leaves the screen (user decision). The player has always seen the warning, and walking away makes the dash miss.

**Rewards**, rising with toughness:

| Enemy | XP | Gold | Health drop |
|---|---|---|---|
| Runner | 1 | 5% × 1 | 0.25% |
| Chaser | 1 | 10% × 1 | 0.5% |
| Ranged | 2 | 15% × 1 | 0.5% |
| Charger | 2 | 15% × 1 | 0.5% |
| Heavy | 4 | 30% × 2 | 1% |

**Schedule:**

| Enemy | From | Weight |
|---|---|---|
| Chaser | the whole run | 6 |
| Ranged | 1:30 | 2 |
| Charger | 3:00 | 1.5 |
| Heavy | 5:00 | 1 |

- Runners appear only in stampedes. All three stampedes are runners, still 30 each.
- **Rings:** 2:00 stays 24 Chasers; 6:00 is 14 Heavies; 11:00 is 16 Heavies.
- The per-minute strength tables from 4a apply to every enemy, and to the ranged shot's damage.

**Approach:**
- The runner and the heavy are new enemy definitions using the existing chase behaviour, with no new code.
- Enemy shots have their own small system rather than a "target" option in the player's projectile system, so the player's hot loop stays simple.
- The charger's warning line is a normally hidden child on the enemy prefab.

## 3. Goals

1. Four distinct ordinary behaviours, plus the runner, appear on the schedule as decided.
2. Ranged shots hit only when they actually reach the player and can always be sidestepped.
3. The charger's warning is readable on a phone and its dash direction is fixed when the warning appears.
4. Statuses (slow, stun), thresholds, culling and rewards work for every new enemy.

## 4. Non-goals

- Mini-bosses, the boss, elites and victory (4c).
- An exploder.
- Enemy shots blocked by obstacles.
- New art: placeholder tints and scales only.
- Balance beyond starting values.

## 5. Anti-goals

- A shot that passes through the player because it moved fast in one frame.
- A shot that hits after the run ended, or gives the death frame any reward.
- A charger that turns while dashing, or dashes without its warning.
- A warning line that lingers after death, despawn or stun.
- Per-frame allocations.

## 6. Approaches

| Approach | Verdict |
|---|---|
| **A separate `EnemyProjectileSystem`** (pooled; straight shots; a swept segment against the player's circle; despawn at range) | Chosen |
| A "hits player" mode on `ProjectileSystem` | Rejected: it branches the player's per-frame loop over hundreds of projectiles |
| Runner and heavy as new behaviours | Rejected: they differ only in data |

## 7. Design

### 7.1 Enemy shots

**`EnemyProjectileSystem` (Runtime):**
- It is owned by `RunSession` and ticked **right after the enemy tick, before the run's death check**, so a shot that kills ends the frame like contact damage does (Section 6).
- **Per frame**, each shot moves along its velocity, clipped at its range. Its swept segment, relative to the player's movement that frame, is tested against the player's collision radius + the shot radius.
- **A hit** applies `PlayerHealth.TakeDamage` (defence applies) and despawns the shot. At its range the shot despawns.
- **Pooling:** shots are pooled and reset on reuse.
- **A shot** carries position, velocity, radius 0.25, damage (3 × the spawning enemy's damage multiplier) and range 12.
- **Look:** a green orb, a placeholder.
- **Reach for behaviours:** `EnemyTickContext` gains the enemy projectile system, so behaviours can fire, and the camera's visible area (`Rect`, which `RunSession.Tick` already receives), so they can tell whether they are on screen. "On screen" means the enemy's centre is inside the visible area shrunk by 0.5 units.

**Player's previous position:** `PlayerMovement` exposes its position from before this frame's move, or `RunSession` records it, for the relative sweep.

### 7.2 Ranged behaviour

**Movement:**
- While farther than the hold distance (6) **or off screen**, it moves toward the player at its speed × `MoveSpeedMultiplier`; otherwise it stays.
- Obstacles resolve as usual.

**Firing:**
- Every 2 s (from a random first delay of 0–2 s, so a group does not fire in sync), **if it is on screen**, it fires a shot at the player's current position.
- A stunned enemy does not fire, because the behaviour is not ticked.

### 7.3 Charger behaviour

**State machine** (state kept per enemy):

| Phase | What happens | Ends |
|---|---|---|
| Approach | Chases at its speed | Within 6 units, **on screen**, and the cooldown is ready |
| Wind-up (0.6 s) | Stops; locks the direction to the player; shows the warning line along it, as long as the dash | After 0.6 s |
| Dash (0.45 s) | Moves along the locked direction at 12 × `MoveSpeedMultiplier`; contact damage works as usual | After 0.45 s |
| Recover (0.8 s) | Stops | After 0.8 s, then back to Approach, with the cooldown reset to 3 s |

**Edge cases:**
- **Stun:** a stun pauses the state machine, because the behaviour is not ticked. The warning is hidden while stunned and shown again if the wind-up resumes.
- **Death and despawn:** the warning is hidden.

**`Enemy` warning API:**
- `Enemy` gets `ShowTelegraph(Vector2 direction, float length)` and `HideTelegraph()`.
- The line is a child sprite on the shared enemy prefab, disabled by default.
- It is hidden on `Initialize`, `ResetForPool`, death and stun.

### 7.4 Content and schedule

- **New enemy definitions:** `Runner`, `Heavy` and `Ranged` (the new behaviour asset), and `Charger` (the new behaviour asset), with the values above.
- **Catalog:** all four are added to the content catalog's enemies.
- **Stage01:** its spawn entries and swarm enemies are set as in Section 2.

### 7.5 Developer tools

The Enemies tab's spawn buttons gain one button per enemy type ("Spawn Ranged", "Spawn Charger", "Spawn Heavy", "Spawn Runner"), wrapped in rows like the Skills tab.

### 7.6 Documentation

- **`PROTOTYPE_SCOPE.md` and `GAME_DESIGN_OVERVIEW.md`:**
  - the four behaviours and the runner, with values [Open];
  - the schedule's enemy mix and swarm assignment;
  - the exploder idea for bodyguards.
- **`TECHNICAL_DESIGN.md`:**
  - Section 6: enemy shots after the enemy tick;
  - Section 7.4: the behaviours and the telegraph;
  - Section 9.2: the enemy-shot hit test, closing the row "revisit with the ranged enemy";
  - Section 17: rulings and deferred findings.

## 8. Testing and verification

**EditMode tests, written first.**

**Enemy shots:**
- a shot hits a still player on its path;
- a fast shot does not tunnel;
- a player stepping out of the path is missed;
- a player moving into a shot within one frame is hit (relative sweep);
- range despawns it;
- a hit applies the damage once and despawns the shot;
- a pooled shot comes back clean;
- the tick allocates nothing once warm.

**Ranged:**
- it approaches to the hold distance and stops;
- it approaches until on screen even when already within 6 units;
- it fires every 2 s while on screen at the player's position, with the minute-multiplied damage;
- it does not fire when stunned or off screen;
- slowed, it moves slower.

**Charger:**
- the phases follow their timings;
- the dash direction is locked at the wind-up and does not follow the player;
- the wind-up starts only on screen, and once started it continues off screen;
- the warning shows only during the wind-up and hides on stun, death and despawn;
- the dash covers about 5 units;
- the cooldown holds it for 3 s.

**Content:**
- the stage's entries and swarms reference the intended enemies;
- the runner and the heavy have their values.

**Completion:** all EditMode tests pass, the compile is clean, and the Unity Console is clean.

**A. Unity Editor manual tests:**
- spawn each new type from the Enemies tab and watch the ranged enemy hold and fire, and the charger warn then dash;
- dodge shots and dashes;
- "+1 min" through 1:30, 3:00 and 5:00 to see the mix appear;
- see heavy rings at 6:00 and runner stampedes.

**B. Android device:**
- the readability of the warning line and the shots;
- frame rate with the mix in late minutes in both orientations.

## 9. Left to the builder

- File and type names.
- The exact warning-line sprite and width.
- The shot sprite.
- How the player's previous position is obtained.
- The pool sizes.
