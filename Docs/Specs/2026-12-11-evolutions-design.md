# Skill Evolutions — Design (Phase 3c)

**Status:** Approved (2026-12-11)
**Date:** 2026-12-11
**Branch:** `feature/evolutions`
**Phase:** Phase 3, the last slice. Before it: 3a level-up, 3b-1 projectile skills, 3b-2 area skills (all done).
**Rules:**
- `GAME_DESIGN_OVERVIEW.md`: Section 6, skill and passive levels.
- `PROTOTYPE_SCOPE.md`: Section 5.5, evolution.
- `TECHNICAL_DESIGN.md`: Sections 7.6, 7.7, 7.9 and 17.

## 1. Intent

A maxed skill paired with its designated passive can be turned into a stronger, visibly different form through a level-up choice. Evolutions are the long-term goal of a run's build: they reward planning which skill and passive to take together.

The prototype validates the transformation and its gameplay and visual difference with **three** evolutions: the basic attack, Gale Blade and Orbiting Blades.

## 2. Decisions made with the user (2026-12-11)

**Three evolutions.** This changes the scope documents' "two evolution paths" to three. Gale Blade's evolution is nearly free, so the user chose it alongside the other two.

**Offering:**
- Once a skill is at level 5 and its designated passive is owned at any level, its evolved form joins the level-up **candidates** like any other choice.
- It has no guarantee of appearing and no extra weight, so it is picked at random among the candidates.
- Selecting it evolves the skill; it is never automatic.

**Pairs.** Each skill has exactly one designated passive, and a passive serves at most one skill:

| Skill | Passive | Evolved form (working English name) |
|---|---|---|
| Sword Swing | Might | **Blade Wave** |
| Gale Blade | Swiftness | **Tempest** |
| Orbiting Blades | Expanse | **Blade Halo** |

Haste, Vitality and Magnet stay unpaired.

**Evolved forms.** All values are [Open] starting values.
- **Blade Wave:**
  - The level-5 swing stays: 20 damage, 1.0 s, reach 2.4, 150°.
  - **Every swing also launches a wave** along the swing direction: 12 damage. It hits **every enemy it touches** up to **8 units**, each once, with no pierce limit.
- **Tempest:** blades in **four directions** (forward, backward and the two perpendiculars), 22 damage, each piercing 10 enemies. The other values are as at level 5.
- **Blade Halo:** the level-5 inner ring stays (4 blades, 10 damage, always active, orbit 1.8, blade 0.85). A **second, outer ring** turns the opposite way: 4 blades, 12 damage, orbit about 3.0, blade about 0.6.

**Other rules:**
- **Levels:** an evolved skill is **Level 6** and **takes no further upgrades**, so it never appears as an upgrade card.
- **Card:** the evolution card is gold, reads "Evolution", and shows the evolved form's name, icon and stat lines.
- **HUD:** an evolved skill's slot shows a marker, such as a gold frame.
- **Icons:** each evolved form gets its own placeholder icon, drawn like the others.
- **Developer tools:** the Skills tab gets an "evolution ready" shortcut that brings the skill to level 5 and grants its paired passive.

## 2a. Revised after the user's test (2026-12-11, approved)

- **Blade Wave is replaced by Twin Slash.** The wave read like Tempest's blades.
  - Twin Slash has no wave. It swings a 150° arc, with 20 damage, reach 2.2 and a 0.6 s cooldown. This was tuned after the second test: first 180° and 2.4, which looked heavy and overlapped Tremor's area.
  - Its swings alternate: forward, then backward, then forward again.
  - Id `twin_slash`, key `skill.twin_slash`.
- **Orbiting Blades and Blade Halo look:**
  - The blades are round, shuriken-like sprites that spin on themselves.
  - The sprite keeps one size (about 0.6 units across) at every level; only the hit radius grows.
  - The orbits move closer to the player:
    - levels 1–4: orbit 1.2, blade 0.5;
    - level 5 and Blade Halo's inner ring: orbit 1.6, blade 0.8;
    - Blade Halo's outer ring: orbit 2.8, blade 0.6.
  - At level 5 the hit area reaching slightly past the drawn blade is accepted.
- **Evolution card:** the whole card turns gold, with a dark-gold background, a bright-gold border and the "Evolution" label. Before, only the icon changed colour.

## 3. Goals

1. With a skill at level 5 and its paired passive owned, its evolution appears among the level-up candidates, and choosing it replaces the skill **in the same slot** with the evolved form.
2. The three evolved forms behave as described and look different from their base skills.
3. After evolving, the skill is never offered again: no upgrades and no second evolution.
4. The card, the HUD marker and the icons make the evolution read clearly.

## 4. Non-goals

- More evolutions.
- Evolution animations or a separate evolution screen.
- Upgrades after evolving.
- A passive serving two skills.
- Balance tuning: a later pass, including the user's Tremor and Orbiting Blades note in Section 17.

## 5. Anti-goals

- An evolution offered without its conditions met, or after it was taken.
- A skill duplicated or lost by the swap.
- Its old view lingering or its new view missing.
- The wave hitting the same enemy twice.
- Per-frame allocations.

## 6. Approaches

The design follows existing patterns; there is one sensible way.

**Data:**
- `SkillDefinition` gains two optional fields: the **evolution passive** and the **evolved form**.
- The evolved form is an ordinary `SkillDefinition`, with its own id, behaviour asset, icon and optional view prefab, and no evolution fields of its own.

**Behaviours:** the existing behaviours gain small, optional pieces of configuration instead of new behaviour classes.
- `MeleeArcBehaviour` gets an optional wave: when its wave damage is above 0, each swing also spawns a projectile through `SkillTickContext.Projectiles`.
- `GaleBladeBehaviour`'s levels get a direction count (1, 2 or 4).
- `OrbitingBladesBehaviour` gets an optional outer ring.

Each evolved form is a new behaviour asset of the same class, configured with one level.

| Rejected alternative | Why |
|---|---|
| A new behaviour class per evolution | It duplicates cooldown, targeting and phase logic for no new behaviour. |
| A generic evolution or modifier framework | An anti-goal (Section 7.6). |

## 7. Design

### 7.1 Level-up

**`LevelUpChoiceKind.Evolve`:**
- **Candidate** for each owned skill where all three hold: it is at level 5, it has an evolved form, and its evolution passive is owned at any level.
- **The choice:** `Definition` = the base skill, `FromLevel` 5, `ToLevel` 6. The evolved form is read from the base skill.

**`Loadout`:**
- `ReplaceSkill(from, to)` keeps the slot index, marks the new skill as level 6 (evolved), and raises `Changed`.
- `SkillLevel` returns 6 for evolved skills, and upgrade candidates are created only below level 5. An evolved skill is therefore never offered again.
- *(my call)* The loadout remembers which base skills were evolved. A base skill is never offered or granted again, even though it has left its slot.
- *(my call)* `MaxLevel` stays 5 for upgrades. Level 6 exists only through evolution, and `SkillInstance.Level` accepts 6 for evolved instances. With five pips, the cards and slots show all five filled plus the gold marker.

**`LevelUpFlow`:**
- Applying `Evolve` calls `SkillSystem.Replace(baseInstance, evolvedDefinition)`, which swaps the instance in place.
- `SkillSystem` raises a `Replaced(old, new)` event so views can follow.
- `GrantSkill` (developer tools) refuses evolved skills.

### 7.2 Views

**Prefabs:**
- **Blade Wave:** gets a `MeleeArcView` prefab, so the fan keeps showing.
- **Blade Halo:** gets a blade-view prefab that draws both rings.
- **Tempest:** needs no view.

**`StageRoot`:**
- It tracks the views it created per skill instance.
- On `Replaced`, it destroys the old instance's view and creates the new one from the evolved definition's prefab.
- The scene's basic-attack `MeleeArcView` unsubscribes when its skill is replaced. `ISkillView` gains a way to be torn down, or the scene view is simply deactivated.

### 7.3 Evolved forms

**Blade Wave:**
- `MeleeArcBehaviour` gains an optional wave: damage, speed (about 12/s), radius (about 0.6, × area), range (8, not scaled) and a look.
- On each swing it spawns one projectile along the swing direction with `MaxHits` = `int.MaxValue`, its damage × Might.
- Card lines: the swing's damage, cooldown, reach and angle, plus `stat.wave` "12".

**Tempest:**
- `GaleBladeBehaviour.Level` gains `Directions` (1 = forward, 2 = forward and backward, 4 = all four).
- The base table's `Backward` flag maps to 2, and the evolved asset uses 4. *(my call)* The field replaces `Backward`, and the Gale Blade asset's levels are re-entered.
- Card line `stat.projectiles` "4".

**Blade Halo:**
- `OrbitingBladesBehaviour` gains an optional outer ring: blades, damage, orbit, blade radius, and speed, which is negative to turn the opposite way.
- Both rings share the per-enemy hit interval, so an enemy touched by both rings is hit once per 0.5 s. *(my call)* The inner ring is checked first, so such an enemy takes the inner ring's damage.
- `Snapshot` reports both rings.
- Card lines: the inner ring's lines, plus `stat.outer_ring` "4 × 12".

### 7.4 Card, HUD and icons

- **Card:** gold colour, the evolved form's icon and name, the "Evolution" label, and all of the evolved form's stat lines.
- **HUD slot:** a small gold frame or star overlay is shown for level-6 skills.
- **Icons:** three new icons, drawn like the existing ones.
- **Strings:**
  - `levelup.evolution` "Evolution";
  - `skill.blade_wave` "Blade Wave", `skill.tempest` "Tempest", `skill.blade_halo` "Blade Halo";
  - `stat.wave` "Wave", `stat.outer_ring` "Outer ring".

### 7.5 Developer tools

- The Skills tab adds an "evolve-ready" button per evolvable skill, the basic attack included (it is not in the skill pool, so it gets its own button). The button brings the skill to level 5 and grants its paired passive, through the normal apply paths.
- *(my call)* Evolve-ready refuses when the skill or its passive cannot be added because their slots are full, and it does nothing for an evolved skill.
- The evolution itself is then offered on the next level-up.

### 7.6 Documentation

- **`GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`:**
  - three evolutions instead of two;
  - the pairs;
  - the evolved forms;
  - equal offer weight;
  - no upgrades after evolving;
  - one passive per skill.

  This closes their [Open] items on evolution.
- **`TECHNICAL_DESIGN.md`:**
  - Sections 7.6 and 7.7: the evolution data, the choice kind, replacement and views;
  - Section 7.9: the HUD marker;
  - Section 16: phase 3 now lists three evolutions;
  - Section 17: rulings, plus closing the Gale Blade and Orbiting Blades evolution rows.

## 8. Testing and verification

**EditMode tests, written first.**

**Eligibility:**
- the evolution is offered only at level 5 with the paired passive;
- it is not offered without the passive, below level 5, or for a skill with no evolved form;
- it is never offered again after evolving;
- with an eligible evolution, its probability equals the other candidates' (a seeded spread).

**Replacement:**
- the evolved skill takes the base skill's slot index in both the `Loadout` and the `SkillSystem`;
- the skill count is unchanged;
- `Replaced` fires once;
- an evolved skill reports level 6 and gets no upgrade cards.

**Blade Wave:**
- each swing spawns one wave along the swing direction;
- the wave hits every enemy on its path up to 8 units, each once;
- it does not hit beyond 8;
- its damage scales with Might, and its width with Expanse but not its range.

**Tempest:** fires four blades, at 0°, 90°, 180° and 270° from facing.

**Blade Halo:**
- the outer ring's blades sit at its orbit and turn the opposite way;
- an enemy touched by both rings in one frame is hit once.

**Developer tools:** evolve-ready brings the skill to level 5 and owns its passive; `GrantSkill` refuses an evolved skill.

**Completion:** all EditMode tests pass, the compile is clean, and the Unity Console is clean.

**A. Unity Editor manual tests:**
- for each of the three, use evolve-ready, level up until the evolution card appears, choose it, and confirm that:
  - the slot shows the new icon and marker;
  - the behaviour changes as described;
  - no further card is offered for it;
- the wave visibly passes through a crowd;
- Tempest fires in four directions;
- Blade Halo's two rings turn opposite ways.

**B. Android device:** the evolved visuals' readability and performance with all evolutions.

## 9. Left to the builder

- File names.
- The exact wave and outer-ring visuals and colours.
- The exact form of the HUD marker.
- How the scene's basic-attack view is retired on replacement.
- The icon drawings.
