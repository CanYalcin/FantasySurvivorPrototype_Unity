# Pacing — Design (Phase 5c)

**Status:** Approved (2026-12-14); implemented
**Date:** 2026-12-14
**Branch:** `feature/pacing`
**Phase:** Phase 5, third slice. 5a menus and save and 5b upgrades are done. Next: 5d skill upgrades, prices and a hard Stage 2.

**Builds on:** `GAME_DESIGN_OVERVIEW.md`, Section 8; `PROTOTYPE_SCOPE.md`, Section 5.8; `TECHNICAL_DESIGN.md`, Sections 7.5, 7.8 and 17.

## 1. Intent

Fix what took the fun out of the user's two full runs of 5b: crowds of chargers, an empty screen when running away, XP lost at the final boss, and a last quarter that is easier than the one before it.

## 2. Today, measured

A play-mode bot that fights, dodges and walks to pickups plays much like the user: 984 Gold at 15:00 against the user's 1,081 for the whole run, every item taken at 13:55 against 13:00.

- **Chargers:** 8 to 12 alive on average, at most 23.
- **Running in one direction** at about 3:20: 11 to 16 visible enemies instead of 33 when standing. Running up, at most three were visible for 22% of the time. Only 11 to 27% of the visible ones were in front.
- **XP on the ground at 15:00:** about 1,000, some two levels.

## 3. Decisions made with the user

1. **Chargers:** at most 6% of the target number of living enemies, which is 3 when they first come and 5 to 6 late in the run.
2. **Enemies left behind**
   - An ordinary enemy is removed 2 units outside the screen's edge instead of 18 units from the player.
   - While the player runs, about 70% of the new enemies come from the side they run toward and 30% from the two sides next to it; none from behind. The side follows the stronger axis of the movement. While the player stands, they come from everywhere, as today.
   - They are spread along the whole edge, not aimed at the player, and keep a distance from the ones that came just before. The way ahead is not kept free on purpose: then running straight would meet nobody.
   - Along the screen's short axis (added after the user's test): 40% come from ahead and none from the middle fifth of that edge, because an enemy there comes into view only about half a second before it touches the player.
3. **Before the final boss**, at 15:00:
   - All XP on the ground flies to the player and arrives within 2 s. XP dropped later is not pulled. Health pickups stay.
   - No new enemies come. The living ones go on fighting.
   - The level-ups are chosen, then 1.5 s pass, then the ring rises and the boss arrives.
   - Mini-bosses do not get this.
4. **Health pickups** from ordinary enemies: at most one every 30 s. Bosses and elites are not affected.
5. **XP curve:** in a run without upgrades, the build should be complete at about the final boss.
6. **The last four minutes** are measured again and made harder if they are still easier than the ones before.

## 4. Calls I made

- **The drop chance per kill is doubled** (Chaser 0.5% → 1%) together with the 30 s limit. Otherwise the early minutes, which were fine, would lose health pickups too. The rate becomes about the same in every minute, between one and one and a half.
- **Ring swarms** start far above and below the screen. Their enemies, and those of stampedes, are only removed at the short distance once they have been on screen.
- **Bosses and elites** keep their own rule: never removed, brought back ahead of the player.
- **Inside the ring of the final boss** nothing changes.
- **The developer tools' "Stage boss" button** spawns the boss at once, without the calm before it.

## 5. Non-goals

The magnet item, mini-boss rewards, prices, skill upgrades, and Stage 2, which keeps the same schedule as Stage 1 until 5d.

## 6. Verification

- **EditMode tests** for every rule in Sections 3 and 4.
- **The same bot** again: chargers, visible enemies while running, the time of the last upgrade, health lost per minute.
- **Device:** the feeling of a full run; frame rate when running, because enemies are replaced more often.
