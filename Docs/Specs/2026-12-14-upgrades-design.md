# Upgrades Screen: General and Warrior — Design (Phase 5b)

**Status:** Approved (2026-12-14); implemented
**Date:** 2026-12-14
**Branch:** `feature/upgrades`
**Phase:** Phase 5, second slice. 5a menus, wallet and save is done. Next: 5c skill upgrades, prices and difficulty.

**Rules this builds on:**
- `GAME_DESIGN_OVERVIEW.md`, Section 9 (permanent upgrades, Gold) and Section 5 (menus).
- `PROTOTYPE_SCOPE.md`, Sections 5.12 to 5.14.
- `TECHNICAL_DESIGN.md`, Sections 7.1, 7.2, 8, 10 and 11.

## 1. Intent

Gold gets its meaning. The player loses, spends what the run earned, and starts the next run stronger. The user's words for the feeling: "I could not pass this part, so I made my character stronger, and now I can."

Seeing all five levels of an upgrade, each with its own effect, is what makes the player want the next one.

## 2. Decisions made with the user (2026-12-14)

**Seven upgrades with five levels each.** Values are starting values for the prototype.

| | Level 1 | Level 2 | Level 3 | Level 4 | Level 5 |
|---|---|---|---|---|---|
| **Max Health** (base 100) | +10 | +15 | Health pickups restore 20% instead of 15% | +25 | +10% |
| **Health Regen** (base 0.5/s) | +0.25/s | +0.25/s | Doubled below 30% health | +0.5/s | +25% |
| **Armor** (base 0 defence) | +5 | +10 | +10 | +15 | +10% |
| **Pickup Range** (base 1.5) | +10% | +10% | +5% XP | +10% | +10% XP |
| **Damage** | +3% | +3% | +15% against bosses and elites | +6% | +8% |
| **Area** | +2% | +3% | +3% | +3% | +4% |
| **Attack Speed** (shorter cooldowns) | 1% | 2% | 2% | 2% | 3% |

The first four are the **General** group and apply to every character. The last three are the **Warrior** group.

**Prices per level, the same for all:** 50, 100, 175, 275, 400 Gold. Everything costs 7,000.

**Where the prices come from.** A bot that cannot die and farms all the time earned 220 Gold by 5:00, 680 by 10:00 and 1,300 by 15:00. In earlier tests the user collected about half of a bot's XP; half of its Gold gives about 110, 340 and 650, plus 150 for a victory: the 100 Gold reward and the stage boss's own 50. The initial 100 Gold buys two first levels before the first run. Buying everything takes about 10 runs for a player who soon wins regularly, and more for one who keeps losing (estimate).

The initial 100 Gold and the victory reward of 100 are no longer placeholders waiting for prices; like the prices, they are prototype values.

**Screen**
```
 ←        Upgrades              ● 243
 [ General ]  [ Warrior ]  [ Skills – Soon ]

 ┌────────┐┌────────┐   Armor           Lv 2
 │ Health ││ Regen. │   ✓ 1  +5 defence
 │ ■■□□□  ││ ■□□□□  │   ✓ 2  +10 defence
 ├────────┤├────────┤   ► 3  +10 defence
 │ Armor  ││ Pickup │     4  +15 defence
 │ ■■□□□  ││ □□□□□  │     5  +10% defence
 └────────┘└────────┘   [ Upgrade  ● 175 ]
```
- Tapping a card shows all five levels of that upgrade: bought, next, later.
- Buying is a separate button, so no Gold is spent by accident. Without enough Gold it is disabled and the price is red.
- In portrait the details sit below the cards.

## 3. Approaches

1. **Chosen: one data asset per upgrade**, with a list of levels, each an effect, an amount and a price. Most new upgrades and characters need no code.
2. A class per upgrade. More freedom, but many upgrades would mean many classes.
3. A general modifier framework for every stat source. `TECHNICAL_DESIGN.md` rules it out until it is needed, and seven upgrades do not need it.

## 4. How the effects work

- Upgrades apply at the start of a run and do not change during it.
- **Groups multiply, bonuses within a group add** (the user's decision, after a comparison of similar games): `(base + flat) × (1 + permanent %) × (1 + passives %)`. With Might +50% and the permanent +20%, damage is 1 × 1.5 × 1.2 = 180%. Cooldowns: `(1 − permanent %) × (1 − passives %)`. The skill upgrades of 5c will be a third group.
  - Vampire Survivors adds every source into one pool; Diablo 4 and Path of Exile multiply groups. Groups keep a permanent upgrade worth buying however strong the build gets.
  - Permanent percentages are therefore smaller than the passives' (damage 20% against Might's 50%), as the user suggested.
- Everything bought, without passives: max health 165, regeneration 1.88/s, defence 44 (about 31% less damage), pickup radius +30%, XP +15%, damage +20%, area +15%, cooldowns −10%.
- **Defence +10%** and **regeneration +25%** apply to the sum of the base and the flat amounts.
- **Doubled regeneration** applies while health is below 30% of the maximum, the threshold of the red screen edge.
- **Bosses and elites:** every damage the player deals to them is multiplied by 1.15, burn included. Burn ticks bypass `EnemySystem.ApplyDamage` today (`TECHNICAL_DESIGN.md`, Section 17); the bonus must reach them too.
- **XP bonus:** applies to XP from pickups. Fractions are carried over, so small pickups count too.
- **Health pickups** restore 20% of the maximum instead of 15%.
- The starting health of a run is the full maximum.

## 5. The screen in detail

- The Upgrades button on Stage Selection becomes active. **A small dot on it** shows that at least one upgrade can be bought with the current Gold (approved by the user). Returning keeps the selected stage, as agreed in 5a.
- The screen opens on the General tab with its first upgrade selected. The Skills tab is disabled and says "Soon".
- A purchase takes effect at once on the screen: the Gold, the pips, the list and the next price. It is saved at once.
- At level 5 the button says "Max level" and is disabled.
- A failed save shows the same warning as on Stage Selection.
- Back returns to Stage Selection.

## 6. Calls I made (please check)

- **No confirmation and no refund.** Selecting and buying are two separate taps, and no upgrade is a bad choice.
- **Upgrade names** (left to the builder by the user): Max Health, Health Regen, Armor, Pickup Range, Damage, Area, Attack Speed. None shares its name with an in-run passive, so "Haste" became Attack Speed. Existing icons are reused where they fit; regeneration and armor get placeholder icons.
- **Level-up cards keep showing base values,** as they do with passives today.
- **Developer tool:** "Max upgrades" in the General tab, to test the strongest character. Reset save clears the upgrades.
- **Tremor and cooldowns:** with everything maxed, Tremor's cooldown falls to 1.6 s with a 0.8 s stun, so enemies near the player are stunned about half of the time (today at most 44%). This is checked with the difficulty in 5c.
- **An older build still loses what it does not know** when it opens a newer save. Only we install older builds; a rule for that comes with the released game.

## 7. Technical constraints

- **Core:** the upgrade definition, the calculation of the totals from the bought levels, the purchase rule, and the stat formula. Pure and tested. `PlayerStats` takes the totals as a second source.
- **Runtime:** `ProgressionService` buys (enough Gold, not at the maximum, save) and stays the only class that changes the profile. `StageRoot` reads the totals at run start.
- **Save:** the profile gains a list of upgrade ID and level. The version stays 1: a save without the list reads as nothing bought. Levels above the maximum are clamped when read; unknown IDs are kept.
- IDs are stable and unique. The upgrades are listed in `ContentCatalog` in display order.
- The group is a property of the upgrade, so later characters and the skill group only add values.
- The cooldown multiplier may fall to 0.63 (0.9 × 0.7). No lower limit is added; the code comment that assumes 0.7 is updated.
- Nothing allocates per frame.

## 8. Non-goals

Skill upgrades, the Shop, refunds, sounds and effects on purchase, final art, and tuning of the stage's difficulty.

## 9. Left to the builder

Layout, sizes and colours within the HUD rules (both orientations, safe area, touch targets of at least 48 dp), how a level's text is put together from keys, class names beyond Section 7, and the placeholder icons.

## 10. Verification

- **EditMode tests:** the totals for each effect kind; the combination with passives; buying with enough, exactly enough and too little Gold, and at the maximum; save and load with upgrades, with none, and with a level that is too high; the XP fractions; the doubled regeneration at the threshold; damage to ordinary enemies, elites and bosses; blades still hit Chasers and Runners that stand against the player with Expanse and Area at the maximum (the Runner's margin is about 0.06 units); the shipped values match the table in Section 2; the screen's states; the dot.
- **Editor:** buying and the effect in a run, both orientations. A bot comparison of the boss fight with no upgrades and with all.
- **Device:** readability of the screen, the feeling of the first purchases, the empty first second of a run from 5a.
- The Tester profile compiles.

## 11. Documents to update with the implementation

`GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`: the table, the prices and the percentage rule. `TECHNICAL_DESIGN.md`: Sections 7.1, 7.2, 7.8, 8, 10, 11, 15 and 17.
