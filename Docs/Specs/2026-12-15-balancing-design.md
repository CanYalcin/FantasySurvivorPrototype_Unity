# Balancing — Design (Phase 7a)

**Status:** Part 1 approved by the user (2026-12-15), part 2 (2026-12-16)
**Branch:** `feature/balancing`
**Phase:** Phase 7, first of three slices (7a balancing, 7b art, 7c performance).

## Intent

Balance from numbers of real runs instead of impressions. Part 1 shows those numbers; part 2 changes skills, Stage 2 and the final boss with them.

## Part 1

**Statistics.** The Results screen stays as it is and gets a button "Statistics" (the user's idea; researched: Vampire Survivors shows level, damage, time and damage per second per weapon after a run, Brotato the damage of each weapon).

| Skill | Share | Per second |
|---|---|---|
| Sword Swing | 41% | 320 |
| Orbiting Blades | 27% | **410** |

- Sorted by share. The best value of each column is gold.
- "Per second" counts from the moment the skill was taken, because a late skill's share looks small.
- Damage counts as health really lost: a hit of 20 on an enemy with 5 health counts 5.
- Burn belongs to Fireball. An evolved skill keeps the damage and the time of its base skill.

**Boss rewards.**
- A mini-boss gives exactly one level at once (the user's idea), its health pickup, and 100 Gold instead of 10.
- The final boss gives 200 Gold instead of 50.
- A won run brings about 330 Gold more; all upgrades take about 8 to 11 runs instead of 9 to 13. Accepted.

**Documents:** the expected level at 15:00 becomes about 40 without upgrades, what the user tested and found right (it said 33 to 35).

**Cleanups** from `TECHNICAL_DESIGN.md`, Section 17, whose trigger had passed.

## Part 2 (approved with changes by the user, 2026-12-16)

The user's runs showed Tempest at 58–68% and Blade Halo at 80% of all damage, and Icicle Shard far behind.

**Goal (user):** every skill carries the early game; nobody should have to take Orbiting Blades. Icicle Shard and Tremor may be exceptions. Gale Blade and Tempest make the game winnable, so they come down only a little.

| Damage, levels 1–5 | Before | Now |
|---|---|---|
| Sword Swing | 10, 13, 15, 15, 20 | 12, 15, 17, 18, 23 |
| Fireball | 12, 15, 15, 15, 15; blast 0.8 | 12, 16, 16, 18, 20; blast 1.2 |
| Icicle Shard | 6, 6, 6, 9, 9 | 9, 9, 10, 13, 15; two enemies per shard from level 3 |
| Gale Blade | 10, 10, 14, 14, 18 | 10, 10, 13, 13, 17 |
| Tremor | 8, 11, 11, 11, 15 | 8, 11, 13, 15, 17 |
| Orbiting Blades | 6, 6, 8, 8, 10 | 6, 6, 8, 8, 9 |
| Tempest | 22 | 18 |
| Blade Halo, inner and outer | 10, 12 | 9, 11 |

The user set Gale Blade's levels 4 and 5; level 3 follows with 13, so that no level lowers the damage.

**Fireball:** a ball with a blast radius explodes at the end of its range. Without one it vanishes as before.

**Final boss, both stages:**
1. At half health the ring shrinks from 40 to 28 units within 4 s.
2. The flame wave comes twice, 1 s apart: a single wave at the player's new place, six waves into the gaps of the first.
3. 25 enemies in the ring instead of 20.

Set aside: three teleports in a row. Stage 2 stays as it is until the new skills are judged.

## Second round (user, 2026-12-16)

Three runs (5:35, 5:51, 6:00) were enjoyable for the first five minutes with Gale Blade, Fireball or Orbiting Blades. The user changed:

| Skill | Levels 1–5 |
|---|---|
| Fireball | cooldown 1.2 s instead of 1.4 s |
| Icicle Shard | 2, 3, 4, 4, 5 shards |
| Gale Blade | damage 10, 12, 14, 16, 20; Tempest 20 |
| Tremor | cooldown 3.0, 2.9, 2.8, 2.7, 2.6 s; radius 2.1, 2.3, 2.6, 2.8, 3.1 |
| Orbiting Blades | damage 6, 7, 8, 9, 9; on/off 3/2, 3.3/1.7, 3.6/1.4, 4/1 s, always; orbit 1.2, 1.3, 1.4, 1.5, 1.6; hit radius 0.5, 0.5, 0.6, 0.7, 0.8 |

Tremor's wave now hits an enemy when its ring touches them. The ring still follows the player.

## Third round (user, 2026-12-16)

Four runs of 6:10 to 7:02, ended on purpose after the first mini-boss. Tremor and Orbiting Blades are right. The user changed:

- **Gale Blade and Tempest:** the blade grows evenly while it flies, hit radius and look alike, to 1.5 times its first size at the end of its range. It hits more enemies instead of hitting harder.
- **Icicle Shard:** damage 9, 10, 11, 12, 14; it was too strong for a utility skill.

## Fourth round (user, 2026-12-16)

The user beat the final boss in Stage 1 and finds it good now. Gale Blade and Tempest are right (about 75 damage per second). The user changed:

- **Icicle Shard:** damage 9, 10, 12, 13, 15; 2, 3, 3, 4, 5 shards; a shard hits one enemy again. The second hit may return with an evolution.
- **Flame wave:** 14 units per second instead of 7. The warning and the slow wave together left so much time that it never hit.
- **Four strikes:** the whole shape is 30% bigger below half health. Distances grow with the circles, so the gaps behind the boss stay.

## Fifth round (user, 2026-12-16)

The faster wave makes the final boss harder and more fun; nothing more to change there. Icicle Shard dealt much less damage, which the user accepts because the ice pits will lift it.

- **Fireball**, the weakest skill: 1, 2, 2, 2, 3 balls instead of 1, 1, 2, 2, 2; damage 12, 12, 16, 18, 20; blast radius none, none, 0.7, 1, 1.3 instead of 1.2 at level 5 only. A third ball takes the third nearest enemy. About 55 to 60 damage per second is the aim.

## Sixth round (user, 2026-12-16)

Fireball reaches 64 damage per second in Stage 1 and is right. Stage 2 with every permanent upgrade has the right difficulty, but some skill upgrades need work:

- **Fireball, level 5:** +0.4 blast radius instead of +0.9; the blast was huge even without Expanse (2.2, now 1.7).
- **Gale Blade, level 5:** a returning blade narrows on its way back, as it widened on its way out.

## Seventh round (user, 2026-12-16)

- **Evolution pairs, settled for good:** Sword Swing + Might, Gale Blade + Swiftness, Orbiting Blades + Expanse, Icicle Shard + Magnet, Fireball + Haste, Tremor + Vitality. The last two get their evolved forms in the full game. Set aside: Fireball + Expanse with Orbiting Blades + Haste, because Haste does nothing for blades that are always active.
- **Frost Storm**, Icicle Shard's evolution: 15 damage, 6 shards, 50% slow, ice pits. At most 12 pits instead of 8, two volleys' worth.
- **Icicle Shard, level 5 of the upgrade:** a shard hits one more enemy, instead of the pits.
- **Orbiting Blades, level 5 of the upgrade:** every 3 s a copy of each blade flies 6 units outward and hits up to 3 enemies. The old burst left the enemies near the player alone for too long. The user looks at it again for the full game.

## Eighth round (user, 2026-12-16)

A won Stage 2 run with every permanent upgrade: Blade Halo 202, Frost Storm 175, Fireball 156 damage per second. The difficulty is right and the thrown blades are good, but Frost Storm was too strong and slowed the whole screen, which took the fun out of it.

- **Frost Storm:** only one shard of a volley leaves an ice pit. The slow stays at 50%.
- **Icicle Shard's upgrade:** level 3 gives a 10% shorter cooldown instead of 8%; level 5 gives 2 more shards instead of a second hit.

Order from here: the skills, then the final boss in Stage 1, then the permanent upgrades and Stage 2.

## Not changed

The enemies of both stages, the XP curve, and total damage on the Results screen.
