# Basic Attack — Design

**Status:** Approved (2026-12-09)
**Date:** 2026-12-09
**Branch:** `feature/basic-attack`
**Phase:** Phase 2 (combat core), `TECHNICAL_DESIGN.md` Section 16
**Rules:** `GAME_DESIGN_OVERVIEW.md` Sections 5 (Basic attack and acquired skills) and 6, `PROTOTYPE_SCOPE.md` Sections 5.2 and 5.5, `TECHNICAL_DESIGN.md` Sections 6, 7.4, 7.6 and 9.1.

## 1. Intent

The player can be hurt but cannot fight back. This slice gives the prototype character, a warrior, its built-in basic attack: a melee arc swung automatically in the direction the character faces. Enemies take damage and die. The first skill also lays the minimal skill structure that phase 3 extends with acquired skills, levels and evolution.

## 2. Decisions made with the user (2026-12-09)

- The starting character is a **warrior**. Its basic attack is a **melee arc in the facing direction**, not a projectile.
- The facing direction is the character's current or last movement direction (the agreed rule for fixed-direction attacks). A character standing still keeps swinging toward its last facing.
- The arc hits every enemy inside it.
- Its reach and area are tuned so that the player can kill enemies before dying.
- **No knockback in the prototype.** Knockback, and skills that increase knockback distance, are possible after the prototype.
- Structure: a minimal skill system following the enemy behaviour pattern (approach A below).
- **Active window (after the first device playtest, 2026-12-09):** the arc first dealt its damage in a single frame while its visual stayed on screen, so enemies walking into the visible arc were not hit. The user asked for the attack to work as in comparable games and delegated the choice. Comparable survivor-likes keep a slash's hit area active for as long as its visual and hit each enemy at most once per attack; the hit area is usually the slash shape itself, not a swept blade (a physically swept weapon, as in Brotato, is the exception). Decision: the arc stays active for 0.25 s, matching the visual; every living enemy whose centre is inside it during that window is hit once per swing; the direction is locked at swing start, and the arc follows the player's position. A swept rectangular blade was considered and rejected: it misses enemies that step in behind the blade, which is the problem being fixed, and it costs the same per frame. A sword-swing animation can be layered on the arc later without changing the hit rule.

## 3. Goals

1. The basic attack swings automatically on a cooldown and damages every living enemy whose centre lies inside its arc.
2. Enemies have health, take damage, flash briefly when hit, and are removed when they die.
3. The skill structure supports, without rework, the phase 3 additions: more skills, five levels per skill, and evolution.
4. The swing is visible: a brief translucent arc showing exactly the area that was hit.

## 4. Non-goals

- Projectiles and the projectile system. They arrive with the first projectile skill (phase 3) or the ranged enemy (phase 4).
- Knockback (deferred until after the prototype).
- XP drops, death effects, enemy Gold, the `EnemyKilled` event and `RunEvents` (next slice).
- Skill levels above 1, level-up choices, acquired skills, passives and evolution (phase 3). The data holds five levels, but only Level 1 is used.
- Enemy defence. Enemies take full damage for now.

## 5. Anti-goals

- A basic attack that cannot keep a normal Chaser approach at bay, so the player dies before killing anything.
- A swing visual that hides threats or lingers.
- A generic skill-composition framework, a stat-modifier framework, or an interface with a single implementation.
- Allocations in the per-frame skill or damage path.

## 6. Approaches

| Approach | Trade-off |
|---|---|
| **A. Minimal skill system on the enemy behaviour pattern (chosen)** | `SkillDefinition` plus a stateless ScriptableObject behaviour with per-skill state, ticked by `SkillSystem`. Reuses a pattern the project already has, with its rule test; phase 3 adds skills by writing a behaviour and pointing a definition at it. |
| B. One `BasicAttack` component on the player | Least code today, but rewritten in phase 3 when slots, levels and evolution arrive. |
| C. A generic data-driven skill-composition system | Rejected by `TECHNICAL_DESIGN.md` (Section 4): unnecessary for eight hand-written skills. |

The user chose A.

## 7. Design

### 7.1 Core rules (`Game.Core`, test-first)

- **`ArcRules.Contains(origin, facing, reach, cosHalfAngle, point)`** returns whether `point` lies within `reach` of `origin` and within the arc's half-angle of the unit `facing` direction. Boundaries are inclusive. A point exactly at the origin counts as inside. The caller passes the cosine of the half-angle, so no trigonometry runs per enemy.
- **`Health.Reset(maximum)`** restores a pool to full health with a new maximum and clears death, so pooled enemies reuse one `Health` instead of allocating per spawn. It throws `ArgumentOutOfRangeException` for a non-positive maximum, like the constructor.

### 7.2 Skills

- **`SkillDefinition`** (Core, ScriptableObject): stable ID and a behaviour reference. Display name, icon and evolution data arrive with phase 3.
- **`SkillBehaviour`** (Core, abstract ScriptableObject): `CreateState()`. **`SkillTickBehaviour`** (Runtime, abstract): `Tick(SkillInstance skill, in SkillTickContext context, float deltaTime)`. This mirrors `EnemyBehaviour` and `EnemyTickBehaviour`: behaviours are stateless and hold only private serialized configuration; per-skill state lives in the state object. The existing stateless-behaviour rule test is extended to cover skill behaviours.
- **`SkillInstance`** (Runtime): definition, current level (starts at 1), behaviour state, and an `Activated` event that views listen to.
- **`SkillSystem`** (Runtime, owned by `RunSession`): holds the run's skill instances and ticks them in tick step 4. It starts with the character's basic attack, a `SkillDefinition` asset assigned on `StageRoot` (the prototype has one fixed character).
- **`SkillTickContext`**: player position, facing direction, the `EnemySystem`, and run time.
- **`MeleeArcBehaviour`** (Runtime): the basic attack.
  - Per-level table of five entries: damage, cooldown (seconds), reach (world units), arc angle (degrees).
  - Level 1 prototype values: damage 10, cooldown 1.2, reach 2.0, angle 120°. With the Chaser's 10 health, one hit kills a Chaser, as is common for the swarm enemy.
  - Cooldown rationale (user asked for a slower start, 2026-12-09): comparable starting melee attacks swing about every 1.1–1.7 seconds (Vampire Survivors' Whip 1.35 s; HoloCure's Scythe Swing about 1.67 s; Brotato's Sword about 1.1–1.3 s). 1.2 s sits in that band, slightly fast because the basic attack is the only damage source early, and leaves room for attack speed: +50% attack speed gives 0.8 s.
  - When the cooldown has elapsed, it swings: the direction is locked to the facing, the next swing is scheduled, and `Activated` is raised with the direction, reach, angle and active duration. The first swing happens at run start.
  - The arc then stays active for `ActiveSeconds` (0.25 s, a behaviour setting). On every tick of that window, each living enemy inside the arc that this swing has not hit yet takes the damage; the arc is centred on the player's current position. A per-swing hit set, reused across swings, keeps each enemy to one hit per swing.
  - It swings even when no enemy is inside, so the rhythm stays readable.

### 7.3 Enemy damage and death

- **`Enemy`** holds a `Health` created once per instance and reset by `Initialize` with the definition's maximum health. It exposes `IsDead`.
- **`EnemySystem.ApplyDamage(enemy, damage, runTime)`** is the single path for damaging an enemy. It returns the damage taken and starts the hit flash. A dead enemy takes no further damage.
- **Death resolution:** dead enemies are removed in tick step 7 (resolution), by `EnemySystem.RemoveDead()`, not at the moment of the killing hit. The skill tick therefore never changes the registry while iterating it, and step 7 is where the next slice raises `EnemyKilled` and drops XP.
- Targeting and contact skip dead enemies. A dead enemy that has not yet been removed deals no contact damage.

### 7.4 Feedback

- **Swing visual:** a component on the player listens to the basic attack's `Activated` event and shows a translucent fan mesh matching the reach and angle, rotated to the swing direction, for the arc's active window (0.25 s; lengthened from 0.15 s after the user's first Editor playtest, then tied to the active window after the device playtest). The mesh is generated in code and rebuilt only when the reach or angle changes. The component is enabled only while the arc is showing.
- **Enemy hit flash:** the enemy's sprite turns white for about 0.1 seconds of run time, then returns to its tint. The flash is timed in the enemy's own tick; there is no separate `Update`.

### 7.5 Tick order

`RunSession` ticks: player movement and regeneration (step 2), enemies with contact damage (3), skills (4), death resolution (7), run checks (8). Steps 5–6 (projectiles, pickups) stay empty for now.

### 7.6 Developer tools

The expanded developer panel gains a read-only basic attack row: damage, reach, angle and cooldown of the current level. Values are tuned in the Inspector on the behaviour asset.

### 7.7 Documentation

- `GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`: the prototype character is a warrior whose basic attack is a melee arc in the facing direction that hits every enemy inside it; knockback, and skills that increase it, are deferred until after the prototype.
- `TECHNICAL_DESIGN.md`: the phase 2 row no longer includes projectiles (moved to the first projectile skill or ranged enemy); Section 7.6 records the skill structure; Section 9.1 records the arc check; Section 6 records that deaths are removed in step 7.

## 8. Testing and verification

**EditMode tests (written first):**
- `ArcRules`: inside; outside by distance; outside by angle; exactly on the reach and angle boundaries (inclusive); point at the origin; a 360° arc contains every point within reach.
- `Health.Reset`: restores full health and clears death; a non-positive maximum throws.
- Enemy damage and death: damage reduces enemy health; a lethal hit marks the enemy dead but leaves it registered until `RemoveDead`; `RemoveDead` removes every dead enemy and keeps the living ones, including when several die in the same frame; a dead enemy takes no further damage and deals no contact damage; a pooled enemy comes back at full health.
- `MeleeArcBehaviour`: hits the enemies inside the arc and not those behind or beyond reach; respects its cooldown; swings toward the facing direction; raises `Activated`.
- The stateless rule test covers skill behaviours.

**Completion:** all EditMode tests pass, a clean compile, and a clean Unity Console.

**A. Unity Editor manual tests:** Chasers in front of the player die in one swing (a one-hit kill is removed in the same frame, so its flash is not visible; with the Chaser's health raised in the Inspector, hit Chasers flash white); Chasers behind are untouched; the arc visual matches the hit area; with about 20 Chasers approaching from all sides, a player who keeps moving can survive and kill them, while a player who stands still is overwhelmed from behind; the values feel right or are tuned.

**B. Android device test:** recommended, to judge the melee feel in the hand. The user is told beforehand to connect the phone.

## 9. Left to the builder

- Exact file names and folders within the existing layout.
- The swing visual's colour and fan resolution, within "translucent, matches the hit area, about 0.25 seconds".
- Whether `SkillTickContext` passes the `EnemySystem` itself or its registry plus a damage delegate, as long as damage goes through `EnemySystem.ApplyDamage`.
