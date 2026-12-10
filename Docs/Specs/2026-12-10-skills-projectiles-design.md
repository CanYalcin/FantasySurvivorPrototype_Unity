# Acquired Skills, Part 1: Projectiles and Status Effects — Design (Phase 3b-1)

**Status:** Approved (2026-12-10)
**Date:** 2026-12-10
**Branch:** `feature/skills-projectiles`
**Phase:** Phase 3. Slices: 3a level-up flow (done), **3b-1 this slice**, 3b-2, 3c evolutions. `TECHNICAL_DESIGN.md` Section 16.
**Rules:**
- `GAME_DESIGN_OVERVIEW.md`: Basic attack and acquired skills; Element system.
- `PROTOTYPE_SCOPE.md`: Sections 5.4–5.6.
- `TECHNICAL_DESIGN.md`: Sections 6, 7.2, 7.6, 7.7, 7.8, 9.2, 17.

## 1. Intent

The player can only grow the basic attack and passives so far. This slice brings the first acquired skills:
- **Fireball**, which burns;
- **Icicle Shard**, which slows;
- **Gale Blade**, which pierces.

It also adds the two systems they need: projectiles and simple status effects. The level-up screen starts offering new skills for the three free skill slots.

## 2. Decisions made with the user (2026-12-10)

**Content of phase 3b (the full set, built across 3b-1 and 3b-2).** The values are starting points, balanced later through gameplay.

| Skill | Targeting | Behaviour | Level 1 | Levels |
|---|---|---|---|---|
| **Fireball** (Fire) | Nearest enemy | A fireball that has a chance to **burn** the enemy it hits (damage per second). | Damage 12, burn chance 30%, burn 2/s for 3 s, cooldown 1.4 s | Damage, burn chance, +1 fireball at level 3, a small explosion at level 5 |
| **Icicle Shard** (Ice) | Random enemies | Ice shards at random targets that **slow** what they hit. | Damage 6, 2 shards, slow 30% for 1.5 s, cooldown 1.6 s | Shard count, slow strength and duration, damage |
| **Gale Blade** (Wind) | Facing direction | A crescent wind blade that **pierces** along its path. | Damage 10, pierces 3, range 8, cooldown 1.5 s | Pierce count, damage, a second blade backwards at level 4 |
| **Tremor** (Earth, 3b-2) | Around the player | A periodic ground wave that **stuns** briefly. | Damage 8, radius 2.5, stun 0.5 s, cooldown 3 s | Radius, damage, stun time, cooldown |
| **Orbiting Blades** (no element, 3b-2) | Orbits the player | Blades circling the player that hit what they touch at intervals; no status. | 2 blades, damage 5, radius 1.8, each enemy hit every 0.5 s | Blade count, damage, rotation speed |

| Passive | Per level |
|---|---|
| Might | damage +10% |
| Haste (3b-2) | skill cooldowns −6% |
| Expanse (3b-2) | area and reach +8% |
| Swiftness | move speed +8% |
| Vitality | max health +15% (changed from 3a's +20%) |
| Magnet | pickup radius +10% |

- **Effects belong to skills, not to elements.** Burning, slowing, stunning and piercing are properties of these particular skills. A future fire skill need not burn, and so on. The element remains a label for distribution and future systems.
- **Status rules:**
  - Burning again refreshes the duration; burns do not stack.
  - Of several slows, the strongest applies.
  - A stunned enemy neither moves nor deals contact damage.
- **Split:** 3b-1 builds projectiles, status effects, Fireball, Icicle Shard and Gale Blade. 3b-2 builds Tremor, Orbiting Blades, Haste, Expanse and the skill and passive icons.

## 3. Goals

1. The level-up screen offers the three new skills as "New" choices while a skill slot is free, and their upgrades up to level 5. No new-skill card appears once the four skill slots are full.
2. **Projectiles:** pooled projectiles move each frame and hit enemies along the path they travelled, so even fast projectiles do not pass through. A piercing projectile hits each enemy at most once.
3. **Status effects:** burn, slow and stun follow the rules above and are visible on the enemy (a tint per status).
4. The three skills behave as described, scale with their level tables and the Might passive, and show their stats on the cards.

## 4. Non-goals

- Tremor, Orbiting Blades, Haste, Expanse and the final icons (3b-2). The status system includes stun now because it is the same small system; Tremor uses it in 3b-2.
- Evolutions (3c), enemy projectiles (phase 4), and status resistance or elemental reactions (out of the prototype).
- Projectile and obstacle interaction: projectiles pass over obstacles, as agreed.

## 5. Anti-goals

- A fast projectile that skips an enemy between frames.
- A piercing projectile that hits the same enemy twice.
- A skill firing at nothing every frame, or wasting its cooldown when no target exists. Gale Blade is the exception: it always fires in the facing direction, like the basic attack.
- Allocations per frame in projectile or status updates.
- Burn ticks so frequent that the white hit flash flickers constantly.

## 6. Approaches

There is one sensible way, set by `TECHNICAL_DESIGN.md`:
- **`ProjectileSystem`** is pooled. Hit detection uses the agreed starting approach (Section 9.2): each projectile's swept path for the frame is tested against the enemy registry, with a small per-projectile hit set for piercing.
- **Skills** are new `SkillTickBehaviour`s on the existing skill pattern.
- **Status effects** are per-enemy state updated in the enemy's own tick.

| Rejected alternative | Why |
|---|---|
| Physics2D triggers or casts for projectiles | Only if the starting approach fails (Section 9.2). |
| A generic effect or status framework | Three fixed statuses are enough; a framework is an anti-goal in Section 7.6. |

## 7. Design

### 7.1 Projectiles (Runtime, test-first)

- **`Projectile`** (a pooled component) holds:
  - position, velocity, radius, damage;
  - remaining range or lifetime;
  - the maximum number of enemies it can hit (`MaxHits`) and a small hit set. A non-piercing projectile has 1; "pierces N" means it hits up to N enemies in total. *(my call)*
  - an on-hit payload: the status to apply and its chance, plus an optional explosion radius for Fireball level 5.
- **`ProjectileSystem`** (owned by `RunSession`, ticked in step 5) spawns, moves, hits and despawns projectiles:
  - **Hit test:** each projectile's segment from its previous to its current position is tested against each living enemy as a swept circle: segment-to-point distance ≤ projectile radius + enemy collision radius.
  - Hits are applied in order along the path.
  - A projectile that runs out of pierce, range or lifetime is despawned.
  - Hits go through `EnemySystem.ApplyDamage` with the run's damage multiplier.
  - **Aiming *(my call)*:** Fireball and Icicle Shard fly straight towards where their target was when fired; they do not home in. A shot that misses despawns after travelling 10 units. Gale Blade travels its range of 8.
  - Pooled projectiles reset their state on reuse.
  - Projectiles ignore obstacles.
- **Explosion *(my call)*:**
  - Fireball level 5 explodes only when it hits an enemy.
  - Every other living enemy within 1.2 units of the impact point takes half the fireball's damage once.
  - The enemy that was hit takes only the impact.
  - Each enemy caught in the explosion rolls the fireball's burn chance on its own, independently of the impact's roll *(user decision, 2026-12-10)*.
- **Visuals:** a sprite per projectile kind (placeholders):
  - Fireball: an orange circle;
  - Icicle Shard: a small pale-blue diamond;
  - Gale Blade: a white crescent, approximated by a stretched ellipse facing its direction.
- **Sorting:** above enemies, below the player's health bar.

### 7.2 Status effects (test-first)

- **Each `Enemy` holds three statuses:**
  - **Burn:** damage per second and an end time. It deals its damage in ticks every 0.5 s through `ApplyDamage`.
  - **Slow:** a factor and an end time; the strongest active slow applies.
  - **Stun:** an end time.
- **API:** `EnemySystem.ApplyBurn(enemy, dps, duration, runTime)`, `ApplySlow(enemy, factor, duration, runTime)` and `ApplyStun(enemy, duration, runTime)`. Re-applying refreshes; burn does not stack.
- **Details *(my call)*:**
  - The first burn tick lands 0.5 s after the burn is applied.
  - A slow at least as strong as the active one replaces it (factor and end time). A weaker slow is ignored while the stronger one lasts.
  - **Might** scales every damage a skill deals: direct hits, explosions and burn. The burn rate is fixed when the burn is applied.
- **Movement:**
  - The enemy exposes `MoveSpeedMultiplier`: 0 while stunned, `1 − slow` while slowed, otherwise 1.
  - `ChaseBehaviour` multiplies its speed by it.
  - A stunned enemy skips contact damage.
- **Tint:**
  - while burning, orange; while slowed, pale blue; while stunned, grey;
  - with several statuses, the colour follows the priority stun > slow > burn;
  - the white hit flash takes precedence;
  - the definition tint returns when none is active.
- **Burn ticks** do not flash, so the flash stays a hit signal.

### 7.3 The three skills

| Skill | Targeting | Projectile speed / radius | Level 1 | Level 2 | Level 3 | Level 4 | Level 5 |
|---|---|---|---|---|---|---|---|
| Fireball | Nearest living enemy within 9 units; none → no shot, cooldown waits | 9 / 0.3 | dmg 12, burn 30% (2/s, 3 s), cd 1.4 s, 1 ball | dmg 15 | 2 balls (the second at the next nearest; the same enemy if only one exists) | burn 45% (3/s) | explosion radius 1.2 |
| Icicle Shard | Distinct random living enemies within 9 units (repeats only if fewer exist); none → no shot | 11 / 0.2 | dmg 6, 2 shards, slow 30% for 1.5 s, cd 1.6 s | 3 shards | slow 40% for 2 s | dmg 9 | 4 shards |
| Gale Blade | Facing direction, always fires | 10 / 0.5, range 8 | dmg 10, pierces 3, cd 1.5 s | pierces 5 | dmg 14 | + a second blade backwards | dmg 18, pierces 8 |

- Each is a `SkillTickBehaviour` asset with a five-level table. It describes its levels as stat lines (up to five) for the cards.
- Damage is multiplied by the Might multiplier.

### 7.4 Level-up integration

- **Pool:** the skill pool (Fireball, Icicle Shard, Gale Blade) lives in `ContentCatalog`.
- **New skills:** `LevelUpService` offers `NewSkill` choices for unowned skills while a skill slot is free.
- **Applying a new skill:** the run's `SkillSystem.Add`s the skill and the loadout records it at level 1. Upgrades work as today.
- **Card:** "New" plus all of the skill's level 1 stat lines.

### 7.5 Passive values

- Vitality becomes +15% per level.
- The other passives keep their 3a values.
- Haste and Expanse arrive in 3b-2.

### 7.6 Developer tools

- **New "Skills" tab:** for each skill in the pool, a button that adds it (or levels it up) through the normal level-up apply path, plus its current level. Each skill can then be tested without waiting for a level-up.

### 7.7 Documentation

- **`GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`:** the full 3b content (five skills, six passives), "effects belong to skills, not elements", and the status rules. All values [Open].
- **`TECHNICAL_DESIGN.md`:**
  - Section 9.2: the implemented starting approach.
  - Section 7.6: the skill and status structure.
  - Section 17: this slice's rulings and deferred findings.

## 8. Testing and verification

**EditMode tests, written first.**

**Projectiles:**
- a slow projectile hits an enemy on its path;
- a fast projectile (a 3-unit step in one frame) hits an enemy it passes over;
- a projectile moving towards a fast enemy coming the other way hits it;
- a non-piercing projectile stops at its first hit;
- a projectile that pierces 3 hits three enemies, then stops, and never hits one enemy twice;
- a missed shot despawns at its range;
- the range ends a projectile;
- a pooled projectile comes back clean;
- an explosion deals half damage once to the other enemies within its radius, and not again to the enemy that was hit;
- burn is scaled by Might.

**Statuses:**
- burn ticks every 0.5 s for its duration and does not stack, while re-burning refreshes it;
- the strongest slow wins;
- a stun stops movement and contact damage;
- the multiplier returns to 1 after expiry;
- the tint follows the active status, with the flash taking precedence.

**Skills:**
- Fireball targets the nearest enemy within range, fires nothing without a target (and keeps its cooldown ready), and applies burn at its chance (a seeded random source);
- Icicle Shard picks distinct random targets and slows them;
- Gale Blade always fires in the facing direction and pierces;
- each uses its level table;
- each describes its levels as stat lines.

**Level-up:**
- new skills are offered while a slot is free, and no longer when four skills are owned;
- choosing one adds it to the run and the loadout.

**Completion:** all EditMode tests pass, the compile is clean, and the Unity Console is clean.

**A. Unity Editor manual tests:**
- Each skill, via the developer Skills tab:
  - Fireball flies at the nearest enemy and sometimes burns it (orange tint);
  - Icicle Shard hits random enemies and slows them (blue tint, slower);
  - Gale Blade flies forward and cuts through several.
- The skills level up with the expected changes.
- Cards show their stats.
- Performance looks fine with about 50 enemies and all three skills.

**B. Android device test:** needed for feel and readability of the new effects.

## 9. Left to the builder

- Exact file names.
- Projectile sprites and colours within "placeholder, readable".
- How the random source is injected for tests.
- The pool sizes.
- Localization key names for the new stat lines and skill names.
