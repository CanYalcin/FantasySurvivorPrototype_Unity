# Balancing — Design (Phase 7a)

**Status:** Part 1 approved by the user (2026-12-15); part 2 follows from the user's test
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

## Part 2 (after the user's runs)

1. Skill damage, only where the numbers show a clear outlier.
2. Stage 2: enemy damage +10%, final boss health +50% and damage +20% (agreed as a start; judged again after the skills).
3. Final boss: changes to its attacks, because it could be beaten without taking damage.

## Not changed

Stage 1, the XP curve, and total damage on the Results screen.
