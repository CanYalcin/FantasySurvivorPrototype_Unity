# Fantasy Survivor-like — Game Design Overview

**Document status:** Pre-production working document  
**Version:** 0.30  
**Last updated:** 2026-12-16  
**Project phase:** Prototype implementation in progress (see `TECHNICAL_DESIGN.md`)

> This document records the current direction for the eventual full game. It is not a final production specification.
>
> Every decision carries one of four labels: **[Agreed]**, **[Working Proposal]**, **[Open]**, or **[Deferred]** (defined in the Decision status convention at the end of this document). A section's **Status** line applies to everything in that section unless an individual item carries its own label. Unresolved numerical values are always **[Open]**.

---

## 1. High-level concept

**Status:** [Agreed]

A **2D top-down fantasy survivor-like / bullet-heaven game**, designed for Android first, with a possible Windows/Steam release later.

The player controls a character in an arena, moves to avoid threats, collects experience, and gains new skills or improves existing ones. Attacks are primarily automatic; the player's main moment-to-moment responsibilities are positioning and choosing how to develop the character during a stage.

The game's identity should come from:

- Responsive, reliable controls and UI.
- Satisfying attacks and combat feedback.
- Strong visual effects that remain readable during crowded encounters.
- Distinct character and skill combinations.
- A compact but appealing fantasy setting.
- Meaningful in-stage and permanent progression.

Polish is not a late cosmetic extra. In this genre, readable effects, responsive UI, performance, and satisfying combat are core product qualities.

## 2. Product goals and constraints

**Status:** [Agreed]

### Goals

1. Build a technically sound Unity game project that can later become a commercial mobile game.
2. First produce a **polished, playable prototype** for a public GitHub portfolio. The prototype is not a bare hypercasual gameplay test: it demonstrates a complete but deliberately limited game experience, including functional menus, settings, progression, and a shop.
3. After evaluating the prototype, decide the scope and production plan for the full game.
4. Prioritize Android for the first release target.
5. Preserve the possibility of a later Windows/Steam version without burdening the first prototype with PC-specific requirements.

### Constraints

- Begin in **2D top-down**. Do not introduce a 2.5D or 3D migration requirement.
- Keep the first game and prototype manageable for a solo developer.
- Avoid unnecessary architecture, systems, and content expansion.
- No multiplayer, online infrastructure, accounts, or backend are currently required.
- Do not build live-operations features merely because larger mobile games use them.
- Do not add systems solely to make the game appear technically impressive.
- Prove the core gameplay is enjoyable before adding polish or systems solely for portfolio presentation. This is a product-validation principle, not a prescribed implementation sequence: the technical design document will determine the implementation order, and the required prototype menus, settings, upgrades, and other agreed features remain in scope.

### Public repository and prototype build distribution

- The public portfolio artefact is the source project and its documentation. The playable prototype build is shared privately.
- The Unity project source code and appropriate project documentation are intended for a public portfolio repository. It keeps the normal Unity project files and settings another developer needs to clone and build the project.
- Prebuilt Android APK/AAB files and other generated player builds are not committed to the repository.
- Private credentials, signing keystores, passwords, private service configuration, and other secrets are never included in the repository.
- The playable prototype build is shared privately with selected people for feedback and playtesting. It is not intended for public distribution or store publication, and the configured test build is not uploaded to the public repository.
- The prototype's test configuration, development-only tools, and temporary test data are not part of the eventual commercial game's public build.
- The eventual commercial game will be a separate, clean project/build. Prototype content and configuration are not automatically carried over.
- **[Open]** The exact public repository license. It must not be selected without approval.

## 3. Platforms and presentation

| Area | Current direction | Status |
|---|---|---|
| First target | Android | [Agreed] |
| Later target | Windows / Steam | [Deferred] |
| Orientation | Landscape is the primary design orientation; portrait is also supported and playable | [Agreed]; final choice [Open] |
| Camera | 2D top-down | [Agreed] |
| 2.5D / 3D | Out of scope | [Agreed] |
| Art | 2D; final style and production approach not selected | [Open] |
| Prototype languages | Turkish and English | [Agreed] |
| Full-game languages | Not selected | [Open] |

### Orientation, camera, and enemy spawning

- **[Agreed]** Landscape is the primary design orientation and the reference for layout and UI decisions (decided after the first device test, 2026-12-05).
- **[Agreed]** Portrait remains a serious requirement: the orientation is not locked, both orientations are playable with a responsive layout, and there are no orientation-specific gameplay rules or separate controls.
- **[Agreed]** Both orientations were compared on the phone (2026-12-16): the user finds landscape more enjoyable. The prototype is designed and measured in landscape and keeps supporting portrait.
- **[Open]** The full game's final orientation.
- **[Working Proposal]** Camera comparison rule: keep the **short side of the visible play area consistent in world units** between orientations, then evaluate the resulting play space, comfort, visibility, and later PC-port implications. This is a test hypothesis, not a final camera specification.
- **[Agreed]** Enemy spawn positions are calculated relative to the camera's visible bounds, with enemies entering from outside the visible area. This should reduce the amount of orientation-specific gameplay logic. UI layout and camera framing still need separate evaluation for each orientation.
- **[Agreed]** Ranged enemies do not attack the player from an unseen position before becoming visible.
- **[Agreed]** Automatic skill targeting respects a practical targeting range and the intended visible-play-space rules.
- **[Open]** Exact targeting-range rules for each skill.
- **[Agreed]** The game remains 2D; a conversion to 2.5D is not planned.
- **[Deferred]** A future Windows version may receive improved art, animation, effects, and presentation.

### Play area, obstacles, and distant entities

**Status:** [Agreed] unless marked

- Each stage takes place in a **bounded play area** with its own size; stages do not need to share a size. This fits the premise of travelling through and fighting across the regions of the world (Section 4): the game is not a collection of endless runs.
- As a sizing guideline, crossing a stage's play area from one edge to the other takes roughly **40–120 seconds** at base movement speed.
- The player cannot leave the play area. Enemies spawn only inside it: when a camera-relative spawn position falls outside the play area or inside an obstacle, the enemy is spawned at a valid position instead.
- Camera, spawn, and play-area edge cases are tested in both orientations.
- **[Open]** The visual treatment of the play-area edge and the camera's behaviour near it (decided with the art style).

**Obstacles**

- Stages may contain **static obstacles** that block movement, such as rocks or trees. Decorations without collision are also allowed.
- Each stage has **one fixed obstacle layout**, the same in every run (agreed 2026-12-10), so the player can learn the region as a place. Layouts are generated from rules in the Editor and can then be adjusted by hand.
- Obstacles are small and compact. Stage design avoids long walls and enclosing shapes (for example U shapes) that would trap enemies.
- The player and enemies **slide along** an obstacle instead of stopping dead against it.
- Enemies do not use pathfinding. An ordinary enemy blocked by an obstacle may be held up until the player moves; this is acceptable.
- Projectiles pass over obstacles.
- **[Deferred]** Pathfinding for mini-bosses and the stage boss. It is added only if a stage's obstacles trap a boss in practice.

**Enemies and bosses left far behind**

- An ordinary enemy that is a short distance outside the screen is removed silently: no XP, Gold, health drop, or death effect. This frees its place in the enemy population, and ordinary spawning refills the population from the stage's current spawn schedule.
- A mini-boss or stage boss that is off-screen and farther than a distance threshold is moved to an off-screen position near the player, ahead of them when they are running, so a boss the player runs from comes back into view (decided 2026-12-13). It keeps its current health and state.
- Every living mini-boss and stage boss that is off-screen is shown by a direction indicator at the edge of the screen.
- **[Open]** The distance thresholds.

## 4. World and narrative premise

**Status:** [Agreed]

### Tone

Fantasy dark adventure with a tone inspired by **Grim Dawn** and **Dragon Age**, but not relentlessly bleak. The setting should allow a broad range of creatures, magic, and visual effects.

### Core premise

A powerful dragon has imprisoned a godlike entity and is using that entity's power to spread corruption throughout the world. People and creatures have been affected. Those whose will is strong enough have resisted the corruption and can oppose its spread.

The player's broad purpose is to stop the dragon, end the corruption, and free the imprisoned entity.

### Enemy/story groups

The world may include:

- Corrupted creatures and beasts.
- Cultists and other followers serving the dragon.
- Demons connected to the corruption.
- Corrupted mythological creatures.

These are **fiction/lore groupings**, not mandatory combat-behaviour categories. A cultist may be a melee sword user or a ranged caster. A corrupted bird may be a fast swarm enemy; another corrupted creature may be slow and durable. Creature identity, combat behaviour, and numerical properties must remain separate design dimensions.

### Visual direction for the full game

**Status:** [Working Proposal] (the user's first ideas, 2026-12-16). The art style and how the art is made are **[Open]**; the prototype keeps its placeholder shapes.

A dark mythic world. First ideas per role; names are roles, not final creature names:

| Role today | Idea |
|---|---|
| Warrior | A powerfully built, heroic sword fighter |
| Chaser | A fast undead, half flesh and half skeleton, that runs wildly at the player |
| Runner | A corrupted bird, for example a crow with glowing red eyes |
| Heavy | A one-eyed giant or an ogre |
| Ranged | A cultist mage |
| Charger | A ghost with a great sword |
| Exploder | A demon of burning rage, like living lava |
| Mini-boss | A half-dragon with a staff |
| Final boss | A half-dragon with a sword of flame |

| | Stage 1 | Stage 2 |
|---|---|---|
| Ground | Grassland | Stone roads and dry, yellowed grass |
| Obstacles | Ruins of wooden buildings, trees, rocks | Statues, broken statues, bushes, trees |
| Edge of the area | Wooden farm fences, ruins of stone buildings | Purple magic, as if the enemy keeps the player from escaping |
| Boss ring | Fire | Fire, as in Stage 1 |

### Scope boundary for lore

The premise is intentionally compact. Do not create a large pantheon, extensive kingdom histories, political systems, hundreds of years of chronology, or a huge world bible unless the game itself needs them.

### Contributed content and external assets

- A friend may contribute boss concepts, names, and stories from their own fictional universe. Before using those elements commercially, obtain their permission for the specific material and agree on adaptations and credit.
- The prototype uses generic placeholder names and visuals rather than those contributed characters or lore until permission and asset handling are settled.
- External asset packs, including audio, must not be added to the public prototype unless their modification and public-repository redistribution rights have been checked and approved. Use self-created or appropriately licensed assets only.
- **[Open]** Which contributed material, if any, will be used, and on what terms.

## 5. Core gameplay, combat, and game flow

### Moment-to-moment control

**Status:** [Agreed] unless marked

- The player moves using a virtual joystick on mobile.
- The joystick is the only direct gameplay control. It works with either hand: it can start anywhere in the lower part of the screen (inside the safe area, full width), appears at the touch point, and is invisible while idle. Its current feel was accepted on the device and is preserved unless there is a concrete technical reason to change it.
- The character's basic attack and acquired skills attack automatically. There are no manual attack or skill buttons; an "active skill" is an acquired skill that fires automatically.
- **[Working Proposal]** Different skills use different target-selection and attack patterns, such as nearest-target, random-target, fixed-direction, or area attacks. Whether the selected patterns provide enough variety is validated in the prototype.
- Fixed-direction attacks use the character's current/last facing or movement direction, rather than an arbitrary world axis.
- **[Open]** Exact skill-specific targeting and attack rules.
- No dash or separate active dodge button in the first prototype.

### Basic attack and acquired skills

**Status:** [Agreed]

- Each character has **one built-in basic attack** determined by the selected character.
- The built-in basic attack starts at Level 1 at the beginning of a run.
- The built-in basic attack uses the same ordinary skill-level and evolution rules as acquired skills.
- The character can acquire up to **three additional skills** during a run.
- This gives four active attack/skill components in total, counting the built-in basic attack.
- The character develops skills rather than collecting conventional weapons.
- The prototype uses one fixed character and one fixed Level 1 basic attack. The prototype's basic attack is not associated with an element. Character-dependent starting attacks are a full-game direction, not prototype content.
- The prototype character is a **warrior**. Its basic attack is a **melee arc** swung automatically in the facing direction that hits every enemy inside it. Reach, arc angle, damage, and cooldown are tuned so that the player can kill approaching enemies before being overwhelmed; values remain [Open].
- **[Deferred]** Knockback, and skills that increase knockback distance, are possible after the prototype; the prototype has no knockback.

### Damage and enemy contact

**Status:** [Agreed]

- Melee enemies damage the player when they make contact.
- Each enemy type defines its own **contact range**. A melee enemy damages the player while the player is within that range and its cooldown allows it. The contact range is longer than the distance at which the enemy stops near the player, so an enemy that reaches the player can damage it.
- Every enemy touching the player can deal contact damage; overlapping crowds are not limited to a front row. Being surrounded is therefore the main threat, and the player escapes it by moving. Its danger is balanced through contact damage values, not by limiting how many enemies can hit (decided 2026-12-09 after measuring the Chaser crowd: most Chasers in a crowd stand at the stopping distance).
- Each enemy instance has its own contact-damage cooldown. After damaging the player, that same enemy cannot damage the player again until its own cooldown expires.
- There is **no global post-hit invulnerability window**. Different enemies may still damage the player independently if their own cooldowns allow it.
- Do not add a separate complex melee attack-animation system just to communicate the basic contact-damage rule.
- Ranged and special enemies may use projectiles or distinct attacks. Their threats should be communicated clearly before damage occurs wherever practical.
- **[Open]** Contact-damage cooldown durations and damage values.

### Health and defence

**Status:** [Agreed] unless marked

- The character has a baseline passive health-regeneration property.
- Health pickups/orbs are part of the prototype combat loop. Ordinary enemies may drop them at a low probability; mini-bosses provide a more reliable health pickup. Prototype values (2026-12-11, [Open]): drop chance per enemy type (Chaser 1%); a health pickup restores 15% of maximum health; it looks clearly different from XP pickups (pink, larger) and never merges with them.
- Generic armour/defence is a **required prototype system**. It must functionally reduce incoming damage.
- Damage reduction formula: **DamageTaken = BaseDamage × 100 / (100 + Defence)**.
  - Each 100 points of Defence adds the equivalent of 100% more effective health (100 Defence halves incoming damage; 200 Defence reduces it to a third). Damage never reaches zero.
  - Defence never goes below zero.
  - Health is tracked with fractional precision so small hits are not lost to rounding; it is displayed rounded.
- Healing beyond maximum health is wasted. Health pickups are still collected, and Heal can still be chosen, at full health.
- Elemental resistance is not part of the prototype.
- **[Open]** Regeneration rate, health-drop rates, healing amounts, and armour/defence values.

### XP collection

**Status:** [Agreed] unless marked

- Experience is collected from defeated enemies.
- **[Working Proposal]** In the full game, selected encounter objects/objectives may also grant experience. This is not part of the prototype.
- The player has a base XP pickup radius. At least one passive increases that radius through its levels.
- XP pickup radius and movement create a risk/reward positioning decision: the player may need to move closer to pickups while avoiding threats.
- **Pickup limit and merging:** the number of active XP pickups has a high soft cap. When it is exceeded:
  - Only pickups that are off-screen and far from the player may merge. Pickups on screen, and pickups being pulled toward the player, are never merged.
  - A pickup merges only with another such pickup close to it, and the merged pickup stays at that position. XP therefore stays where it dropped; the player finds fewer, more valuable pickups there.
  - The merged pickup holds the combined XP and shows a higher visual tier.
  - XP is never deleted. If nothing can merge, the cap is temporarily exceeded.
- **[Open]** Exact radius units, base value, and per-level progression; the pickup cap (set from device profiling), the distance, and the merge radius.
- **[Deferred]** A magnet item that pulls every XP pickup to the player; possible future content.

### Menus and navigation

**Status:** [Agreed] for the prototype unless marked

- A functional main menu with exactly two buttons: **Play** and **Settings**. A game title/logo may be displayed. There is no Upgrades or Shop button on the main menu.
- No How to Play screen. No Exit button is required for the Android prototype.
- **Play** opens a Stage Selection / Level Map screen containing:
  - The playable stages as cards. Selecting one enables a Play button, which starts it. The prototype has two stages. Nothing is selected when the player arrives from a run or the Main Menu; returning from Upgrades keeps the selection.
  - **Stage 2 is the hard stage** (the user's idea; phase 5d): the same schedule and map as Stage 1, but every enemy and boss is stronger from the first second (health ×2.75, damage ×3 over the default tables, [Open]); Stage 1's enemies hit less hard than the defaults until 8:00 (×0.7 at the start). A fully upgraded warrior should find it as hard as Stage 1 without upgrades, "possible, but very hard"; without upgrades the player dies early. Its card is red and says "Hard". It is not locked.
  - The stage's best result: the longest time survived until the first victory, then "Cleared" and the fastest victory (decided 2026-12-14). Beating it shows "New best!" on the Results screen.
  - The Gold balance.
  - Access to the **Upgrades** screen, and a disabled "Shop – Soon" button.
  - Navigation back to the Main Menu.
- Upgrades is opened from Stage Selection, not the Main Menu. Returning from it leads back to Stage Selection.
- A button whose screen does not exist yet is shown disabled.
- After victory or defeat, the Results screen is displayed. Continuing from Results returns to Stage Selection.
- The Results screen shows (decided 2026-12-13 in phase 4d):
  - the outcome;
  - the **time** played, the boss fight included. A defeat before the stage boss time shows it against that goal, such as `12:42 / 15:00`, because the HUD timer counts down and never tells how long the player lasted;
  - the **enemies defeated**, counting only the player's kills;
  - the **Gold** earned, the victory reward included, as one number;
  - a **Statistics** button that opens each skill's share of the damage and its damage per second (phase 7a);
  - the **build**: skills and passives with their levels.
- The frozen battle stays visible behind it. Its button says "Back to Stages", because "Continue" after a defeat reads as if the run went on (user, 2026-12-14). The button and the back action work only after the 0.5 s fade-in, so a steering finger does not press it by accident.
- The stage-selection screen should be structured so more stages can be added later. Further stages, stage unlock/progression systems, and a complex world map are not part of the prototype.
- Back action (system/device back):
  - Main Menu → the application goes to the background, as Android users expect (decided 2026-12-14).
  - Stage Selection → Main Menu.
  - Upgrades → Stage Selection.
  - Settings → the screen from which Settings was opened.
  - Pause menu → resumes gameplay.
  - Level-up selection → no effect. The back action must not close, dismiss, skip, or cancel the level-up interface (see Section 6).
  - Gameplay without the pause menu open → opens the pause menu.
  - Results → Continue (returns to Stage Selection).
  - Abandon Run confirmation dialog → cancels the dialog and returns to the pause menu. Any future confirmation dialog follows the same rule.
- Credits is not a required prototype feature. If Credits is added later, Settings is the default place to access it.
- **[Open]** The final game title/logo.

### Gameplay HUD and player feedback

**Status:** [Agreed] for the prototype unless marked

- The gameplay HUD shows:
  - the health bar;
  - the player level and the XP bar;
  - the run Gold counter (Section 9) and the run timer;
  - the icons of the owned active skills and passives, each showing its level (1–5) and a marker for an evolved form;
  - the pause button;
  - a health bar above the head of each living mini-boss and stage boss;
  - the off-screen boss direction indicators (Section 3).
- Not shown: cooldown indicators on skill icons (attacks are automatic), a kill counter, or a minimap.
- **Placement (agreed 2026-12-10, following the layout of comparable mobile survivor-likes):**
  - The top row holds the pause button (left), the run timer (centred) and the Run Gold counter (right).
  - The XP bar sits below it, 5% narrower than the screen, with the level number at its right end.
  - Under the bar's left end, a row of four active skill slots and a row of four passive slots. Each slot shows its item's icon and level pips, or an empty frame.
  - The player's health bar sits above the character's head and moves with it.
  - Each boss carries its health bar above its head, because two bosses can be alive at once (decided 2026-12-11).
  - The off-screen boss arrows sit at the edge of the safe area, below the XP bar: orange for a mini-boss, red and larger for the stage boss (decided 2026-12-11).
- **Run timer (agreed 2026-12-09):** a countdown to the stage boss in `mm:ss`. When it reaches 00:00 the stage boss spawns, and the timer turns red and stays at 00:00 to mark that the dangerous event has begun; it does not count on. The boss time is set per stage (15:00 in the prototype), so later stages can differ. XP keeps flowing after 00:00; only the Gold from ordinary enemies stops.
- **Damage feedback** must stay readable, and must never make the game hard to play, when many enemies hit in quick succession:
  - A brief, subtle tint on the player character only; no full-screen flash.
  - Rate-limited: at most about once every 0.3 seconds, however many hits land. This keeps it within the accessibility guideline of no more than three flashes per second.
  - No screen shake for ordinary hits. Boss hits may use stronger feedback.
  - Low health (below about 30%): a static, non-pulsing red tint at the screen edges.
- **Safe area:** the game world fills the whole screen; the HUD and every touch control stay inside the safe area the device reports, plus a small extra margin. This follows the platform standard rather than a fixed margin for one phone. Touch targets are large enough for comfortable use, and the layout follows changes to the safe area, such as rotation.
- Touching a HUD control, such as the pause button, never starts the joystick.
- **[Open]** The exact HUD layout in each orientation.

### Pause menu and abandoning a run

**Status:** [Agreed] for the prototype

- The player can pause manually during a run. The game also pauses automatically when the application enters the background or loses focus (for example the notification shade, the app switcher or the screen lock), and the pause menu is open on return.
- The pause menu contains **Resume**, **Settings**, and **Abandon Run**. Restart Run is not a required option.
- Using the back action while the pause menu is open resumes gameplay.
- Selecting Abandon Run shows a confirmation dialog. If confirmed, the run follows the normal defeat flow and shows the same defeat/results experience as when the player's health reaches zero. It does not bypass the results screen or return directly to the main menu.
- Abandoning in the short moment after the last boss fell still counts as the victory it already is.
- The exact localized wording is chosen during UI implementation.

### Settings, audio, and localization

**Status:** [Agreed] for the prototype unless marked

- Settings is accessible from both the main menu and the pause menu. Leaving Settings returns the player to the screen it was opened from.
- Settings contains **master volume**, **music volume**, **sound effects volume**, and **language selection**.
- The prototype includes a simple, functional audio infrastructure. The three volume controls are connected to the audio system; they are not decorative UI. Avoid an unnecessarily complex audio management framework.
- Sounds are not automatically attached to every attack, enemy hit, or combat event; excessive simultaneous sounds would create an unpleasant experience. Sound design and event mapping are decided separately.
- The prototype supports **Turkish and English**. All player-facing prototype UI text is available in both languages, using a simple, maintainable localization approach without an elaborate localization framework or external translation service.
- Until the player chooses a language, the game follows the device's at every start: Turkish on a Turkish device, otherwise English (phase 6a).
- Language and volume settings persist between application sessions.
- **Prototype sounds (phase 6b, chosen by the user):** music for the menus, the fight (the user's own song) and the final boss. Effects for: being hurt (at most one per 0.5 s), low health (a heartbeat, once), health pickup, level-up, card, evolution, boss arrival and death, victory, defeat, buttons, purchases, enemy deaths (at most six per second), and of the skills only the sword, the fireball's explosion and Tremor. XP pickups are silent. Several are good enough for the prototype only; the user chooses the full game's sounds and makes its music. Sources: `Assets/_Project/Audio/SOURCES.md`.
- Settings must not grow into a complex settings framework.
- **[Open]** The full game's sounds and music; settings beyond this basic set; and the full game's settings and language scope.

### Local persistence

**Status:** [Agreed] for the prototype

- The prototype is a single-player offline project with local persistence only.
- Persist only the minimum necessary player data locally: language and volume settings, the Gold balance, purchased upgrades and their levels, and the best result of each stage.
- No backend, remote database, accounts, cloud saves, cloud synchronization, online services, or server credentials. Do not introduce a backend or database to support the prototype.
- A person who clones the public repository and builds the project runs an independent local instance. It does not connect to or modify any private project database or service.
- A development-only save reset/debug utility may exist for development and testing. It is not exposed as a normal player feature.

## 6. In-stage skill progression and evolution

### Skill and passive levels

**Status:** [Agreed] unless marked

- Ordinary skill levels range from Level 1 to Level 5.
- Level 5 is the normal maximum for a skill.
- Passive skills also have a maximum of Level 5.
- An active skill can have only **one specifically designated matching passive** for its evolution.
- A Level 5 skill with its designated passive owned at **any level** becomes eligible for evolution.
- The passive does not need to be maxed.
- “Level 6” refers to the evolved form, not an ordinary sixth upgrade level.
- Evolution is **not automatic**. Once the conditions are met, the evolved skill becomes an available level-up choice. The player must select that choice for the evolution to happen.
- Selecting the evolution replaces the existing skill in its current slot. Its name, icon, visual effect, and attack behaviour change.
- No separate evolution menu, chest, or mandatory evolution animation is required. Selecting the level-up choice itself triggers the transformation.
- The prototype demonstrates **four evolution paths**: the built-in basic attack and three additional skills (changed from two on 2026-12-11 and from three on 2026-12-16).
- The full game should support at least two or three evolvable skills as an initial design target; the final catalogue may contain more.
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

Example: `Fireball` at Level 5, with its designated passive present at any level, makes `Fire Meteor` (or another evolved form) available in the level-up choices. The player selects it to evolve. Names and pairings are illustrative, not approved content.

### Skill and passive capacity

**Status:** [Agreed]

- 4 active skill slots in total: one built-in basic attack plus up to 3 acquired skills.
- 4 passive slots.
- An acquired skill or passive cannot be removed or replaced during that run.
- Once all 4 active skill slots are occupied, new unowned skills are no longer offered. Existing eligible skills may still appear for ordinary upgrades; eligible evolved forms may still appear as choices.
- Once all 4 passive slots are occupied, new unowned passives are no longer offered. Existing passives may still appear for ordinary upgrades.

### Level-up choices, rerolls, and fallback

**Status:** [Agreed] unless marked

- The level-up screen always appears when a level-up is earned. It is never silently skipped.
- The game remains paused while the level-up choice interface is shown and resumes immediately after the player selects an option.
- The level-up selection is mandatory. The system/device back action must not close, dismiss, skip, or cancel the level-up interface, and gameplay cannot resume without a selection.
- When normal progression options are available, present up to three valid choices (new skill, new passive, upgrade, or evolution); show fewer if fewer than three valid options remain.
- The player chooses one option.
- Provide one free reroll per **run (play attempt)** for normal progression choices. It redraws the choices at random and guarantees nothing; the same cards may return. It is unavailable when three or fewer candidates remain, because a redraw could only reshuffle them (agreed 2026-12-10).
- Choices are final for the run, so a card that cannot be taken is never shown: no new skill once the four skill slots are full, and no new passive once the four passive slots are full.
- **Level-up screen (agreed 2026-12-10):** cards side by side in landscape and stacked in portrait. Each card shows the item's name, "New" or "Lv a → b", up to five stat lines, and level pips. An upgrade lists only the stats that change ("13 → 15"). Cards must keep five stat lines readable.
- Fully maxed skills/passives are not offered again, except that a skill eligible to evolve may appear as its evolved-form choice.
- **Fallback:** when no normal progression options remain, the **same level-up choice interface** presents exactly two choices. There is no separate fallback screen.
  - **Heal:** restore some player health. Starting value [Open]: 20% of maximum health.
  - **Gold:** grant run Gold (see Section 9). Starting value [Open]: 25 Run Gold.
- No reroll is available while the Heal/Gold fallback is shown.
- The fallback is a simple safety mechanism, not a separate progression system or economy.
- The normal progression pool is finite. Reaching the fallback is intentional and is not a balancing failure: the player can keep gaining levels after normal choices are exhausted, and each subsequent level-up offers Heal or Gold. Normal choices do not need to remain available until the end of the stage, and there is no hard level cap or limit on total level-ups.
- **[Open]** Heal and Gold amounts and their balancing.
- **[Deferred]** Ad-supported rerolls. They are not part of the prototype.

### Prototype content pool and XP target

**Status:** [Agreed] unless marked

- One built-in basic attack, not associated with an element.
- Five additional skills in the offer pool: one **Fire**, one **Ice**, one **Wind**, one **Earth/Stone**, and one additional skill not associated with an element. The player can acquire no more than three of them per run.
- Six passive skills in the offer pool; the player can acquire no more than four of them per run.
- The basic attack and three additional skills have evolution paths in the prototype (Section 6).
- All prototype skills and passives use five ordinary levels.
- XP progression expectations for the standard 15-minute stage:
  - **Baseline:** without XP-related upgrades or meaningful XP pickup radius bonuses, reaching approximately **Level 40** by the end is normal (33–35 until 2026-12-15; the user tested the higher pace and found it right).
  - **With bonuses:** when the player invests in XP pickup radius or other relevant progression bonuses, reaching approximately **Level 45** is normal.
  - **Curve (2026-12-13, values [Open]):** a level costs 5 + 3 × (level − 1) + 0.25 × (level − 1)² XP. The squared part came after the user's 4c-2 test, in which every upgrade was taken by minute 8–9, and grew from 0.2 after the full runs of 5b (2026-12-14), in which the build was complete at 13:00. All upgrades together take level 43, so without permanent upgrades the build is complete at about the stage boss.
  - These are balancing expectations, not level caps or strict limits. The player may reach Level 50, Level 100, or higher; high levels are not prevented artificially.
- **[Working Proposal]** The baseline expectation of approximately Level 40 leaves enough room for meaningful build choices throughout the stage.
- The specific skills and passives are listed in the Element system section below.
- **[Open]** Their balance; the exact XP curve, pickup-radius values, and bonus amounts, to be determined through implementation and gameplay testing.

### Element system

**Status:** [Agreed] unless marked

The initial elemental families are:

1. Fire
2. Ice
3. Wind
4. Earth / Stone

- Element distribution: one Fire, one Ice, one Wind, and one Earth/Stone acquired skill, plus one non-elemental acquired skill. The built-in basic attack is also non-elemental. In total, the prototype has four elemental and two non-elemental active skills.
- Each element should have a recognizable gameplay identity.
- The prototype has no elemental reaction matrix and no elemental resistance system.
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
- **Every skill should carry the early game** (user, 2026-12-16): a player must not need one particular skill, such as Orbiting Blades, to get through the first minutes. Icicle Shard and Tremor may be exceptions; Tremor's strength is the stun, not its damage.
- **Damage per level after the first balancing** (phase 7a, from the statistics of the user's runs; values [Open]):

  | Skill | Levels 1–5 | Evolved |
  |---|---|---|
  | Sword Swing | 12, 15, 17, 18, 23 | 20 |
  | Fireball | 12, 12, 16, 18, 20; 1, 2, 2, 2, 3 balls; blast –, –, 0.7, 1, 1.3; every 1.2 s | – |
  | Icicle Shard | 9, 10, 12, 13, 15; 2, 3, 3, 4, 5 shards | – |
  | Gale Blade | 10, 12, 14, 16, 20 | 20 |
  | Tremor | 8, 11, 13, 15, 17; radius 2.1, 2.3, 2.6, 2.8, 3.1; every 3.0, 2.9, 2.8, 2.7, 2.6 s | – |
  | Orbiting Blades | 6, 7, 8, 9, 9; orbit 1.2, 1.3, 1.4, 1.5, 1.6; on/off 3/2, 3.3/1.7, 3.6/1.4, 4/1 s, always | 9 inner, 11 outer ring |

- **[Open]** Balancing of every skill, passive and status value.
- **[Deferred]** Element combinations/reactions (for example, fire plus wind creating lightning) and elemental resistance.

## 7. Enemy design model

**Status:** [Agreed]

Separate three concepts:

1. **Creature identity:** bird, frog, skeleton, werewolf, cultist, demon, hydra, etc.
2. **Combat behaviour:** swarm melee, ranged, tank/heavy, charger, exploder, area attacker, and so on.
3. **Stats/traits:** health, movement speed, damage, armour/defence, attack range, and other numerical values.

A creature's lore group does not dictate its combat behaviour. Different creatures within the same lore group may move and attack differently. The same combat behaviour can be represented by multiple creature identities and visual variants. Do not permanently associate any behaviour with a specific lore faction or creature type, and do not assume that all creatures in a lore group share speed, attack range, or role.

### Prototype enemy content

**Status:** [Agreed] unless marked

The prototype contains:

- **Six ordinary enemy types** (the original four, plus the Runner and the Exploder added in phases 4b and 4c-2):
  1. Swarm / low-durability melee enemy.
  2. Ranged enemy.
  3. Heavy / tank enemy.
  4. Special-mechanic enemy: a charger (decided 2026-12-11).
- **One mini-boss archetype**, reused at the two scheduled mini-boss encounters.
  - The second appearance uses the **same archetype and the same attack patterns** as the first.
  - It is strengthened only through numerical adjustments such as health, damage and, if needed for balance, attack frequency.
  - The second appearance introduces no additional attack patterns or new mechanics.
- **One stage boss.**
- **[Open]** Exact enemy and boss stats, and the specific numerical adjustments for the second mini-boss appearance.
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

These are prototype content counts, not permanent limits on the full game's enemy taxonomy. Creature identity, behaviour, and stats remain independently configurable design dimensions.

Enemy attacks should be readable and telegraphed. Ranged enemies do not hit the player from an unseen position before entering the visible play area.

## 8. Stage and run structure

### Terminology

**Status:** [Agreed] unless marked

- A **stage** is a map/story encounter with its own duration, enemy composition, objectives, and boss encounter.
- A **run** is one play attempt through a stage. The player starts a run with a fresh in-stage build; the run ends in victory or defeat. Abandoning a run is treated as a defeat.
- The prototype contains one 15-minute reference stage, selected from the Stage Selection screen, and one run at a time.
- **[Open]** Whether a build carries between stages in a future multi-stage campaign.

### Standard reference stage

- **[Working Proposal]** The initial balancing baseline is a **15-minute stage** with the boss timing below. Whether this pacing is satisfying is validated in the prototype.

| Time | Event |
|---|---|
| 0–5 min | Initial enemies, early skill choices, build formation |
| Around 5 min | First appearance of the mini-boss archetype |
| 5–10 min | Increased enemy variety and pressure |
| Around 10 min | Second, numerically strengthened appearance of the same mini-boss archetype |
| 10–15 min | Final escalation |
| Around 15 min | Stage boss appears |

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

**[Agreed]** Spawn, victory, and defeat rules:

- The timer and ordinary enemy spawning continue while any mini-boss or boss remains alive.
- Scheduled boss spawns are not postponed because an earlier boss is still alive: the next mini-boss appears around minute 10, and the stage boss appears around minute 15 even if earlier bosses remain alive.
- **Victory condition:** defeat every mini-boss and the stage boss that spawned during the stage. The stage boss is mandatory for prototype completion. When the last one dies, the remaining enemies, hazards and the ring vanish, nothing can hurt the player any more, and the run is won 1.5 s later. Escorts need not be killed. Dying in the same moment still loses (decided 2026-12-13).
- There is no automatic victory or automatic failure at 15:00, and no hard time limit or automatic enrage rule. If a boss remains alive after 15:00, the encounter continues until the player wins or is defeated.
- **Defeat condition:** the player's health reaches zero, or the player confirms Abandon Run from the pause menu. Both use the same defeat/results flow.
- **Same-moment precedence:** if the run ends (defeat or victory) at the same moment a level-up is earned, the run end takes precedence and the level-up interface is not shown.

### Other stage lengths

- **[Working Proposal]** Other stages in the eventual game may be designed for 5, 10, 15, or 20 minutes. Shorter stages should preserve a satisfying progression curve by adjusting XP sources and encounter design, not simply by scaling enemy health. Interactive objectives such as destroying a cult altar may grant a concentrated XP reward.
- **[Agreed]** The 15-minute stage is the baseline for XP/progression pacing. Other stage lengths should be balanced relative to that baseline.

## 9. Permanent progression, upgrades, bestiary, and achievements

**Status:** Prototype upgrades and Gold [Agreed]; full-game systems as marked below.

### Permanent upgrades

**Status:** [Agreed] unless marked

- The **Upgrades screen** is opened from the Stage Selection screen (see Section 5). The player spends Gold there on permanent upgrades that apply to every later run. (It was called the shop until 2026-12-14; the Shop is now a separate, later screen, see below.)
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
- A development-only debug utility may set or override the Gold balance to test purchases. It is not a second player-facing Gold source, is separate from the player-facing initial wallet balance below, and is not part of the eventual commercial build.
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

### Shop (full game)

- **[Agreed]** (2026-12-14) A separate Shop screen will offer Gold for watching an advertisement, with a daily limit. Advertisements speed progress up modestly and never replace playing (Section 10).
- **[Open]** Selling Gold for real money. The user wants it; the concern is that Gold is power, so it would sell power. Decide with the monetization plan; the alternatives already listed are ad removal and cosmetics.
- **In the prototype**, Stage Selection only shows a disabled "Shop – Soon" button. There is no Shop screen, advertisement or purchase code.

### Gold

**Status:** [Agreed] unless marked

Gold sources in the prototype:

1. **Initial wallet balance:** the player starts with a small amount of persistent Gold so the first upgrade can be bought at once. It is granted when a fresh local player save is initialized. Resetting the local save creates a fresh save, so the normal initial balance is granted again.
2. **Level-up fallback:** the Gold option in the Heal/Gold fallback.
3. **Enemy kills:** enemies can award Gold when killed. Rewards are configurable per enemy, with probabilities and amounts that may vary according to enemy identity/type and strength or encounter role. Gold is awarded directly to run Gold when the enemy dies; it does not create a physical pickup, coin object, floating text, or additional ground object. Prototype model (2026-12-11, [Open]): each enemy type has a Gold chance and amount (Chaser 10% × 1).
   - Once the stage boss has spawned, ordinary enemies no longer award Gold; mini-bosses and the stage boss still do. Because the encounter has no time limit, this prevents unlimited Gold farming while the stage boss is kept alive.
   - Level-ups continue after the stage boss spawns, so the Gold fallback can still grant Gold. This is accepted: rising XP requirements make each further level slower, so the remaining gain shrinks over time. A long farming session is checked during balancing.
4. **Victory reward:** successfully completing the stage grants an additional completion reward.

Presentation during a run:

- There are no physical Gold pickup objects, coin drops, or additional ground pickups; XP pickups already occupy that role, and another pickup type would add visual clutter.
- The current run Gold total is shown in a compact counter at the top of the gameplay HUD and updates immediately whenever Gold is earned.
- Enemy-kill rewards are communicated only through this counter update: no floating Gold text, individual coin objects, or extra reward animations.

Settlement:

- Gold earned during a run is tracked separately as **run Gold**.
- When the run ends, the accumulated run Gold is added to the persistent wallet. This applies to victory, defeat, and confirmed Abandon Run.
- On defeat or abandonment, the player receives only the run Gold accumulated up to that point.
- On victory, the player receives the accumulated run Gold plus the separate stage completion reward.
- Abandon Run follows the same settlement rules as defeat and does not grant the victory reward.

- The victory reward belongs to the stage: 100 Gold for Stage 1 and 300 for Stage 2, prototype values like the prices. The stage boss gives another 200 and each mini-boss 100.
- The initial wallet balance is 100 Gold, enough for two first levels (phase 5a).
- **[Open]** The final initial wallet amount, fallback Gold amount, final victory reward amount, and the enemy-kill reward model, probabilities, and enemy-specific values.

### Full-game permanent progression

- **[Working Proposal]** A finite set of permanent upgrades. It should be understandable, reasonably completable, and refundable/respec-capable if practical.
- **[Deferred]** The complete set of upgrades and the final meta-progression economy. The limited prototype upgrades above are not deferred.
- **[Open]** Full-game stats, prices, caps, and completion time.

### Bestiary / creature encyclopedia

- **[Deferred]** The bestiary is a full-game system, not part of the prototype.
- **[Working Proposal]** The bestiary should be useful for both collection and progression. Track kills or discoveries per creature and grant milestone rewards.

Examples (illustrative only):

- Bird kill milestones may grant gold.
- Hydra kill milestones may grant gold and/or a small maximum-health bonus.
- A boss may grant a small elemental damage bonus, such as +1% fire damage or +1% ice damage.

The reward type may differ by creature. Permanent bonuses must be balanced globally alongside the permanent upgrades so collecting entries does not create uncontrolled power inflation.

- **[Open]** Exact milestone counts, rewards, caps, and whether bonuses are additive.

### Achievements

- **[Deferred]** Achievements are not part of the prototype.
- **[Working Proposal]** Maintain an in-game achievement catalogue.
- **[Working Proposal]** Only selected achievements will be synchronized with Google Play Games achievements. Not every in-game achievement needs a platform achievement.
- **[Deferred]** A later Windows version may map a selected subset to Steam achievements.
- **[Open]** Achievement conditions and rewards.

## 10. Monetization direction

**Status:** [Deferred] until the prototype has validated the core game and economy; individual principles as marked below.

- **[Agreed]** No energy/stamina gate on playing stages.
- **[Agreed]** No gacha, battle pass, subscription, or complex live-ops system in the initial scope.
- **[Agreed]** Ad rewards must not become necessary for ordinary progression. Ads should accelerate progress modestly, not replace playing the game.
- **[Agreed]** The prototype contains no real-money purchases, no advertisements, and no monetization SDKs.
- **[Working Proposal]** Free-to-play for the future Android release.
- **[Working Proposal]** Optional rewarded ads only; no forced interstitials or banners.
- **[Working Proposal]** A one-time ad-removal/supporter purchase.
- **[Working Proposal]** Cosmetic purchases may be considered after the core game is established.
- **[Open]** A free daily gold claim and additional rewarded-ad gold claims have been discussed as possibilities. The number of daily ads, reward amounts, ad frequency, reroll ads, revive ads, supporter-pack price, and exact purchase benefits are not finalized.

## 11. Reference games

**Status:** [Agreed]

Primary deep-dive references:

- Vampire Survivors — core loop, automatic attacks, skill evolution, meta shop, optional rewarded ads.
- Magic Survival — elemental spell combinations, mobile-first control, spell progression.
- Brotato — character identity, short waves, shop/economy between waves.
- Survivor.io — mobile UX, pacing, level-up presentation, monetization practices to learn from and critically evaluate.
- Halls of Torment — dark-fantasy mood, boss encounters, equipment/progression ideas to evaluate selectively.

Secondary references for targeted questions:

- Jotunnslayer: Hordes of Hel.
- Pickle Pete: Survivor.
- Deep Rock Galactic: Survivor.
- 20 Minutes Till Dawn.

Use references as sources of lessons, not as feature checklists. Do not combine every system from every game.

## 12. Quality principles

**Status:** [Agreed] unless marked

These are core quality requirements, not optional polish tasks:

- Responsive and reliable UI.
- Satisfying hit, attack, and upgrade feedback.
- Readable visual effects; important enemy threats must remain visible.
- Clear enemy attack telegraphs.
- Stable performance during high enemy counts and long stages.
- Controls that feel natural on a phone.
- Visual hierarchy that distinguishes the player, threats, pickups, effects, and background.
- Audio that does not overwhelm the player with excessive simultaneous sounds.
- A clean, compact gameplay HUD that stays readable during crowded encounters.

- **[Open]** Visual readability options (such as effect opacity, damage-number visibility, and screen-shake controls) may be evaluated during development. They are not mandatory prototype features.

## 13. Explicitly deferred / out of scope for now

**Status:** [Deferred]

- 2.5D or 3D conversion.
- Multiplayer, online accounts, backend, leaderboards, cloud accounts, cloud synchronization, or online saves.
- Gacha, energy systems, battle passes, subscriptions, and large live-ops systems.
- Large equipment rarity/loot systems.
- Large talent trees.
- Complex elemental reaction matrices and elemental resistance systems.
- Many game modes at launch.
- Extensive cutscenes, branching dialogue, or a large lore bible.
- A large character roster or dozens of enemies before the core loop is proven.
- Multiple stages, stage unlock/progression systems, and a complex world map in the prototype.
- The complete set of permanent upgrades and the final meta-progression economy (the limited prototype upgrades are required, not deferred).
- Any fallback economy beyond the simple Heal/Gold level-up fallback.
- Elaborate localization frameworks, external translation services, or complex audio-management frameworks.
- Final monetization tuning before the prototype validates the game.

## 14. Open questions for future design sessions

**Status:** [Open]

- Final portrait or landscape orientation and exact camera framing.
- Exact attack targeting rules and numerical tuning for each skill.
- Balance of the prototype skills, passives, and effects.
- Exact skill-specific level-up curves.
- Balance of the evolved forms.
- Heal and Gold fallback amounts.
- Gold amounts: initial wallet balance, victory reward, and the enemy-kill reward model, probabilities, and enemy-specific values.
- The final prices and values of the upgrades, and the strength of Stage 2.
- Status-effect values and armour/defence values.
- Distance thresholds for distant enemies and bosses; XP pickup cap and merge radius; stage play-area sizes.
- Visual treatment of the play-area edge and camera behaviour near it.
- Exact HUD layout in each orientation.
- Exact enemy stats, spawn rates, boss health/damage tuning, and the second mini-boss appearance's numerical adjustments.
- Exact XP curve, pickup-radius values, and bonus amounts behind the baseline (approximately Level 40) and with-bonuses (approximately Level 45) expectations.
- The full game's sounds and music.
- Settings beyond the basic set; full-game language scope.
- Final game title/logo.
- Full-game permanent upgrades, caps, and economy; whether Gold is sold for real money.
- Bestiary milestone structure and global bonus caps.
- Achievement catalogue and selected platform achievements.
- Final monetization, ad limits, and supporter-pack benefits.
- Whether builds carry between stages in a future campaign.
- Art style and asset production plan.
- Public repository code license. A permissive license such as MIT is a candidate if broad reuse (including commercial reuse) is intended; this requires explicit approval before adding a LICENSE file.

---

## Decision status convention

- **[Agreed]:** Explicitly accepted in discussion and recorded as a current requirement/direction.
- **[Working Proposal]:** A starting point that still needs prototype testing or review.
- **[Open]:** Not decided.
- **[Deferred]:** Intentionally postponed until a later phase.

A section's **Status** line applies to all of its contents unless an individual item carries its own label.
