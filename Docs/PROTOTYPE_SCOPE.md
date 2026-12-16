# Fantasy Survivor-like — Prototype Scope

**Document status:** Pre-production working document  
**Version:** 0.31  
**Last updated:** 2026-12-16  
**Purpose:** Define the limited playable prototype intended for gameplay/technical validation and GitHub portfolio presentation.

> This document describes the prototype, not the eventual full commercial game. The prototype is a deliberately small, reviewable slice of the intended game. Its completion does not mean the commercial game is finished or ready for store publication.
>
> **How to read this document:**
>
> - **Section 5** lists **required** prototype features.
> - **Section 6.1** lists **optional** items that may be added if useful but are not needed for completion.
> - **Section 6.2** lists **deferred** features that are out of scope for the prototype.
>
> Decision labels follow the Game Design Overview convention: **[Agreed]**, **[Working Proposal]**, **[Open]**, **[Deferred]**. A section's **Status** line applies to everything in that section unless an individual item carries its own label. Unresolved numerical values are always **[Open]**.
>
> This document records design and scope decisions only. Technical architecture, system boundaries, data structures, and implementation order will be discussed separately in a technical design document.

---

## 1. Why we are building this prototype

**Status:** [Agreed]

The prototype has two purposes:

1. Validate whether the core combat and progression loop is enjoyable and technically feasible.
2. Produce a **polished, playable portfolio project**: a documented Unity project that demonstrates a complete but deliberately limited game experience, including functional menus, settings, and permanent progression. It is not a bare hypercasual gameplay test.

The prototype should demonstrate real gameplay programming and engineering decisions without becoming a content-heavy game or a full commercial game specification. After reviewing the prototype, we will decide whether and how to continue toward the full mobile game.

### Portfolio boundary

**Status:** [Agreed]

The prototype's source code and documentation are the intended public portfolio artefact; a playable build is published next to them (see below). The eventual full commercial game's complete source code does not need to be made public. This is a deliberate separation between a public technical demonstration and a later commercial product.

### Public repository and prototype build distribution

**Status:** [Agreed] unless marked

#### Public GitHub repository

- The Unity project source code and appropriate project documentation are intended for a public portfolio repository.
- Keep the normal Unity project files and settings required for another developer to clone and build the project.
- Do not commit prebuilt Android APK/AAB files or other generated player builds.
- Do not include private credentials, signing keystores, passwords, private service configuration, or other secrets.

#### Prototype build distribution

- The Android – Tester build is published under the repository's GitHub Releases, so a visitor can play without Unity (user, 2026-12-16; before, builds were shared privately only).
- It is not intended for a store.
- Never publish the Dev build with its developer tools, and never commit a build.
- The prototype's test configuration, development-only tools, and temporary test data are not part of the eventual commercial game's public build.
- The eventual commercial game will be a separate, clean project/build. Prototype content and configuration are not automatically carried over.

### Prototype asset policy

**Status:** [Agreed]

- The prototype uses self-created placeholder visuals.
- If audio assets are needed, use self-created or appropriately licensed audio. Do not introduce assets with unclear redistribution rights.
- Do not use the friend's contributed boss characters, names, artwork, or lore in the public prototype before permission and asset-sharing terms are agreed.
- No third-party asset packages are currently required. If an external asset becomes useful, check both modification and public-repository redistribution rights before adding it.
- Use generic placeholder names and visuals; do not present prototype placeholders as final commercial-game content.

### Public repository licensing

**Status:** [Agreed]

The code is under the **MIT** licence (user, 2026-12-16). The user's fight music, `Audio/Music/Fight.ogg`, is excluded and stays all rights reserved. The other sounds and the font are CC0. A license disclaimer can disclaim warranties and limit certain liabilities, but it cannot guarantee protection against every legal claim or responsibility in every jurisdiction.

## 2. Prototype target

| Area | Prototype target | Status |
|---|---|---|
| Genre | 2D top-down survivor-like / bullet heaven | [Agreed] |
| Initial device | Android phone for hands-on testing: Redmi Note 8 Pro | [Agreed] |
| Orientation | Landscape primary; portrait also supported and playable | [Agreed]; final choice [Open] |
| Rendering | 2D; no 2.5D/3D | [Agreed] |
| Players | Single-player, offline | [Agreed] |
| Main menu | Play and Settings; a title/logo may be displayed | [Agreed]; final title/logo [Open] |
| Stage selection | Two playable stages (the second is the hard stage) with their best results, the Gold balance, access to Upgrades, and navigation back to the Main Menu | [Agreed] |
| Results | Shown after victory or defeat; continuing returns to Stage Selection | [Agreed] |
| Play area | One bounded stage play area (crossing it takes roughly 40–120 s) with small static obstacles; distant enemies removed, distant bosses moved near the player | [Agreed]; sizes, thresholds, and edge visuals [Open] |
| Stage | One 15-minute reference stage | [Agreed]; pacing is a [Working Proposal] |
| Run | One fresh play attempt through the test stage at a time | [Agreed] |
| Characters | One playable warrior character with one fixed, non-elemental Level 1 basic attack: a melee arc in the facing direction | [Agreed]; values [Open] |
| Active skill loadout | 4 total slots: built-in basic attack plus up to 3 acquired skills | [Agreed] |
| Acquired skill pool | 5 additional skills: Fire, Ice, Wind, Earth/Stone, and one non-elemental | [Agreed] |
| Passive loadout | 4 slots | [Agreed] |
| Passive pool | 6 passives available as level-up choices | [Agreed] |
| Evolutions | 4 paths: basic attack and 3 additional skills, each with one designated passive | [Agreed] |
| XP expectations | About Level 40 at baseline; about Level 45 with XP bonuses; no level cap | [Agreed]; curve [Open] |
| Level-up fallback | Heal or Gold in the normal level-up interface when no normal progression options remain | [Agreed]; amounts [Open] |
| Defence | Generic armour/defence: DamageTaken = BaseDamage × 100 / (100 + Defence) | [Agreed]; values [Open] |
| Gameplay HUD | Health, level and XP bar, run Gold, timer, skill and passive icons, pause button, boss health bar, off-screen boss indicators; safe-area aware | [Agreed]; health bar above the player and XP bar at the top agreed; the rest of the layout [Open] |
| Enemies | 6 ordinary enemy types: the four required samples, a Runner and an Exploder | [Agreed] |
| Mini-bosses | 1 mini-boss archetype, used at two encounters; second appearance numerically strengthened | [Agreed]; values [Open] |
| Stage boss | 1 mandatory stage boss | [Agreed] |
| Pause menu | Resume, Settings, Abandon Run (with confirmation) | [Agreed] |
| Settings | Master, music, and sound effects volume; language selection | [Agreed] |
| Audio | Basic audio infrastructure connected to functional volume controls | [Agreed]; the full game's sounds [Open] |
| Languages | Turkish and English for all player-facing UI text; until the player chooses, Turkish on a Turkish device, otherwise English | [Agreed] |
| Upgrades | Permanent general, character and skill upgrades, opened from Stage Selection | [Agreed]; values and prices [Open] |
| Gold | Four sources (initial wallet, fallback, enemy kills, victory reward); HUD counter; settlement at run end | [Agreed]; amounts [Open] |
| Persistence | Local save of settings, Gold, upgrades, and stage results; no backend | [Agreed] |
| Build distribution | Source on a public repository; Tester build under GitHub Releases; no builds or secrets committed | [Agreed] |
| Monetization | No real-money purchases, advertisements, or monetization SDKs | [Agreed] |

## 3. Terminology

**Status:** [Agreed]

- **Stage:** The map/story encounter being played, with its own duration, enemy composition, objectives, and boss encounter.
- **Run:** One play attempt through a stage. A run starts with a fresh in-stage build and ends in victory or defeat. The prototype contains two stages, the second a harder version of the first.
- **Abandon Run:** A pause-menu action that, after confirmation, ends the run through the normal defeat flow.
- **Basic attack:** The built-in Level 1 skill assigned to the prototype character at the start of a run. It follows the same skill progression and evolution rules as other skills. In the prototype it is not associated with an element.
- **Acquired skill:** An additional active skill selected through level-up choices and placed in one of the three remaining active skill slots.
- **Passive:** A passive upgrade selected through level-up choices and placed in one of four passive slots.
- **Designated passive:** The single passive specifically assigned to an active skill as its evolution requirement. An active skill can have only one designated passive.
- **Evolved skill / Level 6:** The transformed form of a Level 5 skill after its evolution option is selected. It replaces the original skill in the same slot.
- **Fallback choices:** The Heal and Gold options shown in the normal level-up interface when no normal progression options remain.
- **Run Gold:** Gold earned during a run, tracked separately from the wallet until the run ends.
- **Gold balance / wallet:** The persistent Gold total, spent on permanent upgrades.
- **Initial wallet balance:** The small persistent Gold amount the player starts with so the first upgrade can be bought at once.
- **Victory reward:** The additional Gold granted only for successfully completing the stage.
- **Back action:** The Android system/device back button or gesture.

## 4. Prototype player flow and gameplay loop

**Status:** [Agreed]

### Player flow

1. Launch the app and arrive at the main menu (Play and Settings; a title/logo may be displayed).
2. Optionally open Settings.
3. Press **Play** to open the Stage Selection / Level Map screen.
4. Optionally open Upgrades from Stage Selection to buy permanent upgrades with Gold, then return to Stage Selection.
5. Select a stage, which enables the Play button; press it to start the run.
6. Play the run (gameplay loop below).
7. When the run ends in victory or defeat (including a confirmed Abandon Run), the accumulated run Gold — plus the victory reward on victory — is added to the persistent wallet, and the Results screen is shown.
8. Continue from Results to return to Stage Selection.

### Gameplay loop

1. Start a run in the single 15-minute reference stage with the fixed prototype character, its Level 1 basic attack, and any purchased permanent upgrades applied.
2. Move using a virtual joystick.
3. Automatically attack using the basic attack and any acquired skills.
4. Defeat enemies and collect experience. Enemy kills may award Gold, shown by an immediate update to the run Gold counter in the HUD.
5. Level up. The game pauses while the level-up choice interface is shown, and the selection is mandatory. Choose one of up to three valid skill/passive/upgrade/evolution options; if no normal progression options remain, choose Heal or Gold in the same interface. Gameplay resumes immediately after the choice.
6. Improve skills and passives through their ordinary levels, up to Level 5.
7. When a Level 5 skill has its designated passive at any level, its evolved form becomes a possible level-up choice. Select that choice to evolve the skill.
8. Encounter the mini-boss at approximately minute 5, its numerically strengthened second appearance at approximately minute 10, and the stage boss at approximately minute 15.
9. Win by defeating all mini-bosses and the stage boss that spawned during the stage; lose if player health reaches zero or the player confirms Abandon Run.
10. Show the Results screen.

During a run, the player can pause manually through the pause menu. The game also pauses automatically when the application enters the background or loses focus.

## 5. Required prototype features

Everything in this section is required for prototype completion unless an item is explicitly marked otherwise.

### 5.1 Player movement, camera, and orientation

**Status:** [Agreed] unless marked

- One controllable character.
- Mobile virtual joystick, usable with either hand: it starts anywhere in the full-width lower part of the safe area, appears at the touch point, and is invisible while idle. It is the only direct gameplay control. Its device-accepted feel is preserved.
- Landscape is the primary design orientation and the reference for layout and UI. Portrait is also supported and playable; the orientation is not locked. Test both layouts.
- Keep gameplay rules substantially the same between orientations.
- **[Working Proposal]** Comparison hypothesis: keep the short side of the visible play area consistent in world units, then compare comfort, visibility, usable space, and potential future PC-port implications.
- Calculate enemy spawn positions relative to camera-visible bounds so enemies enter from outside the visible screen.
- Use one bounded play area for the stage. Crossing it from edge to edge takes roughly 40–120 seconds at base movement speed. The player cannot leave it, and enemies spawn only inside it and never inside an obstacle.
- Include small static obstacles that block movement. The player and enemies slide along them; enemies do not use pathfinding and may be held up by an obstacle until the player moves. Projectiles pass over obstacles. Stage design avoids long walls and enclosing shapes.
- An ordinary enemy left off-screen and far from the player is removed silently (no rewards or death effect), and ordinary spawning refills the population. A mini-boss or stage boss left off-screen and far away is moved to an off-screen position near the player (ahead of them when they are running), keeping its health and state.
- Off-screen bosses are shown by direction indicators at the screen edge.
- Evaluate camera framing, spawn behaviour, and usable play area in each orientation.
- **[Deferred]** Boss pathfinding; added only if obstacles trap a boss in practice.
- **[Open]** Stage size, distance thresholds, play-area edge visuals, and camera behaviour near the edge.

### 5.2 Combat and damage

**Status:** [Agreed] unless marked

- Automatic attacks; no manual attack button.
- The character begins with one built-in Level 1 basic attack. The prototype character is a warrior whose basic attack is a melee arc swung in the facing direction, hitting every enemy inside it; it has no knockback.
- Up to three additional acquired skills may be selected, for four active skill slots in total including the basic attack.
- **[Working Proposal]** Skills use different attack/targeting patterns. The prototype includes a small representative set, such as nearest-target, random-target, fixed-direction, and/or area attacks; not every pattern is required if it adds unnecessary work.
- Fixed-direction attacks use the character's current/last facing or movement direction, not an arbitrary world axis.
- Automatic targeting must respect a practical skill range.
- Ranged enemies must not hit the player from off-screen before entering the visible play area.
- Melee enemies damage the player on contact.
- Each enemy type defines a contact range that is longer than its stopping distance near the player, so enemies that reach the player can damage it. Every enemy touching the player can hit; being surrounded is the main threat, balanced through contact damage values rather than a limit on simultaneous attackers.
- Each enemy instance has its own contact-damage cooldown. There is no global invulnerability window after a hit; another enemy may damage the player independently.
- Ranged and special enemies use their representative projectile or special attack behaviour with readable attack cues.
- No elemental resistance system.
- No dash or active dodge button.
- No separate complex melee attack-animation system is required for the basic contact-damage rule.
- **[Open]** Cooldown durations, damage values, and exact per-skill targeting ranges.

### 5.3 Health and defence

**Status:** [Agreed] unless marked

- The prototype character has a baseline passive health-regeneration property.
- Ordinary enemies may drop health pickups/orbs at a low probability: set per enemy type (Chaser 1%). A health pickup restores 15% of maximum health, looks clearly different from XP pickups (pink, larger) and never merges with them (values [Open], 2026-12-11).
- Mini-bosses provide a more reliable health pickup.
- Damage cooldown is tracked per enemy instance; there is no global post-hit invulnerability window.
- Generic armour/defence is required and must functionally reduce incoming damage, using DamageTaken = BaseDamage × 100 / (100 + Defence). Defence never goes below zero. Health is tracked with fractional precision and displayed rounded.
- Healing beyond maximum health is wasted; health pickups are still collected, and Heal can still be chosen, at full health.
- No elemental resistance.
- **[Open]** Regeneration rate, drop rules, healing amounts, and armour/defence values.

### 5.4 XP collection and progression budget

**Status:** [Agreed] unless marked

- Enemies drop experience pickups.
- The player has a base pickup radius. At least one passive increases XP pickup radius across its levels.
- Active XP pickups have a high soft cap. Above it, only off-screen pickups far from the player merge with a nearby off-screen pickup, at that position, into one higher-tier pickup holding the combined XP. On-screen pickups and pickups being pulled toward the player never merge. XP is never deleted; if nothing can merge, the cap is temporarily exceeded.
- XP progression expectations for the 15-minute reference stage:
  - **Baseline:** without XP-related upgrades or meaningful XP pickup radius bonuses, reaching approximately **Level 40** by the end is normal (33–35 until 2026-12-15; the user tested the higher pace and found it right).
  - **With bonuses:** when the player invests in XP pickup radius or other relevant progression bonuses, reaching approximately **Level 45** is normal.
  - **Curve (2026-12-13, values [Open]):** a level costs 5 + 3 × (level − 1) + 0.25 × (level − 1)² XP. The squared part came after the user's 4c-2 test, in which every upgrade was taken by minute 8–9, and grew from 0.2 after the full runs of 5b (2026-12-14), in which the build was complete at 13:00. All upgrades together take level 43, so without permanent upgrades the build is complete at about the stage boss.
  - These are balancing expectations, not level caps or strict limits. The player may reach Level 50, Level 100, or higher; do not prevent high levels artificially.
- Balance XP gain so the build is meaningfully developed by the stage boss.
- The normal progression pool is finite. Once all normal choices are exhausted, the Heal/Gold fallback (Section 5.5) becomes available through the same level-up interface. This is intentional and is not a balancing failure.
- Do not introduce a hard level cap or an artificial limit on total level-ups.
- **[Open]** Exact XP curve, pickup-radius values, and bonus amounts, to be determined through implementation and gameplay testing.

### 5.5 Skill and passive progression

#### Content pool and slots

**Status:** [Agreed] unless marked

- One built-in basic attack, fixed for the prototype character and not associated with an element.
- Five additional skills in the level-up pool: one Fire, one Ice, one Wind, one Earth/Stone, and one not associated with an element. The player may acquire up to three per run.
- Six passives in the level-up pool; the player may acquire up to four per run.
- Four active skill slots in total, counting the built-in basic attack.
- Four passive slots.
- A selected skill or passive cannot be removed or replaced during the current run.
- The skills and passives: Fireball, Icicle Shard, Gale Blade, Tremor and Orbiting Blades; Might, Haste, Expanse, Swiftness, Vitality and Magnet (decided 2026-12-10; see Section 5.6 and the Game Design Overview's Element system).
- **[Open]** Their balance.

#### Levels

**Status:** [Agreed]

- All prototype skills and passives have ordinary levels 1–5.
- A skill starts at Level 1 when acquired; the basic attack starts at Level 1 at run start.
- Fully maxed skills and passives are not offered again as ordinary level-up options.
- Once the four active skill slots are full, unowned additional skills are no longer offered. Existing eligible skills may still appear for upgrades; eligible evolved forms may still appear.
- Once the four passive slots are full, unowned passives are no longer offered. Existing passives may still appear for upgrades.

#### Evolution

**Status:** [Agreed] unless marked

- The prototype includes four evolution paths: the built-in basic attack and three additional skills (changed from two on 2026-12-11 and from three on 2026-12-16).
- An active skill can have only one specifically designated matching passive for its evolution.
- A skill at Level 5 with its designated passive owned at any level becomes eligible to evolve.
- The passive does not need to be Level 5.
- The evolved form is added to the available level-up choices; evolution is not automatic.
- When the player selects the evolved form, it replaces the original skill in the same slot.
- The evolved skill is referred to as Level 6 and changes its name, icon, visual effect, and attack behaviour.
- No separate evolution menu, chest, or mandatory evolution animation is required. The level-up selection itself triggers the transformation.
- The prototype must at least validate the transformation and its gameplay/visual difference.
- **Prototype evolutions** (decided 2026-12-11):

  | Skill | Designated passive | Evolved form ([Open] values) |
  |---|---|---|
  | Sword Swing | Might | **Twin Slash**: 150° swings, alternating forward and backward, every 0.6 s (20 damage, reach 1.8) |
  | Gale Blade | Swiftness | **Tempest**: blades in four directions, 20 damage, piercing 10 |
  | Orbiting Blades | Expanse | **Blade Halo**: the level-5 ring (9 damage) plus an outer ring turning the opposite way (4 blades, 11 damage, orbit 2.8) |
  | Icicle Shard | Magnet | **Frost Storm** (2026-12-16): 6 shards, 15 damage, 50% slow, and one shard of every volley leaves an ice pit |

  - An eligible evolution joins the level-up candidates with the same chance as any other card; there is no guarantee.
  - A passive is the designated passive of at most one skill; every passive has its skill (user, 2026-12-16). **Fireball + Haste** (more volleys, blasts and burns) and **Tremor + Vitality** (it wants the player close to the enemies) are settled too; their evolved forms come with the full game, so the game does not show those two pairs yet.
  - An evolved skill (Level 6) takes no further upgrades.

#### Level-up choices, reroll, and fallback

**Status:** [Agreed] unless marked

- The level-up screen always appears when a level-up is earned. It is never silently skipped.
- The game remains paused while the level-up choice interface is shown and resumes immediately after the player selects an option.
- The level-up selection is mandatory. The system/device back action must not close, dismiss, skip, or cancel the level-up interface, and gameplay cannot resume without a selection.
- When normal progression options are available, present up to three valid choices (new skill, new passive, upgrade, or evolution); if fewer than three valid choices remain, show fewer.
- The player chooses one option.
- Provide one free reroll per run for normal progression choices.
- Do not offer a fully maxed skill/passive as an ordinary upgrade. An eligible evolved form may be offered even though its base skill is Level 5.
- When no normal progression options remain, the **same level-up choice interface** presents exactly two choices. There is no separate fallback screen.
  - **Heal:** restore some player health.
  - **Gold:** grant run Gold (Section 5.13).
- No reroll is available while the Heal/Gold fallback is shown.
- The fallback is a simple safety mechanism, not a separate progression system. Do not design or implement an elaborate fallback economy.
- Reaching the fallback is intentional. The player can keep gaining levels after normal choices are exhausted, and each subsequent level-up offers Heal or Gold. Normal choices do not need to remain available until the end of the stage.
- Ad-based rerolls are not integrated into the prototype.
- **[Open]** Heal and Gold amounts.

### 5.6 Elements

**Status:** [Agreed] unless marked

- The four elemental families are Fire, Ice, Wind, and Earth/Stone.
- Element distribution: one Fire, one Ice, one Wind, and one Earth/Stone acquired skill, plus one non-elemental acquired skill. The built-in basic attack is also non-elemental. In total, the prototype has four elemental and two non-elemental active skills.
- Give elements recognizable visual/gameplay identities.
- No elemental resistance system.
- No element combination/reaction system.
- **Effects belong to skills, not to elements** (decided 2026-12-10). A skill's element is its family label; burning, slowing, stunning and piercing are properties of the particular skills below. A future fire skill need not burn.
- **Prototype content** (decided 2026-12-10; every value [Open] and balanced through play):

  | Skill | Element | Behaviour | Level 1 |
  |---|---|---|---|
  | Fireball | Fire | Fires at the nearest enemy; each hit may **burn** (damage over time). A second ball at level 2 and a third at level 5, each at the next nearest enemy; a higher burn chance; and from level 3 an explosion (radius 0.7, 1, 1.3) that hits other enemies for half the damage and rolls the burn chance for each. A ball that can explode also does so at the end of its range, instead of vanishing (user, phase 7a). | 12 damage, 30% burn (2/s for 3 s), 1.2 s |
  | Icicle Shard | Ice | Shards at random enemies that **slow** what they hit. | 9 damage, 2 shards, 30% slow for 1.5 s, 1.6 s |
  | Gale Blade | Wind | A blade along the facing direction that **pierces** several enemies and widens as it flies, to one and a half times its first size at the end of its range (user, phase 7a); a second blade backwards at level 4. Tempest's blades do the same. | 10 damage, pierces 3, range 8, 1.5 s |
  | Tremor | Earth/Stone | A ground wave that runs outward around the player within 0.4 s and **stuns** briefly; it hits an enemy when its ring touches them (user, phase 7a). | 8 damage, radius 2.1, 0.5 s stun, 3 s |
  | Orbiting Blades | None | Blades circling the player that hit what they touch, each enemy at most every 0.5 s. They spin for a while, then disappear (3 s on / 2 s off, a little longer with each level), and are always active at level 5. The orbit and the hit radius grow with the levels (to orbit 1.6, hit radius 0.8) so enemies against the player stay in reach. The blades are round, spinning shuriken sprites of one size; only their hit radius grows (decided 2026-12-11). | 2 blades, 6 damage, orbit 1.2 |

  Passives (per level): Might +10% damage; Haste −6% cooldowns of every skill, the basic attack included (it also shortens Orbiting Blades' off time); Expanse +8% hit areas only (basic-attack reach, Tremor radius, the blades' orbit and size, the Fireball explosion, projectile width) but never targeting or shot ranges; Swiftness +8% move speed; Vitality +15% maximum health; Magnet +10% pickup radius (decided 2026-12-10).
- **Status rules** (decided 2026-12-10): burning again refreshes the duration and burns never stack; of several slows the strongest applies; a stunned enemy neither moves nor deals contact damage.
- **Area hits reach the enemy's edge** (decided 2026-12-11): a skill hits an enemy as soon as its area touches the enemy's body, so big enemies can be hit from farther away. The basic attack, Tremor and the Fireball explosion were shortened by the Chaser's radius (0.4) at the same time, so against Chasers nothing changed.
- **[Open]** Balance of every skill, passive and status value.

### 5.7 Enemy content and behaviours

**Status:** [Agreed] unless marked

Include exactly the following content targets for the prototype:

1. **Six ordinary enemy types** (the four required samples below, plus the Runner and the Exploder added in phases 4b and 4c-2):
   - Swarm / low-durability melee enemy.
   - Ranged enemy.
   - Heavy / tank enemy.
   - Special-mechanic enemy: a charger (decided 2026-12-11).
2. **One mini-boss archetype**, reused at the two scheduled encounters:
   - The second appearance uses the same archetype and the same attack patterns as the first.
   - It is strengthened only through numerical adjustments such as health, damage and, if needed for balance, attack frequency.
   - Do not introduce additional attack patterns or new mechanics for the second appearance.
3. **One stage boss**, mandatory for prototype completion.

- Enemies can award Gold when killed (Section 5.13).
- **[Open]** Exact enemy and boss stats, the specific numerical adjustments for the second mini-boss appearance, and enemy-specific Gold rewards.
- **Prototype roster** (decided 2026-12-11 in phase 4b; every value [Open]):

  | Enemy | Behaviour | Health | Speed | Contact damage | XP | Gold | Health drop |
  |---|---|---|---|---|---|---|---|
  | Chaser | Swarm: chases the player | 10 | 2.7 | 1 | 1 | 10% × 1 | 1% |
  | Runner | Chases; fragile, and faster than the player's base speed of 5: as fast as a player with every Swiftness level (raised from 4.0 on 2026-12-13, when it felt slow); used for stampedes | 5 | 7.0 | 1 | 1 | 5% × 1 | 0.5% |
  | Heavy | Chases; slow, large and tough | 60 | 1.6 | 4 | 4 | 30% × 2 | 2% |
  | Ranged | Closes to about 6 units and onto the screen, then holds; every 2 s fires a dodgeable shot (3 damage, 6 units/s, 12 units range) at the player's position | 15 | 2.2 | 0 | 2 | 15% × 1 | 1% |
  | Charger | Chases; within 6 units and on screen it stops, shows a red warning line for 0.6 s, then dashes about 5 units along it, recovers and waits 3 s | 25 | 2.0 (12 dashing) | 5 | 2 | 15% × 1 | 1% |

  - **Contact damage is relative to the Chaser's 1:** the Chaser's danger is in numbers, so tougher enemies hit harder per touch. The per-minute damage multiplier applies to every enemy and to the ranged shot.
  - **Visible area:** the ranged enemy fires only while on screen. The charger starts its warning only while on screen; once the warning has started, the wind-up and the dash continue even if the charger leaves the screen, because the player has already seen the warning and walking away makes the dash miss.
  - Enemy shots ignore obstacles and can always be sidestepped.
- **Boss rules** (decided 2026-12-11, after research into what players like and dislike in this genre's bosses):
  - Moments in which a boss cannot be hit are short and readable (changed 2026-12-13; before: none at all). No forced arena, except for the stage boss fight, the finale. The crowd keeps attacking during the fight.
  - Every attack is telegraphed for about 0.8 s or more, starts only while the boss is on screen (unless its marker is on the player), and can be escaped on foot, because the player has no dash.
  - Every attack is followed by a recovery in which the boss stands still and can be hit, also with the melee basic attack.
  - Bosses are immune to stuns (a stun would freeze the whole fight) and slowed only half as much. Their damage is taken normally.
  - Fights are tuned to 45–90 s with an average build.
- **Mini-boss** (decided 2026-12-11 in phase 4c-1; every value [Open]): a big, slow brute that repeats three attacks in a fixed, learnable order, 2.5 s apart:
  1. **Slam:** a circle around itself fills up for 1.4 s, then hits the player if they are still inside (radius 4, 15 damage).
  2. **Charge:** a lane as wide as the boss is shown for 0.9 s, then the boss dashes 8 units along it.
  3. **Meteors:** 12 rocks fall one after another within about 1.5 s, each marked on the ground for 1 s (radius 1.1, 10 damage). Every third one is aimed at the player, the others spread around them with room to walk between. This replaced an expanding ring after the user's test (2026-12-13).
  - Health 1200, speed 1.8, contact damage 8, before the minute's multipliers. The second appearance is stronger only through those multipliers.
  - Rewards: a guaranteed health pickup, exactly one level at once, and 100 Gold (raised in phase 7a; 30 XP and 10 Gold felt too small).
  - When a boss dies, its pending attacks vanish with it.
- **Stage boss** (decided 2026-12-13 in phase 4c-2; every value [Open]): a fire boss that jumps to the player and slowly takes space away. Where the mini-boss says "wait, read, escape", this one says "never stand still, watch the ground". Four attacks in a shuffled order, never the same twice in a row:
  1. **Teleport:** it vanishes and cannot be hit; its landing spot, where the player stood, is marked. 1 s later it lands with a strike (radius 2.5, 15 damage) and stands still for 0.5 s. It may do this from off screen, so it cannot be outrun.
  2. **Four strikes:** four circles right against its body (radius 1.8) land together after 1.2 s: one toward the player, two at its sides leaning toward the player, and one behind it (15 damage). They keep the player away from the boss; the only gaps are behind it (shape drawn by the user, 2026-12-13). Below half health the whole shape is 30% bigger (user, phase 7a).
  3. **Flame wave:** after 0.9 s a crescent flies 16 units at the player, at 14 units per second, and widens as it goes (15 damage; twice as fast since phase 7a, because the warning and a slow wave left too much time). Below half health six go out at once, evenly around, with gaps between them. 1 s later a second volley follows (phase 7a): a single wave at the player's new place, six into the gaps of the first.
  4. **Lava:** marked circles around the player (radius 3) burn for 25 s: 4 damage every 0.5 s while standing inside. At most 9 at once, about 20% of the full ring, always with a way between them, and never on the player.
  - After every 5 attacks it is exhausted and stands still for 2 s. Below half health the gaps between attacks shrink from 1.6 s to 1.1 s; the warnings stay as long.
  - Health 1500, speed 2.4, contact damage 10, before the minute's multipliers; 200 Gold.
- **Stage boss fight** (decided 2026-12-13; values [Open]):
  - **Before it** (phase 5c, user's idea): at 15:00 all XP on the ground flies to the player within 2 s, no new enemies come, the level-ups are chosen, and 1.5 s later the ring rises and the boss arrives. XP dropped during this stays, and so do health pickups. Mini-bosses come without this.
  - A **ring of fire** 40 units wide rises around the player and the boss, about 8 s to cross. Obstacles it touches burn away, and it shifts to fit at the edge of the map. This is the only arena in the run. The player and bosses cannot leave it; other enemies can walk in. At half the boss's health it shrinks to 28 units within 4 s, pushing everyone it confines inward (phase 7a: the boss could be beaten without taking damage).
  - The rising ring burns the crowd down to the 25 nearest enemies, without rewards. All ranged enemies and exploders burn.
  - The constant flow stops: about 25 enemies, Chasers and a few Chargers, stay around (20 before phase 7a), and every 20 s (30 s before the user's test) a ring of 24 Chasers or 24 Runners arrives, unless more than 40 enemies live.
  - A mini-boss that is still alive is brought into the ring and must be defeated too.
- **Elites** (decided 2026-12-13; values [Open]): stronger individuals of a known type with a golden ring, neither ordinary nor bosses: ×4 health, ×1.5 damage, ×1.3 size, ×5 XP and Gold, 25% chance of a health pickup, stunned half as long. They are never removed for being far away. They escort bosses: none at 5:00, 2 Heavies at 10:00, 4 Heavies and 2 Chargers at 15:00.
- **Exploder** (decided 2026-12-13; values [Open]): an ordinary enemy from 6:00, rare (at most 3% of the target number, 2–3 at once), and none arrive while a boss lives. It runs at the player, stops 1.8 units away, and after 1 s explodes (radius 2.5, 12 damage). Killed earlier, it leaves the same marked explosion where it died. It hurts only the player. Health 15, speed 3.4, no contact damage, 2 XP.
- **[Deferred]** Shielded enemies: moments when an enemy cannot be hit are allowed if they are short and readable (user idea, 2026-12-13).

Do not permanently bind behaviour to lore factions or creature identities. A bird, frog, skeleton, cultist, or demon may be assigned whichever behaviour fits its design. The prototype validates behaviour samples, not the final creature taxonomy.

### 5.8 Stage pacing, boss schedule, and win/fail rules

**Status:** [Agreed] unless marked

- **[Working Proposal]** The 15-minute stage is the initial balancing reference, and the 5/10/15-minute boss schedule is the pacing pattern being tested.
- Increase enemy pressure over time.
- **Pressure model** (decided 2026-12-11; every value [Open]):
  - **Minute table:** each minute has a target number of living enemies, from 15 at 0:00 to 100 at 14:00. The director refills toward it at up to 10 per second, and normal refill stays at or below 150.
  - **Swarms:** a ring around the player at 2:00, 6:00 and 11:00 (sizes in the swarm assignment below), and a 30-enemy stampede from one side at 4:00, 8:30 and 13:00. A swarm always spawns in full, even at the cap.
  - **Breathers:** the target is halved for 12 s after each swarm and after each boss kill. The boss is the peak of the tension, so the rest comes after it, not when it arrives (decided 2026-12-11).
  - **Strength per minute** (revised after the user's tests of 4a and 4b): each minute has its own health and contact-damage multiplier for newly spawned enemies, with bigger steps at the 5:00 and 10:00 boss moments. Health rises from ×1.0 at 0:00 to ×1.6 at 5:00, ×2.44 at 10:00 and ×3.4 from 15:00; damage from ×1.0 to ×1.18, ×1.39 and ×1.6. The 4b test found the earlier tables (up to ×5.0 and ×2.0) too hard once the new enemy types were in, so every step's growth was cut by 40%. Since phase 5c the crowd's damage, not the bosses', grows a little more in the second half (×1.05 from 6:00 to ×1.2 from 12:00), because fewer chargers made those minutes easier.
  - **Enemies left behind** (phase 5c, user's test): an ordinary enemy is removed 2 units outside the screen's edge; swarm enemies, which start farther away, only once they were on screen. While the player runs, about 70% of the new enemies come from the side they run toward and 30% from the two sides next to it, spread along the edges, none from behind. The way ahead is not kept free: running straight would then meet nobody. Along the screen's short axis, where an enemy ahead comes into view only about half a second before it touches the player, 40% come from ahead and none from the middle fifth of that edge (user's test, 2026-12-14).
  - **Health pickups** (phase 5c): ordinary enemies drop at most one every 30 s. Kills per minute grow during a run, and without this the last minutes overflowed with health. Bosses and elites are not affected.
  - **Enemy mix** (phase 4b): Chasers from 0:01 (weight 6; the first second is empty so that the finger gets from Play to the joystick, user's test, 2026-12-14), ranged enemies from 1:30 (weight 1, and never more than 20% of the target number of living enemies, because melee cannot reach them and they would pile up; user's test, 2026-12-13), chargers from 3:00 (weight 1.5, and never more than 6% of the target: 3 at first, 6 late; user's test, 2026-12-14), heavies from 5:00 (weight 1) and exploders from 6:00 (weight 0.5, see above). Runners appear only in stampedes.
  - **Swarm assignment** (phase 4b, following the user's note that stampedes are for fast, fragile enemies and rings for slow, tough ones): all three stampedes are 30 runners; the 2:00 ring is 24 Chasers, the 6:00 ring 14 heavies and the 11:00 ring 16 heavies.
  - **Elites** escort the second mini-boss and the stage boss (see the enemy content section).
  - **[Deferred]** For later stages, a previous stage boss's bodyguards become the next stage's ordinary enemies, giving a sense of story progression.
- Around minute 5, spawn the mini-boss archetype.
- Around minute 10, spawn its numerically strengthened second appearance.
- Around minute 15, spawn the stage boss.
- The stage timer and ordinary enemy spawning continue while bosses remain alive.
- A scheduled boss spawn is not postponed because an earlier boss is still alive. If the first mini-boss remains alive at minute 10, the second appearance still spawns. If either mini-boss remains alive at minute 15, the stage boss still spawns.
- There is no automatic victory or automatic failure at 15:00, and no hard time limit in the prototype.
- **Victory:** defeat every mini-boss and the stage boss that spawned during the stage. When the last one dies, the remaining enemies, hazards and the ring vanish, nothing can hurt the player any more, and the run is won 1.5 s later. Escorts need not be killed. Dying in the same moment still loses (decided 2026-12-13). Victory grants the stage completion reward (Section 5.13).
- **Defeat:** player health reaches zero, or the player confirms Abandon Run. Both use the same defeat/results flow and settlement rules.
- If the run ends (defeat or victory) at the same moment a level-up is earned, the run end takes precedence and the level-up interface is not shown.

Shorter stages (5, 10, or other durations) are not required in the first prototype.

### 5.9 Results and debug information

**Status:** [Agreed] unless marked

- Show a simple end-of-run Results screen after both victory and defeat (including Abandon Run). It is not the final commercial results screen.
- Continuing from Results returns to Stage Selection.
- The Results screen shows (decided 2026-12-13 in phase 4d):
  - the outcome;
  - the **time** played, the boss fight included. A defeat before the stage boss time shows it against that goal, such as `12:42 / 15:00`, because the HUD timer counts down and never tells how long the player lasted;
  - the **enemies defeated**, counting only the player's kills;
  - the **Gold** earned, the victory reward included, as one number;
  - a **Statistics** button that opens each skill's share of the damage and its damage per second (phase 7a);
  - the **build**: skills and passives with their levels.
- The frozen battle stays visible behind it. Its button says "Back to Stages", because "Continue" after a defeat reads as if the run went on (user, 2026-12-14). The button and the back action work only after the 0.5 s fade-in, so a steering finger does not press it by accident.
- "New best!" when the run beat the stage's best result (Section 5.12, phase 5a).
- Expose enough debug information during development to evaluate enemy counts, spawn pacing, XP flow, damage, health drops, Gold flow, and frame performance.

### 5.10 Pause menu and abandoning a run

**Status:** [Agreed]

- The player can pause manually during a run.
- The existing automatic pause when the application enters the background remains (see Section 7).
- The pause menu contains:
  - **Resume**
  - **Settings**
  - **Abandon Run**
- Restart Run is not a required pause-menu option.
- Using the back action while the pause menu is open resumes gameplay.
- Selecting Abandon Run shows a confirmation dialog.
- If confirmed, the run follows the normal defeat flow and shows the same defeat/results experience as when the player's health reaches zero. It does not grant the victory reward.
- Abandoning in the short moment after the last boss fell still counts as a victory.
- Abandoning does not return directly to the main menu and does not bypass the Results screen.
- Use a clear, natural label such as "Abandon Run". The exact localized wording is chosen during UI implementation.

### 5.11 Settings, audio, and localization

**Status:** [Agreed] unless marked

#### Settings

- Settings is accessible from both the main menu and the pause menu.
- Leaving Settings (including via the back action) returns the player to the screen it was opened from.
- The Settings screen contains:
  - Master volume
  - Music volume
  - Sound effects volume
  - Language selection
- Language and volume values persist between application sessions.
- Do not build a complex settings framework.

#### Audio infrastructure

- Basic audio infrastructure and functional volume controls are required.
- The Master, Music, and Sound Effects volume controls are connected to the audio system; they are not decorative UI.
- Avoid an unnecessarily complex audio management framework.
- Do not automatically add sound effects to every attack, enemy hit, or combat event. Excessive simultaneous sounds could create an unpleasant experience.
- **Prototype sounds (phase 6b, chosen by the user):** music for the menus, the fight (the user's own song) and the final boss. Effects for: being hurt (at most one per 0.5 s), low health (a heartbeat, once), health pickup, level-up, card, evolution, boss arrival and death, victory, defeat, buttons, purchases, enemy deaths (at most six per second), and of the skills only the sword, the fireball's explosion and Tremor. XP pickups are silent. Several are good enough for the prototype only; the user chooses the full game's sounds and makes its music. Sources: `Assets/_Project/Audio/SOURCES.md`.

#### Localization

- The prototype supports **Turkish** and **English**.
- All player-facing prototype UI text is available in both languages.
- Until the player chooses a language, the game follows the device's at every start: Turkish on a Turkish device, otherwise English (phase 6a).
- Use a simple, maintainable localization approach. No elaborate localization framework or external translation service is required.

### 5.12 Main menu, stage selection, and navigation

**Status:** [Agreed] unless marked

#### Main menu

- The main menu has exactly two buttons:
  - **Play**
  - **Settings**
- A game title/logo may be displayed.
- There is no Upgrades or Shop button on the main menu.
- No How to Play screen; the basic control scheme does not require one.
- No Exit button is required for the Android prototype.
- **[Open]** The final game title/logo; a placeholder may be used.

#### Stage Selection / Level Map

- Pressing **Play** on the main menu opens a Stage Selection / Level Map screen.
- The screen contains:
  - The playable stages as cards. Selecting one enables a **Play** button; pressing it starts the stage. The prototype has two stages. Nothing is selected when the player arrives from a run or the Main Menu; returning from Upgrades keeps the selection.
  - **Stage 2 is the hard stage** (the user's idea; phase 5d): the same schedule and map as Stage 1, but every enemy and boss is stronger from the first second (health ×2.75, damage ×3 over the default tables, [Open]); Stage 1's enemies hit less hard than the defaults until 8:00 (×0.7 at the start). A fully upgraded warrior should find it as hard as Stage 1 without upgrades, "possible, but very hard"; without upgrades the player dies early. Its card is red and says "Hard". It is not locked.
  - The stage's best result: the longest time survived until the first victory, then "Cleared" and the fastest victory. Beating it shows "New best!" on the Results screen.
  - The Gold balance.
  - Access to the **Upgrades** screen, and a disabled "Shop – Soon" button.
  - Navigation back to the Main Menu.
- A button whose screen does not exist yet is shown disabled.
- The screen structure should be suitable for adding more stages later.
- Do not implement further stages, stage unlock/progression systems, or a complex world map.

#### Navigation rules

- Main Menu → Play → Stage Selection.
- Stage Selection → Upgrades; returning from Upgrades leads back to Stage Selection.
- Run end (victory or defeat) → Results → Continue → Stage Selection.
- Settings opens from the Main Menu or the pause menu and returns to the screen it was opened from.

#### Back action

- Main Menu → the application goes to the background.
- Stage Selection → Main Menu.
- Upgrades → Stage Selection.
- Settings → the screen from which Settings was opened.
- Pause menu → resumes gameplay.
- Level-up selection → no effect. The back action must not close, dismiss, skip, or cancel the level-up interface; the player cannot resume gameplay without selecting an option.
- Active gameplay without the pause menu open → opens the pause menu.
- Results → Continue (returns to Stage Selection).
- Abandon Run confirmation dialog → cancels the dialog and returns to the pause menu. Any future confirmation dialog follows the same rule.

### 5.13 Permanent upgrades and Gold

**Status:** [Agreed] unless marked

This is a limited set of permanent upgrades, not the complete commercial game's final economy.

#### Permanent upgrades

- The **Upgrades screen** is opened from the Stage Selection screen (Section 5.12). The player spends Gold there on permanent upgrades that apply to every later run. (It was called the shop until 2026-12-14; the Shop is now a separate, later screen, see below.)
- It displays the player's Gold balance. Each upgrade displays its level, its next effect and its price.
- Purchases work, insufficient Gold is handled, and purchases are saved locally. Upgrades and Gold persist across runs and application restarts.
- **The feeling it is for** (user, 2026-12-14): "I could not pass this part, so I made my character stronger, and now I can." Growing stronger should be felt from one run to the next.
- **Three groups** (decided 2026-12-14):

  | Group | Applies to | In the prototype |
  |---|---|---|
  | **General:** staying alive and collecting | Every character | Maximum health, health regeneration, defence, XP pickup radius |
  | **Character:** how the character hits | That character | Warrior: damage, hit area, haste |
  | **Skill:** one skill's own upgrade track | Every character that can use the skill | Sword Swing, Fireball, Icicle Shard, Gale Blade, Tremor, Orbiting Blades |

- **Every upgrade has five levels, and each level has its own effect and price.** The levels of one upgrade do not all give the same thing. Examples from the user: defence +10, +20, +20, +30, then +10%; Fireball damage, burn chance, damage, burn damage, then blast area. This makes the next level, and using the skill, more attractive.
- A skill upgrade does not give the skill; it must still be found in the run. It also applies to the skill's evolved form.
- **Left out of the prototype:**
  - Critical hits: the game has none, and without damage numbers or hit effects the player would not notice them. They come with that feedback.
  - Movement speed: Runners are tuned to the speed of a player with full Swiftness, and a permanent bonus would break that.
- **How long the first victory takes:** in the prototype, an average player should win in their first to third run. In the full game each stage is harder than the one before, the upgrades make a hard stage passable, and four to six runs is the target.
- No refund/respec functionality is required in the prototype.
- No real-money purchases, advertisements, monetization SDKs, gacha, randomized loot, subscriptions, or complex commerce mechanics.
- A development-only debug utility may set or override the Gold balance to test purchases. (details under Gold sources).
- **Prototype upgrades** of the general and warrior groups (decided 2026-12-14 in phase 5b; prototype values). Each level costs 50, 100, 175, 275 and 400 Gold:

  | | Level 1 | Level 2 | Level 3 | Level 4 | Level 5 |
  |---|---|---|---|---|---|
  | **Max Health** (100) | +10 | +15 | Health pickups restore 20% instead of 15% | +25 | +10% |
  | **Health Regen** (0.5/s) | +0.25/s | +0.25/s | Doubled below 30% health | +0.5/s | +25% |
  | **Armor** (0 defence) | +5 | +10 | +10 | +15 | +10% |
  | **Pickup Range** (1.5) | +10% | +10% | +5% XP | +10% | +10% XP |
  | **Damage** | +3% | +3% | +15% against bosses and elites | +6% | +8% |
  | **Area** | +2% | +3% | +3% | +3% | +4% |
  | **Attack Speed** (shorter cooldowns) | 1% | 2% | 2% | 2% | 3% |

- **Skill upgrades** (decided 2026-12-14 in phase 5d; prototype values). Each level costs 50, 100, 175, 275 and 600 Gold; the fifth costs more because it changes how the skill works:

  | | Level 1 | Level 2 | Level 3 | Level 4 | Level 5 |
  |---|---|---|---|---|---|
  | **Sword Swing** | +8% damage | +20° swing angle | 6% shorter cooldown | +10% damage | Every 4th swing is a full circle |
  | **Fireball** | +10% damage | +10% burn chance | +10% damage | +30% burn damage | +0.4 blast radius: it explodes from skill level 1 on, and wider from level 3 |
  | **Icicle Shard** | +10% damage | Slow lasts 0.5 s longer | 10% shorter cooldown | +10% slow | +2 shards, at every skill level |
  | **Gale Blade** | +10% damage | Pierces 2 more enemies | +20% range | +10% damage | Boomerang: the blade follows the player back, faster, narrowing to its first size, and hits again for half the damage |
  | **Tremor** | +10% damage | +8% area | +12% damage | +10% area | Aftershock: 0.4 s later a pulse that reaches 1.5 units farther, with half the damage and no stun |
  | **Orbiting Blades** | +10% damage | Hits the same enemy 15% sooner again | 12% larger blades | +12% damage | Thrown blades: every 3 s, but only while the blades are active, a copy of each blade flies 6 units straight outward and hits up to 3 enemies for the blade's damage, while the blades keep orbiting (Blade Halo: the outer ring throws) |

  - **Ice pits** (the user's idea; part of Frost Storm since 2026-12-16, the fifth level of the upgrade before): one shard of every volley leaves a pit of radius 1 for 2.5 s where it hits, so about three are open at once. It slows every enemy in it as much as the shard does (bosses half) and deals no damage. A hit inside a pit renews it; at most 12 exist.
  - The evolved form keeps the upgrade: Twin Slash, Tempest and Blade Halo have the same specials; Frost Storm fires 8 shards.
- All 13 upgrades together cost 14,200 Gold, about 8 to 11 won runs.
- **Permanent and in-run bonuses multiply** (the user's decision, after a comparison of similar games): `(base + flat) × (1 + skill %) × (1 + permanent %) × (1 + passives %)`. Bonuses within one group add. Permanent percentages stay below those of the passives, for example damage 20% against Might's 50%.
- Upgrades apply from the next run on. There is no purchase confirmation: selecting an upgrade and buying it are two separate taps.
- The screen shows all five levels of the selected upgrade. A dot on the Upgrades button shows that something can be bought.

#### Shop

- The Shop for rewarded advertisements, and possibly purchases, belongs to the full game (Game Design Overview, Section 9). The prototype shows only a disabled "Shop – Soon" button on Stage Selection and contains no advertisement or purchase code.

#### Gold sources

1. **Initial wallet balance:** the player starts with a small amount of persistent Gold so the first upgrade can be bought at once. It is granted when a fresh local player save is initialized. Resetting the local save creates a fresh save, so the normal initial balance is granted again.
2. **Level-up fallback:** the Gold option in the Heal/Gold fallback (Section 5.5).
3. **Enemy kills:** enemies can award Gold when killed. Rewards are configurable per enemy, with probabilities and amounts that may vary according to enemy identity/type and strength or encounter role. Gold is awarded directly to run Gold when the enemy dies; it does not create a physical pickup, coin object, floating text, or additional ground object. Once the stage boss has spawned, ordinary enemies no longer award Gold; mini-bosses and the stage boss still do. This prevents unlimited Gold farming while the stage boss is kept alive. The Gold fallback still grants Gold on later level-ups; this is accepted because rising XP requirements make it slow, and a long farming session is checked during balancing.
4. **Victory reward:** successfully completing the stage grants an additional completion reward.

- A development-only debug utility may set or override the Gold balance to test purchases. It is not a second player-facing Gold source, is separate from the player-facing initial wallet balance, and is not part of the eventual commercial build. There is no second currency or separate player economy.
- The victory reward belongs to the stage: 100 Gold for Stage 1 and 300 for Stage 2, prototype values like the prices. The stage boss gives another 200 and each mini-boss 100.
- The initial wallet balance is 100 Gold, enough for two first levels.
- **[Open]** The final initial wallet amount, fallback Gold amount, final victory reward amount, and the enemy-kill reward model, probabilities, and enemy-specific values.

#### Gold presentation during a run

- Do not create physical Gold pickup objects, coin drops, or additional ground pickups. XP pickups already exist, and another pickup type would add visual clutter.
- Display the current run Gold total in a compact counter at the top of the gameplay HUD.
- Update the counter immediately whenever the player earns Gold.
- Communicate enemy-kill rewards only through this counter update. Do not add floating Gold text, individual coin objects, or unnecessary reward animations.
- Keep the HUD clean and readable during crowded encounters.

#### Run Gold settlement

- Gold earned during a run is tracked separately as run Gold.
- When the run ends, the accumulated run Gold is added to the persistent wallet. This applies to victory, defeat, and confirmed Abandon Run.
- On defeat or abandonment, the player receives only the run Gold accumulated up to that point.
- On victory, the player receives the accumulated run Gold plus the separate stage completion reward.
- Abandon Run follows the same settlement rules as defeat and does not grant the victory reward.

### 5.14 Local persistence

**Status:** [Agreed]

The prototype is a single-player offline project with local persistence only.

Persist the minimum necessary player data locally:

- Settings: language and volume values.
- The Gold balance.
- Purchased upgrades and their levels.
- The best result of each stage.

Boundaries:

- No backend, remote database, accounts, cloud saves, cloud synchronization, online services, or server credentials. Do not introduce a backend or database to support the prototype.
- A person who clones the public repository and builds the project runs an independent local instance. It does not connect to or modify any private project database or service.
- A development-only save reset/debug utility may exist for development and testing. It must not be exposed as a normal player feature. Resetting the local save creates a fresh save, which grants the normal initial wallet balance again.

### 5.15 Gameplay HUD and player feedback

**Status:** [Agreed] unless marked

- The gameplay HUD shows the health bar, the player level and XP bar, the run Gold counter (Section 5.13), the run timer, the icons of owned active skills and passives with their levels (1–5) and an evolved-form marker, and the pause button.
- Each living mini-boss and stage boss carries a health bar above its head. Off-screen bosses are shown by arrows at the screen edge (Section 5.1): orange for a mini-boss, red and larger for the stage boss.
- No cooldown indicators on skill icons, kill counter, or minimap.
- The top row holds the pause button (left), the run timer (centred) and the Run Gold counter (right). The XP bar sits below it with the level number at its right end, and under the bar's left end are four active and four passive slots with level pips. The player's health bar sits above the character's head.
- The run timer counts down to the stage boss (15:00 in the prototype stage; set per stage). At 00:00 the stage boss spawns and the timer stays red at 00:00.
- **Damage feedback** stays readable without making the game hard to play when many enemies hit in quick succession:
  - a brief, subtle tint on the player character only, with no full-screen flash;
  - rate-limited to at most about once every 0.3 seconds, which stays within the accessibility guideline of no more than three flashes per second;
  - no screen shake for ordinary hits; boss hits may use stronger feedback;
  - below about 30% health, a static, non-pulsing red tint at the screen edges.
- **Safe area:** the game world fills the whole screen. The HUD and every touch control stay inside the device-reported safe area plus a small extra margin, following the platform standard rather than a margin tuned for one phone. Touch targets are comfortably large, and the layout follows safe-area changes such as rotation. The layout is verified against a range of device profiles, not only the test phone.
- Touching a HUD control, such as the pause button, never starts the joystick.
- **[Open]** The exact HUD layout in each orientation.

## 6. Optional and deferred items

### 6.1 Optional items

These items may be added if they prove useful. They are not required for prototype completion.

- A Credits screen. It is not a required prototype feature; if it is added later, Settings is the default place to access it.
- A development-only save reset/debug utility, including setting or overriding the Gold balance for testing, not exposed as a normal player feature.
- Showing debug UI in the published Tester build. Omit it if it harms presentation.
- Targeting patterns beyond the small representative set required in Section 5.2.
- Settings beyond the basic set in Section 5.11, such as the visual readability options mentioned in the Game Design Overview. **[Open]** Which, if any.

### 6.2 Deferred features (out of scope for the prototype)

**Status:** [Deferred]

- Full character roster or character selection.
- Full skill, passive, or evolution catalogue beyond the limited prototype pool.
- Full bestiary and all milestone rewards.
- Full achievement catalogue or Google Play Games integration.
- The complete set of upgrades and the final meta-progression economy. The limited upgrades in Section 5.13 are required, not deferred.
- The Shop for advertisements and purchases.
- Upgrade refund/respec functionality.
- Critical hits and a permanent movement speed upgrade.
- Any fallback economy beyond the simple Heal/Gold level-up fallback.
- Daily rewards and ad-reward economy.
- Rewarded-ad SDK, forced ads, banners, ad-based rerolls, real-money purchases, or any monetization SDK.
- Supporter pack / ad-removal purchase.
- Cosmetic IAP.
- More than the two stages of decision 65, stage unlock/progression systems, a complex world map, multiple finished biomes, or a full campaign.
- Shorter or alternative stage lengths, and interactive XP objectives such as cult altars.
- Full story presentation, cutscenes, branching dialogue, or extensive lore.
- More than the six ordinary enemy types, one mini-boss archetype, and one stage boss required for the prototype slice.
- Dash, active dodge, multiplayer, online systems, backend, remote database, accounts, leaderboards, cloud saves, or cloud synchronization.
- Restoring a run after Android terminates the app process.
- Languages beyond Turkish and English, elaborate localization frameworks, or external translation services.
- Store publication of the prototype build.
- Windows/Steam release work, Steamworks integration, or Steam achievements.
- 2.5D/3D conversion.
- Third-party art/audio packs unless separately reviewed for license and public-repository redistribution terms.

These items may be revisited after the prototype demonstrates that the core loop works.

## 7. Quality bar for the prototype

**Status:** [Agreed] unless marked

Even with placeholder art, the prototype should demonstrate the intended quality priorities:

- Movement responds reliably to touch input.
- UI, including menus, upgrades, and settings, responds immediately and does not visibly hitch during common interactions.
- Attacks provide clear and satisfying feedback.
- Player attacks and enemy threats are visually distinguishable.
- Enemy attack cues are readable.
- The player remains visible during crowded encounters.
- The gameplay HUD, including the run Gold counter, stays clean and readable during crowded encounters.
- Audio does not overwhelm the player with excessive simultaneous sounds.
- Player-facing UI text displays correctly in both Turkish and English.
- Saved settings, Gold, upgrades, and stage results load reliably after restarting the application.
- Enemy count and effects do not cause unacceptable performance drops on the target test phone.
- The target test phone is the Redmi Note 8 Pro.
- **[Agreed]** Target: 60 fps in landscape, never below 50 in the densest moments, with up to 150 ordinary enemies alive (decision 72).
- App backgrounding pauses the game. The prototype supports resuming the run if the app remains in memory. Restoring a run after Android terminates the process is not required.

The prototype should use generic placeholders clear enough to judge gameplay readability, not final commercial character names or artwork.

## 8. Prototype test questions

The prototype is successful when it gives us evidence to answer these questions:

### Controls and orientation

- Does portrait or landscape feel better on a real phone?
- Is the joystick comfortable for the intended session length?
- Does the camera show enough space to react to enemies?
- Do off-screen spawn points work consistently in both orientations?
- Does keeping the short camera side consistent in world units produce a fair comparison?
- Does the later possibility of a Windows port materially change the preferred orientation?

### Combat feel

- Is movement alone sufficient to make survival engaging without a dash?
- Does per-enemy contact-damage cooldown feel fair without global invulnerability?
- Does baseline health regeneration plus health pickups provide enough recovery?
- Does armour/defence have a noticeable but not trivializing effect on incoming damage?
- Is damage feedback readable without becoming distracting when many enemies hit in quick succession?
- Do obstacles create interesting positioning decisions without enemies looking stuck?
- Do the different skill targeting patterns feel distinct?
- Are the four elemental skills and the two non-elemental skills visually and functionally distinguishable?
- Are attack effects satisfying without hiding threats?

### Progression

- Are three level-up choices understandable and meaningful?
- Does the player feel stronger during the stage?
- Can the player build a meaningful loadout from five additional skills and six passives while respecting the four-slot capacities?
- Does requiring the designated passive at any level create a reasonable evolution opportunity?
- Does selecting an evolved form from the level-up choices feel understandable and rewarding?
- Does a baseline build normally reach approximately Level 40 by the end of the reference stage?
- Does a build that invests in XP pickup radius or other relevant bonuses normally reach approximately Level 45, and does that faster progression feel rewarding?
- Are level-up options still valid when skill/passive slots are full or some items are maxed?
- Once normal choices are exhausted, do the Heal/Gold fallback level-ups remain understandable and worthwhile?

### Meta progression, upgrades, and Gold

- Is the Upgrades screen understandable: balance, prices, upgrade states, and insufficient-Gold feedback?
- Do purchased permanent upgrades produce a noticeable but not trivializing effect on subsequent runs?
- Do the four Gold sources together make upgrades meaningful without making purchases trivial?
- Is the run Gold counter noticeable when Gold is earned without cluttering the HUD?
- Are the settlement rules (keep accumulated run Gold on defeat/abandonment; add the completion reward on victory) understandable to players?

### Pacing and difficulty

- Does the 15-minute reference stage maintain interest?
- Are the 5- and 10-minute mini-boss encounters meaningful pacing points?
- Does the numerically strengthened second mini-boss feel like meaningful escalation without new attack patterns?
- Does the final boss feel like a culmination rather than an arbitrary health wall?
- Does the stage remain manageable if a mini-boss is not defeated before the next scheduled boss appears?
- Is XP acquisition sufficient to create a satisfying build by the end?

### Menus, settings, and presentation

- Is navigation between the Main Menu, Stage Selection, Upgrades, and the start of a run clear and quick?
- Does the back action behave as players expect on each screen?
- Does the Abandon Run confirmation prevent accidental abandonment without being cumbersome?
- Does UI text fit its layouts in both Turkish and English?
- Do the volume controls produce a clearly audible effect without excessive simultaneous sounds?

### Performance and readability

- Does performance remain stable as enemy count increases?
- Are player effects, enemy effects, projectiles, and pickups distinguishable?
- Can the game be understood during the busiest encounters?

## 9. Prototype completion criteria

The prototype can be considered complete when:

**Front end and navigation**

1. The main menu shows Play and Settings (with an optional title/logo).
2. Play opens the Stage Selection / Level Map screen, which offers the stages, access to Upgrades, and navigation back to the Main Menu; selecting a stage enables a Play button that starts the run.
3. The player can play the reference stage and reach either victory or defeat, followed by the Results screen; continuing from Results returns to Stage Selection.
4. The agreed back-action rules work: Main Menu → background, Stage Selection → Main Menu, Upgrades → Stage Selection, Settings → originating screen, pause menu → resume, gameplay → pause menu, Results → Continue, Abandon Run confirmation → cancel, and the level-up interface cannot be dismissed.

**Core gameplay**

5. Touch movement works reliably.
6. The built-in basic attack and representative additional skills work automatically.
7. The five additional skills comprise one Fire, one Ice, one Wind, one Earth/Stone, and one non-elemental skill; the basic attack is non-elemental.
8. The six ordinary enemy types are implemented.
9. One mini-boss archetype appears at both scheduled mini-boss encounters, with the second appearance using the same attack patterns and strengthened only numerically.
10. One mandatory stage boss appears around minute 15.
11. Boss spawns continue on schedule even if an earlier boss remains alive; victory requires defeating all spawned bosses.
12. Per-enemy contact range and contact-damage cooldown, baseline health regeneration, health pickups, and armour/defence damage reduction with the agreed formula work.

**In-run progression**

13. XP collection and up-to-three-choice level-ups work; the game is paused while the level-up interface is shown, the selection is mandatory, and gameplay resumes immediately after a choice.
14. The level-up interface always appears when a level-up is earned and presents exactly two choices (Heal and Gold), with no reroll, when no normal progression options remain.
15. The player can fill up to four active skill slots and four passive slots from the prototype pools.
16. Ordinary skill and passive upgrades reach Level 5.
17. The basic attack and three additional skills can each evolve through a selected level-up option when their designated passive is owned at any level.
18. The XP curve has been tested against both the baseline (approximately Level 40) and with-bonuses (approximately Level 45) expectations, and level-ups continue through the Heal/Gold fallback after normal choices are exhausted, without a level cap.

**Pause, settings, audio, and localization**

19. The player can pause manually; the pause menu provides Resume, Settings, and Abandon Run.
20. Abandon Run asks for confirmation and, if confirmed, triggers the normal defeat flow and Results screen without the victory reward.
21. Settings opens from both the main menu and the pause menu and returns to the screen it was opened from.
22. The Master, Music, and Sound Effects volume controls are connected to the audio system.
23. All player-facing prototype UI text is available in Turkish and English; language selection works; until the player chooses, it follows the device: Turkish on a Turkish device, otherwise English.
24. Language and volume settings persist after restarting the application.
25. App backgrounding pauses the game and resuming from memory works.

**Upgrades, Gold, and persistence**

26. Upgrades opens from Stage Selection, displays the Gold balance and each upgrade's level, next effect and price, completes purchases, handles insufficient Gold, and returns to Stage Selection.
27. Purchased upgrades apply to subsequent runs.
28. A fresh local save starts with the initial wallet balance (including after a save reset); enemy kills award Gold directly to run Gold, and the Gold fallback and victory reward grant Gold as designed.
29. The run Gold counter appears at the top of the gameplay HUD and updates immediately when Gold is earned, without physical Gold pickups or floating Gold text.
30. At run end, accumulated run Gold is added to the wallet after victory, defeat, and confirmed abandonment; only victory adds the completion reward.
31. Gold and purchased upgrades persist across runs and application restarts, using local storage only.

**Repository, evaluation, and documentation**

32. Enemy pressure and boss pacing can be tested against the 15-minute reference.
33. Portrait and landscape have both been evaluated and the result documented.
34. The public repository contains the Unity project source and documentation needed to clone and build the project, and contains no prebuilt APK/AAB files, signing keystores, credentials, or other secrets.
35. The project has a clear README, setup instructions, known limitations, and screenshots or gameplay capture. The README states honestly that the project was developed with an AI-assisted workflow (Claude Code), and that the design decisions, review, and device testing are the developer's own. Commits and pull requests carry no AI attribution lines; this single README statement is the disclosure. A developer can clone the public repository and build the project using the documented setup instructions; builds created from different clones use independent local saves. The Tester build is published under GitHub Releases and is not committed to the repository.

**Play area, HUD, and feedback**

36. The stage play area is bounded and contains static obstacles; the player and enemies slide along obstacles, and no enemy spawns outside the play area or inside an obstacle.
37. Distant ordinary enemies are removed without rewards and the population is refilled; distant bosses are moved near the player with their health kept; off-screen bosses have direction indicators.
38. The XP pickup cap merges only distant off-screen pickups and never loses XP.
39. The gameplay HUD shows the agreed elements inside the safe area across a range of device profiles, and damage feedback stays within the rate limit when many enemies hit at once.

Completion of these criteria triggers a review and a separate decision about the full game's scope. It does **not** automatically authorize expanding the prototype or beginning full production.

## 10. Open and deferred decisions (postponed until after prototype review)

- **[Open]** The full game's final orientation (decision 72 settles the prototype).
- **[Open]** Final stage/run length and exact boss timings.
- **[Open]** The specific prototype skill and passive names, effects, and balance.
- **[Open]** Exact skill-specific level-up curves and the evolved forms' balance.
- **[Open]** Exact enemy stats, spawn rates, boss health/damage tuning, second mini-boss numerical adjustments, and health-drop rates.
- **[Open]** Armour/defence values.
- **[Open]** Stage play-area size, distance thresholds for distant enemies and bosses, XP pickup cap, and merge radius.
- **[Open]** Play-area edge visuals, camera behaviour near the edge, and the exact HUD layout in each orientation.
- **[Deferred]** Boss pathfinding (only if obstacles trap a boss in practice) and a magnet item that pulls every XP pickup.
- **[Open]** Exact XP curve, pickup-radius values, and bonus amounts.
- **[Open]** Heal and Gold fallback amounts.
- **[Open]** Initial wallet amount, victory reward amount, and the enemy-kill Gold reward model, probabilities, and enemy-specific values.
- **[Open]** The final prices and values of the upgrades, and the strength of Stage 2.
- **[Open]** The full game's sounds and music.
- **[Open]** Final game title/logo.
- **[Deferred]** Full character roster and character-specific basic attacks.
- **[Deferred]** Knockback, and skills that increase knockback distance.
- **[Deferred]** Full skill, passive, and evolution catalogue.
- **[Deferred]** Full bestiary milestone rewards and global permanent-bonus caps.
- **[Deferred]** Full achievement catalogue and platform achievement selection.
- **[Deferred]** Complete set of upgrades, the Shop, and the final meta-progression economy.
- **[Deferred]** Daily free/rewarded gold amounts and advertising limits.
- **[Deferred]** Ad-based rerolls, revives, and their limits.
- **[Deferred]** Supporter-pack price and benefits.
- **[Deferred]** Store release schedule and commercial content scope.
- **[Open]** Whether builds carry between stages in a future campaign.
- **[Deferred]** Windows/Steam port scope.
- **[Deferred]** Final art style and how the art is made: full game (decision 71). First ideas are in the Game Design Overview, Section 4.

## 11. Agreed decisions and Working Proposals

### Agreed decisions

1. **Prototype intent:** a polished, playable portfolio project demonstrating a complete but deliberately limited game experience, including functional menus, settings, and permanent progression.
2. **Orientation:** landscape is the primary design orientation; portrait remains supported and playable; no orientation lock or orientation-specific gameplay rules; the final choice is revisited once the HUD and gameplay UI exist.
3. **Stage/run terminology:** a stage is the map/story encounter; a run is one play attempt through that stage.
4. **Loadout:** one built-in Level 1 basic attack plus up to three acquired skills, for four active skill slots in total.
5. **Passive capacity:** four passive slots.
6. **Prototype offer pools:** five additional skills and six passives.
7. **Element distribution:** one Fire, one Ice, one Wind, and one Earth/Stone acquired skill plus one non-elemental acquired skill; the basic attack is also non-elemental (four elemental and two non-elemental active skills); no elemental resistance or reaction system in the prototype.
8. **Skill/passive levels:** all prototype skills and passives have five ordinary levels.
9. **Evolution:** each active skill can have only one designated passive. Level 5 plus the designated passive at any level makes the evolved form a level-up choice. Selecting that choice transforms the skill in the same slot; evolution is not automatic. Specific pairs remain open.
10. **Prototype evolution content:** four paths — the built-in basic attack and three acquired skills (decisions 56 and 70).
11. **Level-up:** the level-up interface always appears when earned, keeps the game paused, and cannot be dismissed by the back action; up to three valid choices; one free reroll per run; no ad integration.
12. **Level-up fallback:** when no normal progression options remain, the same level-up interface offers exactly two choices, Heal or Gold, with no reroll; a simple safety mechanism, not a separate progression system; reaching it is intentional, and every later level-up offers Heal or Gold; amounts remain open.
13. **XP expectations:** approximately Level 40 at the end of the 15-minute stage without XP-related upgrades or meaningful pickup-radius bonuses, and approximately Level 45 with such bonuses; balancing expectations, not caps; no hard level cap or limit on total level-ups.
14. **Skill persistence within a run:** selected skills/passives cannot be removed or replaced during the run.
15. **Slot-full behaviour:** once skill/passive slots are full, unowned skills/passives stop appearing; eligible upgrades and evolutions remain available.
16. **Enemy content:** six ordinary enemy types (the four required samples, the Runner and the Exploder), one mini-boss archetype reused twice, and one stage boss.
17. **Mini-boss strengthening:** the second appearance keeps the same archetype and attack patterns and is strengthened only numerically (health, damage, and attack frequency if needed); no new patterns or mechanics.
18. **Boss schedule and victory:** mini-boss appearances around minutes 5 and 10; stage boss around minute 15; timer and spawning continue; no automatic victory or failure at 15:00; victory requires defeating all spawned bosses; player death or confirmed abandonment is defeat.
19. **Contact damage:** each enemy has its own contact-damage cooldown; no global post-hit invulnerability.
20. **Healing:** baseline passive health regeneration plus health pickups; exact values remain open.
21. **Defence:** generic armour/defence is required and reduces incoming damage by DamageTaken = BaseDamage × 100 / (100 + Defence); Defence never goes below zero; health has fractional precision and is displayed rounded; values remain open; no elemental resistance.
22. **XP pickup radius:** a base pickup radius exists, and at least one passive increases it through its levels.
23. **Play area:** each stage has its own bounded play area (crossing it takes roughly 40–120 seconds), supporting the premise of travelling through the regions of the world; small static obstacles that the player and enemies slide along; no enemy pathfinding; projectiles pass over obstacles.
24. **Main menu:** Play and Settings only; a title/logo may be displayed; no How to Play screen; no Exit button required.
25. **Stage selection:** Play opens Stage Selection with the single stage, access to Upgrades, and navigation back to the Main Menu; selecting a stage enables Play; structure allows more stages later without implementing them. *(Two stages since decision 65.)*
26. **Navigation:** Upgrades returns to Stage Selection; Results continue to Stage Selection; Settings returns to the originating screen.
27. **Back action:** Main Menu → background; Stage Selection → Main Menu; Upgrades → Stage Selection; Settings → originating screen; pause menu → resume; gameplay → pause menu; Results → Continue; confirmation dialogs → cancel; level-up interface cannot be dismissed.
28. **Pause menu:** manual pause with Resume, Settings, and Abandon Run; Restart Run is not required; automatic pause on backgrounding remains.
29. **Abandon Run:** requires confirmation, then triggers the normal defeat flow and Results screen, with defeat settlement and no victory reward.
30. **Settings:** master, music, and sound effects volume plus language selection; accessible from the main menu and pause menu; no complex settings framework.
31. **Audio:** basic audio infrastructure with functional volume controls; no automatic sounds on every combat event; final assets and event mapping remain open.
32. **Localization:** Turkish and English for all player-facing prototype UI text; until the player chooses, Turkish on a Turkish device, otherwise English; simple, maintainable approach.
33. **Permanent upgrades** (called the shop until decision 62): a limited set of permanent upgrades, opened from Stage Selection, bought with Gold and applied to subsequent runs; balance, price, and state display; working purchases and insufficient-Gold handling; no refund/respec; no real money, ads, monetization SDKs, gacha, randomized loot, subscriptions, or complex commerce; products and values remain open.
34. **Gold sources:** initial wallet balance (granted when a fresh local save is initialized, including after a reset), level-up fallback, enemy kills (configurable per enemy, awarded directly to run Gold), and the victory reward; any debug Gold override is development-only and not a player-facing source; amounts and reward models remain open.
35. **Gold presentation:** no physical Gold pickups, coin drops, floating Gold text, or reward animations; a compact run Gold counter at the top of the HUD updates immediately.
36. **Gold settlement:** run Gold is tracked separately and added to the wallet at run end after victory, defeat, or confirmed abandonment; defeat and abandonment keep only accumulated run Gold; victory adds the completion reward.
37. **Local persistence:** settings, Gold, purchased upgrades, and the best result of each stage are saved locally; no backend, remote database, accounts, cloud saves, online services, or server credentials; cloned builds run independent local instances; any save reset utility is development-only.
38. **Repository and distribution:** source and documentation go to a public repository without prebuilt builds or secrets; the playable build is shared privately for playtesting and is not publicly distributed; test configuration, tools, and data are not part of the eventual commercial build, which will be a separate, clean project. *(The private sharing is replaced by decision 73.)*
39. **Assets:** use self-created placeholder art and generic names, and self-created or appropriately licensed audio if needed; do not include external asset packs or the friend's contributed content in the public prototype without separately approved permissions and redistribution rights.
40. **Distant entities:** distant off-screen ordinary enemies are removed without rewards and the population is refilled from the current spawn schedule; distant off-screen bosses are moved near the player, keeping their health and state; off-screen bosses have edge-of-screen direction indicators.
41. **Contact range:** each enemy type has a contact range longer than its stopping distance, so enemies that reach the player deal contact damage; every touching enemy may hit, and being surrounded is balanced through contact damage values, not an attacker limit.
42. **XP pickup cap:** a high soft cap; above it, only distant off-screen pickups merge locally into higher-tier pickups; XP is never deleted.
43. **Healing at full health:** excess healing is wasted; health pickups are collected and Heal can be chosen at full health.
44. **Gold after the stage boss spawns:** ordinary enemies no longer award Gold; mini-bosses and the stage boss still do; the Gold fallback keeps working and its slowing gain is checked during balancing.
45. **Same-moment precedence:** a run end takes precedence over a level-up earned at the same moment.
46. **Gameplay HUD and feedback:** the agreed HUD contents (Section 5.15); rate-limited, player-only damage feedback; a static low-health edge tint; HUD and touch controls inside the device-reported safe area plus a margin.
47. **Controls:** automatic attacks only; the joystick is the only direct gameplay control, usable with either hand from the full-width lower safe area, invisible while idle; its device-accepted feel is preserved.
48. **Test device:** Redmi Note 8 Pro.
49. **Prototype character:** a warrior whose basic attack is a melee arc in the facing direction that hits every enemy inside it; no knockback in the prototype (knockback and knockback-increasing skills are possible later).
50. **HUD placement:** the player's health bar above the character's head; the XP bar along the top of the screen with the level at its right end; the run timer centred below it; the pause button at the top left.
51. **Run timer and focus loss:** the timer counts down to the stage boss and stays red at 00:00 when the boss spawns; boss time is per stage (prototype 15:00); XP keeps flowing after 00:00. Losing focus pauses the game like entering the background.
52. **Play area and layout:** the prototype stage's play area is 300 × 300 world units (about 60 s to cross); each stage has one fixed obstacle layout, the same every run, generated in the Editor and editable by hand.
53. **Level-up flow (phase 3a):**
    - Cards side by side in landscape and stacked in portrait, each with up to five stat lines.
    - The reroll redraws at random with no guarantee, and is unavailable with three or fewer candidates.
    - No card that could not be taken is ever shown.
    - Starting values, all [Open]:
      - basic attack levels 10/1.2 s/1.6/120°, 13/…, 15/…/150°, 15/1.0 s/…, 20/1.0 s/2.0/150°;
      - temporary passives Vitality +20%, Swiftness +8%, Might +10% and Magnet +10% per level;
      - Heal 20% of maximum health; Gold 25.
54. **Acquired skills (phase 3b):**
    - Effects belong to skills, not elements: Fireball burns, Icicle Shard slows, Tremor stuns, Gale Blade pierces; Orbiting Blades has no status.
    - Burns refresh and never stack; the strongest slow applies; a stunned enemy neither moves nor deals contact damage.
    - Fireball's explosion (from level 3 since phase 7a) hits other enemies near the impact for half damage, and each rolls the burn chance on its own.
    - Passives: Might, Haste, Expanse, Swiftness, Vitality (now +15% per level) and Magnet. All values [Open].
55. **Acquired skills, part 2 (phase 3b-2):**
    - Orbiting Blades run an on/off cycle that grows with the levels (the durations are in Section 5.6) and are always active at level 5.
    - Haste shortens every skill's cooldown, the basic attack included; Expanse grows hit areas only, never targeting or shot ranges.
    - Every skill and passive has a placeholder icon on the level-up cards and in the HUD slots.
    - A developer "Spawn Tank" button (10× health) makes burn, explosions and stun visible.
56. **Evolutions (phase 3c):** three paths: Sword Swing + Might → Twin Slash, Gale Blade + Swiftness → Tempest, Orbiting Blades + Expanse → Blade Halo. An eligible evolution is an ordinary candidate with equal chance; an evolved skill is Level 6 and takes no further upgrades; one passive per skill. The whole evolution card turns gold, and an evolved skill's HUD pips turn gold.
57. **Spawning and kill rewards (phase 4a):** the pressure model in Section 5.8 (minute table, swarms that ignore the cap, breathers, per-minute strength tables); each enemy type has a Gold chance and amount (Chaser 10% × 1) and a health-drop chance (Chaser 1%); off-screen ordinary enemies are removed without rewards (since decision 64, 2 units outside the screen). All values [Open].
58. **Enemy variety (phase 4b):** Runner, Heavy, Ranged and Charger join the Chaser (Section 5.7), with the enemy mix and swarm assignment in Section 5.8.
59. **Mini-boss (phase 4c-1):** phase 4c is split: 4c-1 is the mini-boss and everything every boss needs; 4c-2 is the stage boss, elites as bodyguards, the exploder and victory. The boss rules and the mini-boss are in Section 5.7; the breather now follows a boss kill instead of the clock; area hits reach the enemy's edge.
60. **Stage boss, elites, exploder and victory (phase 4c-2):** the fire boss in its ring at 15:00, its thinned crowd and waves, elite escorts at 10:00 and 15:00, the exploder in the normal run, and the victory moment (Sections 5.7 and 5.8). Bosses are built from a list of attack assets, because many more are planned after the prototype.

61. **Run end (phase 4d):** the Results screen (Section 5.9), Abandon Run with a confirmation (Section 5.10) and a placeholder victory reward of 100 Gold. The wallet and the local save move from phase 4 to phase 5, next to the shop.

62. **Phase 5 split and permanent upgrades (2026-12-14):** 5a brings the menus, the wallet, the local save and stage results; 5b the Upgrades screen with the general and warrior groups; 5c the skill upgrades and the price and difficulty tuning (Sections 5.12 to 5.14). What the documents called the shop is now Upgrades; the Shop is a later screen for advertisements. An average player should win the prototype in their first to third run.

63. **Upgrades screen (phase 5b):** seven permanent upgrades with five different levels each (Section 5.13); permanent and in-run bonuses multiply; a dot on the Upgrades button shows that something can be bought.

64. **Pacing (phase 5c):** chargers limited to 6% of the target, enemies removed and refilled close to the screen, a calm with all XP collected before the stage boss, at most one health pickup from ordinary enemies every 30 s, a steeper XP curve and a slightly more dangerous crowd in the second half (Sections 5.4 and 5.8).

65. **Skill upgrades and the hard stage (phase 5d):** one upgrade per skill with five levels, the fifth with a new behaviour and a price of 600 Gold (Section 5.13); Stage 2 becomes the hard stage with a red card and a victory reward of 300 Gold (Section 5.12).

66. **Settings and Turkish (phase 6a, 2026-12-15):** phase 6 is split: 6a the Settings screen with the language and all Turkish texts, 6b audio with the three volume controls. A choice applies at once, also during a run. Numbers follow Turkish rules (%10, 0,5 sn) and skill names are translated; the game's name is not.

67. **Audio (phase 6b, 2026-12-15):** three pieces of music and a small set of limited sounds (Section 5.11), chosen by the user; three volume sliders. Sounds are CC0; the fight music is the user's own song and not free to reuse.

68. **Statistics and boss rewards (phase 7a, 2026-12-15):** phase 7 is split into 7a balancing, 7b art and 7c performance. The Results screen gets a Statistics button: each skill's share of the damage and its damage per second since it was taken. A mini-boss gives one level and 100 Gold, the final boss 200.

69. **First balancing (phase 7a, 2026-12-16):** skill damage from the statistics of the user's runs (table in the Game Design Overview's Element system); every skill should carry the early game. Fireballs that can explode do so at the end of their range. The final boss's ring shrinks at half health, its flame wave comes twice, and the ring's crowd is 25. Stage 2 stays as it is until the skills are judged.

70. **Evolution pairs (phase 7a, 2026-12-16):** all six skills are paired with the six passives for good: Sword Swing + Might, Gale Blade + Swiftness, Orbiting Blades + Expanse, Icicle Shard + Magnet, Fireball + Haste, Tremor + Vitality. Icicle Shard evolves into Frost Storm in the prototype, the fourth path; Fireball's and Tremor's evolved forms belong to the full game.

71. **The prototype keeps its placeholder visuals (2026-12-16):** the art pass (7b) is deferred to the full game, where the style can be chosen for all characters, bosses and stages together. The prototype is playable and readable without it. Phase 7 goes on with 7c, performance; phase 8 presents the placeholders as deliberate.

72. **Performance and orientation (phase 7c, 2026-12-16):** the target is 60 fps in landscape on the Redmi Note 8 Pro, never below 50 in the densest moments, with up to 150 ordinary enemies alive. A measured 20-minute session held 60 throughout; portrait holds 60 as well since Optimized Frame Pacing and HDR are off. The user plays in landscape and finds it more enjoyable, so design and measurements follow landscape; portrait stays supported and shows that the layout fits both. Results and method: `TECHNICAL_DESIGN.md`, Section 13.

73. **Portfolio packaging (phase 8, 2026-12-16):** the repository is meant to show code structure and working process. The code is MIT licensed, without the user's song. The Tester build is published under GitHub Releases; this replaces the private sharing of decision 38. The font is Aileron (CC0), so the game needs no licence page.

### Working Proposals to validate through playtesting or review

1. The 15-minute standard stage and 5/10/15-minute boss schedule produce satisfying pacing.
2. Keeping the short camera side consistent in world units is a fair way to compare orientations.
3. The selected target-selection patterns provide enough variety for the prototype.
4. Health regeneration and health-pickup frequency create fair survival pressure.
5. The baseline expectation of approximately Level 40 leaves enough room for meaningful build choices throughout the stage.
6. The Results screen (Section 5.9) makes the player want another run.

---

## Change-control reminder

This document is a design/scope record only. It does not authorize creating the Unity project, creating the technical design document, changing production systems, publishing builds, or performing Git operations. Any future implementation plan and any commit, push, PR merge, or production change must follow the user's explicit approval process.
