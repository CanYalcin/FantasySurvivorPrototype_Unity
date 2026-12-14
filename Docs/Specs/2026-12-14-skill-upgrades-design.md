# Skill Upgrades and the Hard Stage — Design (Phase 5d)

**Status:** Waiting for approval
**Date:** 2026-12-14
**Branch:** `feature/skill-upgrades`
**Phase:** Phase 5, last slice. 5a menus and save, 5b general and warrior upgrades and 5c pacing are done. Next: phase 6 (settings, audio, Turkish).

**Rules this builds on:**
- `GAME_DESIGN_OVERVIEW.md`, Section 6 (skills, evolutions), Section 7 (statuses) and Section 9 (permanent upgrades, Gold).
- `TECHNICAL_DESIGN.md`, Sections 7.2, 7.5, 7.6, 9 and 11, and the follow-ups in Section 17.

## 1. Intent

In *Jotunnslayer* the user enjoyed the god upgrades most. Skill upgrades are this game's version: the player picks favourites and makes them visibly better. The fifth level of each is the reward to save up for.

Stage 2 becomes the wall these upgrades are for: "I could not pass it, I grew stronger, now I can."

## 2. Decisions made with the user (2026-12-14)

**Six skill upgrades**, in the third tab of the Upgrades screen:

| | Level 1 | Level 2 | Level 3 | Level 4 | Level 5 |
|---|---|---|---|---|---|
| **Sword Swing** | +8% damage | +20° swing angle | 6% shorter cooldown | +10% damage | **Every 4th swing is a full circle** |
| **Fireball** | +10% damage | +10% burn chance | +10% damage | +30% burn damage | **+0.5 blast radius: it explodes from skill level 1 on, and wider at level 5** |
| **Icicle Shard** | +10% damage | Slow lasts 0.5 s longer | 8% shorter cooldown | +10% slow | **Ice pits** |
| **Gale Blade** | +10% damage | Pierces 2 more enemies | +20% range | +10% damage | **25% wider blades** |
| **Tremor** | +10% damage | +8% area | +12% damage | +10% area | **Stunned enemies are slowed by 30% for 1.5 s afterwards** |
| **Orbiting Blades** | +10% damage | The rest is 0.4 s shorter | Spins 15% faster | Hits the same enemy 15% sooner again | **One more blade** |

**Ice pits** (the user's idea):
- Every hit of a shard leaves a pit: radius 1, 2.5 s, half-transparent blue, under the enemies.
- It slows every enemy in it as much as the shard does. Bosses take half, as with every slow.
- A hit inside a living pit renews that pit instead of making another one.
- At most 8 pits; the oldest goes first. They deal no damage.

**Prices:** 50, 100, 175, 275 and 600 Gold; 1,200 per skill. The last level costs more than in the other groups because it gives much more. With the 7,000 for the other groups everything costs 14,200, about 12 runs at the user's 1,100 to 1,550 Gold per victory.

**Stage 2, the hard stage:**
- Its enemies and bosses are stronger from the first second. Same schedule, same map, no new enemies.
- **Aim:** a fully upgraded warrior finds it as hard as Stage 1 without upgrades, "possible, but very hard". Without upgrades the player dies early.
- **Reward:** 300 Gold for a victory instead of 100.
- Its card is red and says "Hard". It is not locked.

## 3. Approaches

1. **Chosen: the same upgrade assets as before, with a skill each.** The common effects (damage, cooldown, area) reach every skill in one place; each special effect is read by the skill that has it.
2. Upgraded copies of the skill assets. No new code for numbers, but five more versions of every skill and evolution to keep in step.

## 4. How it works

- A skill upgrade does not give the skill; it must be found in the run. The evolved form keeps the upgrade.
- **The third group multiplies** with the other two: damage is base × (1 + skill %) × (1 + permanent %) × (1 + passives %). Within the group, bonuses add. Cooldowns and areas likewise.
- **Sword Swing:** the fourth swing of every four covers 360° with its normal reach, and its visual shows it. The angle never exceeds 360°. Twin Slash counts its swings the same way.
- **Fireball:** the blast radius is the skill's own (0, or 0.8 at level 5) plus 0.5, then the area multipliers. Blast damage follows the existing rule (half the hit).
- **Icicle Shard:** +10% slow means 40% becomes 50%. A pit uses the slow the shard has at that moment, and its radius grows with area bonuses.
- **Gale Blade:** 25% wider means hit area and sprite.
- **Tremor:** the slow starts with the stun and lasts 1.5 s longer than it. Its stun itself is not upgraded on purpose: it is strong already.
- **Orbiting Blades:** the rest never falls below 0. At skill level 5 and as Blade Halo the blades never rest, so level 2 of the upgrade helps only before that. The extra blade joins the inner ring of Blade Halo.
- Level-up cards keep showing base values.

## 5. Calls I made (please check)

- **The wider Fireball blast counts for the burn too:** everyone in it rolls the burn chance, as today at level 5.
- **Pits slow enemies that walk in, also after the shard's own slow is over.** Of several slows the strongest counts, as today; they do not add up.
- **The victory reward belongs to the stage** from now on, not to the general economy settings.
- **Stage 2's strength** is set with the play-mode bot: one factor for health and one for damage on top of Stage 1's tables. The user's test decides.
- **"Max upgrades"** of the developer tools covers the skills too.
- **Stage 2 keeps the best time** it has; it was set on the easy copy. Reset save clears it.

## 6. Technical constraints

- **Core:** the new effects, a group `Skill`, the skill an upgrade belongs to, and totals per skill. Pure and tested.
- **Runtime:** a skill instance knows its upgrade totals, also after an evolution. The skill system applies the common effects; behaviours stay stateless assets.
- **Pits** are pooled and ticked centrally, after the projectiles, and nothing allocates per frame. They are no physics objects.
- **Save:** the same list of upgrade IDs and levels as in 5b; nothing else changes.
- `StageDefinition` gains the victory reward and whether it is hard.

## 7. Non-goals

More characters, upgrades for passives or evolutions, locking stages, new enemies or bosses, sounds, the damage per skill on the Results screen (balancing phase), and tuning Stage 1 again.

## 8. Left to the builder

Layout of six cards in the third tab (both orientations, as in 5b), the look of the pit and of the full-circle swing within the existing placeholder style, texts, class names, and how the specials are passed to the skills.

## 9. Verification

- **EditMode tests:** every effect of the table on its skill and, where there is one, on the evolved form; the three groups multiplied; the pit rules (renewal, limit, strength, bosses, expiry); the shipped values and prices; the reward per stage; the third tab and the hard card.
- **Bot:** Stage 2 with every upgrade against Stage 1 without any: health lost per minute relative to the maximum, and the boss fights. Stage 2 without upgrades: how early the player would die.
- **Device:** each fifth level once; readability with many pits; frame rate; a run on Stage 2 with everything; fleeing along the short axis (from 5c).
- The Tester profile compiles.

## 10. Documents to update with the implementation

`GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`: the table, prices, pits, Stage 2 and the reward. `TECHNICAL_DESIGN.md`: Sections 7.2, 7.5, 7.6, 8, 11 and 17.
