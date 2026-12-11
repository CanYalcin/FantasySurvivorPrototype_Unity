# Acquired Skills, Part 2: Tremor, Orbiting Blades, Haste, Expanse and Icons — Design (Phase 3b-2)

**Status:** Approved (2026-12-10)
**Date:** 2026-12-10
**Branch:** `feature/skills-area`
**Phase:** Phase 3. Slices: 3a level-up (done), 3b-1 projectile skills (done), **3b-2 this slice**, then 3c evolutions.
**Rules:**
- `GAME_DESIGN_OVERVIEW.md`: Element system.
- `PROTOTYPE_SCOPE.md`: Sections 5.5, 5.6 and decision 54.
- `TECHNICAL_DESIGN.md`: Sections 7.2, 7.6, 7.7, 7.9 and 17.
- Previous slice: `Docs/Specs/2026-12-10-skills-projectiles-design.md`.

## 1. Intent

This slice completes the phase 3b content:
- the last two skills: **Tremor** (Earth, stuns) and **Orbiting Blades** (no element);
- the last two passives: **Haste** and **Expanse**;
- real placeholder **icons** for every skill and passive, on the level-up cards and in the HUD slot rows;
- a developer button that spawns a **tough enemy**, so burn, the Fireball explosion and stun can actually be seen. Chasers currently die to one hit.

After this slice the pools are complete: five acquirable skills and six passives. The full-slot rules can then be met in play.

## 2. Decisions made with the user (2026-12-10)

- **Haste:** −6% cooldown per level for **every skill, including the basic attack** (−30% at level 5).
- **Expanse:** +8% per level to **hit areas only**:
  - the basic attack's reach;
  - Tremor's radius;
  - Orbiting Blades' orbit radius and blade size;
  - the Fireball explosion radius;
  - every projectile's hit radius and visual size (Gale Blade's width included).
  - Targeting ranges and shot ranges do **not** grow. Shots at off-screen enemies already felt slightly odd.
- **Icons:** simple, distinctive geometric icons per skill and passive, drawn by code in the Editor and saved as PNGs; replaced by real art in phase 7.
- **Tough enemy:** an Enemies-tab button "Spawn Tank" spawns a Chaser with **10× health**.
- **Tremor** ([Open] values): a periodic wave around the player that damages and stuns every enemy inside it.

  | Level | Damage | Radius | Stun | Cooldown |
  |---|---|---|---|---|
  | 1 | 8 | 2.5 | 0.5 s | 3.0 s |
  | 2 | 11 | 2.5 | 0.5 s | 3.0 s |
  | 3 | 11 | 3.0 | 0.5 s | 3.0 s |
  | 4 | 11 | 3.0 | 0.8 s | 2.6 s |
  | 5 | 15 | 3.5 | 0.8 s | 2.6 s |

- **Orbiting Blades: on/off cycle** (the user's idea). Starting values, [Open]: blade hit radius 0.35, and each enemy is hit at most once every 0.5 s, whichever blade touches it.

  | Level | Blades | Damage | Active / inactive | Radius | Rotation |
  |---|---|---|---|---|---|
  | 1 | 2 | 6 | 3 s / 2 s | 1.8 | 180°/s |
  | 2 | 3 | 6 | 3 s / 2 s | 1.8 | 180°/s |
  | 3 | 3 | 8 | 4 s / 1 s | 1.8 | 180°/s |
  | 4 | 4 | 8 | 4 s / 1 s | 1.8 | 240°/s |
  | 5 | 4 | 10 | always active | 2.1 | 240°/s |

  - **Superseded during implementation (confirmed by the user, 2026-12-11):** orbit 1.4 and blade hit radius 0.5 at levels 1–4; at level 5 the orbit and the blades grow together, to 1.8 and 0.85. With 1.8/2.1 and 0.35 the blades could not reach Chasers stopped 1 unit from the player. See `TECHNICAL_DESIGN.md` Section 17.
  - Haste shortens the inactive time; Expanse scales the orbit and blade size.
  - While inactive the blades are hidden and hit nothing.

## 3. Goals

1. Tremor and Orbiting Blades are offered, acquired and levelled like the 3b-1 skills, with their stat lines on the cards.
2. Haste and Expanse are offered like the other passives and change live play as decided above.
3. Every card and slot shows the item's icon.
4. "Spawn Tank" makes burn, the explosion and stun visible in the Editor and on the device.

## 4. Non-goals

- Evolutions (3c), including the four-way Gale Blade evolution the user asked for.
- Enemy health bars.
- Final art.
- Any other enemy types or a general stat-modifier framework.

## 5. Anti-goals

- A stun that does not visibly stop enemies.
- Blades that hit the same enemy every frame.
- Haste or Expanse showing different numbers on the cards than in play.
- Allocations per frame.
- Icons that are hard to tell apart at slot size.

## 6. Approaches

There is one sensible way, extending what 3b-1 built.

**Passives:**
- `PlayerStats` gains two multipliers: `CooldownMultiplier` (`1 − 0.06 × level`) and `AreaMultiplier` (`1 + 0.08 × level`).
- They reach skills through `SkillTickContext`, exactly as the damage multiplier does.

**Skills:**
- Tremor is a new `SkillTickBehaviour`.
- Orbiting Blades is a new `SkillTickBehaviour` with per-instance state: angle, phase, and per-enemy next-hit times.

| Rejected alternative | Why |
|---|---|
| A generic modifier or stat framework | An anti-goal (Section 7.2). |
| Orbiting Blades as projectiles | Their hit model (repeated hits on a cooldown) is different, and the projectile system would need special cases. |

## 7. Design

### 7.1 Passives

- `PassiveStat` gains `Cooldown` and `Area`. The assets are `Haste` (0.06) and `Expanse` (0.08), and both join the catalog pool.
- **`StatLines.ForPassive`:**
  - Haste reads "Cooldown −12%" at level 2 (label `stat.cooldown`, value with a minus sign).
  - Expanse reads "Area +16%" (label `stat.area`).
- **Where the multipliers apply** (`RunSession` and `SkillTickContext`, set from the stats in `StageRoot.ApplyStats`):
  - cooldowns in `MeleeArcBehaviour`, `ProjectileSkillBehaviour`, Tremor and the Orbiting Blades inactive time;
  - the area of every hit area listed in Section 2.
- **Cards** keep showing the skills' base values, as they already do for damage without Might.

### 7.2 Tremor

**Firing:**
- Fires on its cooldown, even with no enemy near, so its rhythm stays readable like the basic attack's.
- Every living enemy whose centre is within the radius (× area) takes the damage (× Might) and the stun.
- The cooldown is multiplied by Haste.

**Visual:** a full-circle fan that fades over 0.3 s. It reuses `MeleeArcView` at 360°, through the existing `Activated` event. *(my call)* The fade is an optional setting on `MeleeArcView`, so the approved basic-attack visual stays unchanged.

**Stat lines:** `stat.damage`, `stat.cooldown`, `stat.radius`, `stat.stun` ("0.5 s").

### 7.3 Orbiting Blades

**Behaviour:**
- Blades are spread evenly around the player and rotate at the level's speed.
- **Active phase:** for its duration, each living enemy within blade radius (× area) + its collision radius of any blade takes the damage (× Might), at most once every 0.5 s.
- **Inactive phase:** for its inactive time (× Haste), the blades are hidden and hit nothing.
- At level 5 the blades are always active.
- *(my call)* The blades start in their active phase when acquired. A level change applies its blade count, damage, radius and speed at once, and its durations from the next phase change.

**Per-enemy hit times:** kept in a dictionary inside the state. It is bounded by the pooled enemy instances, so it never needs pruning. A recycled enemy may inherit a next-hit time of under 0.5 s, which is harmless.

**Visual:** a view shows one placeholder blade sprite per blade at the blade positions the behaviour exposes, only while active.

**Stat lines:** `stat.damage`, `stat.blades`, `stat.radius`, `stat.active` ("3 s / 2 s", or "Always" at level 5).

### 7.4 Skill views

When a skill joins the run (a level-up choice or the developer grant), its view is created from an optional view prefab on its `SkillDefinition` (a `GameObject`, because Core cannot reference Runtime components):
- **Tremor:** a `MeleeArcView`.
- **Orbiting Blades:** the blade view.
- **Projectile skills:** none.

The basic attack keeps its scene view.

### 7.5 Icons

- **Definitions:** `SkillDefinition` and `PassiveDefinition` gain an `Icon` sprite.
- **Display:** `LevelUpCard` and `SlotRowsView` show the icon, falling back to today's coloured square when it is missing.
- **The icons:** twelve 128 × 128 PNGs, drawn once by an Editor script from simple shapes in each item's colour family.

| Item | Icon |
|---|---|
| Sword Swing | a sword |
| Fireball | an orange ball with a tail |
| Icicle Shard | a pale-blue shard |
| Gale Blade | a white crescent |
| Tremor | brown concentric cracks or rings |
| Orbiting Blades | two blades on a circle |
| Might | a fist or up-arrow on red |
| Haste | a lightning bolt |
| Expanse | outward arrows |
| Swiftness | chevrons |
| Vitality | a heart |
| Magnet | a horseshoe magnet |

### 7.6 Tough enemy (developer tools)

- `EnemySystem.Spawn(definition, position, healthMultiplier = 1)` scales the spawned enemy's maximum health. The same parameter can later serve the second mini-boss appearance's adjustments.
- The Enemies tab adds "Spawn Tank", which spawns one 10× health Chaser at a spawn point near the view.

### 7.7 Documentation

- **`GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`:**
  - the Orbiting Blades on/off cycle;
  - the Haste and Expanse scopes;
  - the Tremor and Orbiting Blades tables [Open].
- **`TECHNICAL_DESIGN.md`:**
  - Section 7.2: the two new multipliers;
  - Section 7.6: Tremor, Orbiting Blades and skill views;
  - Section 7.9: icons;
  - Section 17: rulings and deferred findings.

## 8. Testing and verification

**EditMode tests, written first.**

**Passives:**
- Haste at level 5 gives a cooldown multiplier of 0.7, and Expanse at level 5 an area multiplier of 1.4;
- their stat lines read as decided;
- the basic attack's cooldown and reach follow the multipliers;
- a projectile's radius, and the explosion radius, follow the area multiplier while its range does not.

**Tremor:**
- it damages and stuns every enemy within the radius and none outside;
- it fires without enemies;
- it follows Haste and Expanse;
- its level table and stat lines are as decided.

**Orbiting Blades:**
- a blade passing an enemy damages it once, and again only after 0.5 s;
- no hits while inactive;
- the phase durations follow the table and Haste;
- level 5 never goes inactive;
- the blade count and radius follow the level and Expanse;
- its ticks allocate nothing once warm.

**Level-up:** with six passives, a fifth passive is never offered once four are owned.

**Tank:** a 10× spawn has 10× health, and a later normal spawn from the pool has normal health.

**Icons:** every catalog skill and passive, and the basic attack, has an icon.

**Completion:** all EditMode tests pass, the compile is clean, and the Unity Console is clean.

**A. Unity Editor manual tests:**
- **Status effects on tanks:** spawn tanks, then:
  - Fireball visibly burns them (orange, health dropping);
  - the level 5 explosion damages neighbours;
  - Tremor turns them grey and stops them.
- **Orbiting Blades:** the cycle at levels 1, 3 and 5.
- **Passives:** Haste and Expanse visibly change rhythm and size.
- **Icons:** they appear on the cards and in the slots.
- **Full slots:** with four passives owned, no new passive card appears.

**B. Android device:**
- icon readability;
- the stun and blade visuals;
- performance with all skills.

## 9. Left to the builder

- File names.
- The exact icon drawings within Section 7.5.
- The blade sprite and colours.
- How the blade view reads blade positions.
- Localization key wording.
