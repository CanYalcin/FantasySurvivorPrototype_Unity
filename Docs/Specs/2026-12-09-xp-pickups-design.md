# XP Pickups — Design

**Status:** Approved (2026-12-09)
**Date:** 2026-12-09
**Branch:** `feature/xp-pickups`
**Phase:** Phase 2 (combat core), first of its two remaining slices. `TECHNICAL_DESIGN.md` Section 16.
**Rules:** `GAME_DESIGN_OVERVIEW.md` XP collection and Gameplay HUD; `PROTOTYPE_SCOPE.md` Section 5.15; `TECHNICAL_DESIGN.md` Sections 4, 5, 6, 7.8, 7.9 and 17.

## 1. Intent

Enemies can now die, but killing them gives nothing. This slice closes the core loop's reward half. Killed enemies drop XP pickups, the player collects them with a pickup radius, and XP fills a bar and raises the level. The level-up choice interface arrives in phase 3; until then, earned level-ups wait in a queue that phase 3 consumes. Building the XP bar and level now lets the collection feel be tested on the phone, and it is groundwork for phase 3.

The same slice moves the player's health bar above the character's head, places the XP bar along the top of the screen, and adds the run's typed event object (`RunEvents`).

## 2. Decisions made with the user (2026-12-09)

- **Two slices.** Phase 2's remaining work is split into two slices:
  - This slice: XP pickups, magnet, cap merging, `RunEvents`, XP bar and level.
  - Next slice: run timer, `PauseController`, pause button and a basic pause screen.
- **What XP does before phase 3 (option A).** The XP bar fills and the level rises, using a temporary XP curve whose values stay [Open]. Earned level-ups are queued, and the phase 3 choice interface consumes the queue.
- **Pickup representation (approach A).** Pooled pickup objects, following the `EnemySystem` pattern.
- **Death frame.** If the player dies from contact damage in tick step 3, the frame stops there and the run ends: no skill tick, no pickups, no death resolution. The death frame grants nothing and adds no newly white enemy. Enemies hit in the last frames before death can still stay white behind the defeat overlay; the user decided this is not a concern now and will be judged when real sprites and animations arrive. This closes the "kills in the defeat frame" follow-up row and narrows the "enemies stay white" row to that art-phase check (`TECHNICAL_DESIGN.md` Section 17).
- **Visuals during pause.** Visuals timed with `Time.time` freeze while `Time.timeScale` is 0. That follow-up row is closed only after the pause slice verifies it.
- **Pickup behaviour.** The user approved the behaviour in Section 7.2, including the proposed starting values.
- **HUD layout.** The user's research matches the genre's usual layout:
  - The **player health bar sits above the character's head** and follows the player. The top-left screen bar is removed.
  - The **XP bar spans the top of the safe area**, with the level text at its right end.
  - The **developer overlay moves down below the XP bar**; the HUD is not shortened to make room for it.
- **Calls I made, which the user approved:**
  - The Core run-progress model is named `RunState`, as in `TECHNICAL_DESIGN.md`. The existing `RunState` enum (Playing/Ended) is renamed `RunPhase`.
  - The pickup radius is an Inspector value until the player stats model (StatBlock) arrives in phase 3.
  - `RunEvents` starts with only `EnemyKilled` and `LevelGained`.
  - The developer panel gains a "+XP" button.

## 3. Goals

1. Every enemy killed by the player drops one XP pickup at its death position, worth its definition's XP reward.
2. Pickups inside the pickup radius fly to the player, faster than the player can run, and are collected on arrival.
3. Collected XP raises the level by the XP curve. Several levels can be gained at once; each raises `LevelGained` and adds one pending level-up.
4. The number of active pickups stays near a soft cap by merging distant, off-screen pickups. XP is never lost.
5. The HUD shows the XP bar and level at the top, and the health bar above the player.

## 4. Non-goals

- The level-up choice interface, `LevelUpService`, skills, passives and StatBlock (phase 3).
- Run timer, `PauseController`, pause button and pause screen (next slice).
- Enemy Gold, the Run Gold counter, health pickups and the magnet item (later phases; the magnet item is [Deferred]).
- Distant-enemy removal (phase 4). When it arrives it must produce no pickup, which this design keeps possible: only deaths resolved in step 7 drop pickups.
- Final pickup art, effects and sounds.

## 5. Anti-goals

- XP that disappears: an off-screen pickup is deleted, or merging loses value.
- A merge pass that causes frame spikes, scanning every pair of pickups in one frame.
- Pickups that cannot catch a fleeing player.
- A health bar hidden by the crowd around the player.
- Per-frame allocations in the pickup, XP or HUD paths.

## 6. Approaches

| Approach | Trade-off |
|---|---|
| **A. Pooled pickup objects, ticked centrally by `PickupSystem` (chosen)** | Reuses the `EnemySystem` pattern and its tests: a registry, pooling, deferred despawn. The soft cap keeps the count at a few hundred, which sprite batching handles comfortably. Effects are easy to add in phase 7. |
| B. No objects: data arrays drawn with instanced rendering | Faster with thousands of pickups. It needs a new rendering path, separate tests, and extra work for effects; the cap makes the gain unnecessary. |
| C. No pickups: XP granted directly on kill | Rejected. It removes the collect-and-position risk/reward that the design documents require. |

## 7. Design

### 7.1 Run progress (Core, test-first)

- **`RunState`** (Core, plain C#): the run's progress. It holds `Level` (starts at 1), `Xp` (XP inside the current level), `XpToNextLevel`, and `PendingLevelUps`.
  - `AddXp(int amount)` returns the number of levels gained. It carries surplus XP across level boundaries and can gain several levels at once. A non-positive amount does nothing.
  - Run Gold joins this model in phase 4.
- **XP curve:** XP needed to go from level *n* to *n + 1* = `base + growth × (n − 1)`. Temporary values: base 5, growth 3, so the steps are 5, 8, 11, … The values stay [Open].
  - The curve's parameters live in a new **`EconomyConfig`** asset (Core ScriptableObject), as `TECHNICAL_DESIGN.md` Section 8 plans. The curve itself is a pure function covered by tests.
- **Rename:** the enum `RunState` (Playing/Ended) in `RunController.cs` becomes `RunPhase`, and `RunController.State` becomes `RunController.Phase`.

### 7.2 Pickups

- **`EnemyDefinition`** gains an XP reward (integer, default 1; Chaser 1).
- **`PickupSystem`** (Runtime, owned by `RunSession`) owns pooled XP pickups: spawn, registry, central tick, and deferred despawn. It mirrors `EnemySystem`. Each pickup holds its XP value and whether it is being pulled.
- **Drop:** in tick step 7, every dead enemy:
  - raises `RunEvents.EnemyKilled` with its definition and position;
  - spawns one pickup worth the definition's XP reward at that position;
  - is then removed.
- **Magnet:**
  - A pickup inside the pickup radius (start 1.5 world units) starts flying toward the player and keeps flying until collected, even if the player leaves the radius.
  - Its speed starts at the player's move speed and accelerates to a maximum of 12 units/s. The player's speed is 5, so a pulled pickup always catches a fleeing player. Acceleration is left to the builder (Section 9).
- **Collection:** a pickup within 0.3 units of the player is collected. Its XP goes to `RunState.AddXp`. Each level gained raises `RunEvents.LevelGained(newLevel)`, and the pickup is despawned.
- **Cap and merging** (`TECHNICAL_DESIGN.md` Section 7.8):
  - Starting values, all [Open]: soft cap 300 active pickups, merge distance 10 units, merge radius 1.5 units.
  - While the cap is exceeded, `PickupSystem` performs at most 4 merges per frame. It also examines at most a fixed number of candidates per frame (builder's choice, for example 16), resuming where the previous frame stopped, so the cost per frame is bounded.
  - A **candidate** is a pickup that is outside the camera's visible area, farther than the merge distance from the player, and not being pulled.
  - A candidate merges into another candidate within the merge radius. The receiver keeps its position and gains the combined XP; the donor is despawned.
  - If no merge is possible, the cap is exceeded. Pickups are never deleted for distance or count.
- **Visual tiers:** a pickup's colour and size follow its XP value, for example 1–4, 5–19 and 20 or more. The thresholds and colours are placeholders.
- **Drawing order:** pickups draw below enemies and above the background.
- **Pool reuse:** a reused pickup starts with its new value, not pulled, and its tier set.
- **Camera bounds:** the visible area comes from the orthographic camera each frame and is passed in through the pickup tick context.

### 7.3 Run events

- **`RunEvents`** (Runtime, plain C#) is created by `StageRoot` for each run and passed to the systems that raise or need it. It is not static.
- Events in this slice:
  - `EnemyKilled(EnemyDefinition definition, Vector2 position)`
  - `LevelGained(int newLevel)`
- Further events (`PlayerDamaged`, `BossSpawned`, `RunEnded`, …) are added when a listener needs them. `PlayerHealth` keeps its own events for now.

### 7.4 Tick order

`RunSession` ticks in this order:

| Step | What runs |
|---|---|
| 2 | Player movement and regeneration |
| 3 | Enemies and contact damage. **If the player is dead after this step, the run ends and the frame stops.** |
| 4 | Skills |
| 6 | Pickups: magnet, collection, merging |
| 7 | Resolution: `EnemyKilled`, pickup drops, dead enemies removed |
| 8 | Run checks |

Step 5 (projectiles) stays empty.

A pickup dropped in step 7 is first ticked on the next frame.

### 7.5 HUD

- **Health bar above the head:**
  - A small world-space bar that follows the player: a background and a fill, drawn above enemies so the crowd never hides it.
  - Always visible; bar only, without a number.
  - It replaces the screen-space `HealthBar`, which is removed. Its rule stays: it updates when health changes visibly, never every frame (steps under 0.5% from regeneration are skipped; empty and full are shown exactly).
  - The low-health edge tint and the hit tint stay unchanged.
- **XP bar:**
  - A bar spanning the full width of the safe area at the top, with the level number in large bold text at its right end. After the device test the user found "Lv 4" too small; the bar was made taller and the level shown as a large number, as in comparable mobile survivor-likes.
  - It updates on XP and level changes, never every frame. The text uses the allocation-free TextMeshPro `SetText` overloads.
  - At the start of the run it shows level 1 and an empty bar.

### 7.6 Developer tools

- **Placement:** the overlay's top inset grows by the XP bar's height, so the collapsed FPS box and the expanded panel sit below the XP bar in both orientations. Touch targets stay at least 48 dp.
- **New row:** a level and XP readout (`Lv 3  XP 4/11  pending 2`) and a "+XP 10" button that adds XP through the same path as collected pickups, so the bar, the level text and `LevelGained` work exactly as they do for collected XP.
- **Cap and merge check (my call, from the design review):**
  - A pickup readout (`Pickups 312  dropped 1450 XP`): the active count and the total XP put into pickups this run.
  - A "Spawn 50 pickups" button: 50 pickups worth 1 XP each at random points just outside the camera's view, through the normal pickup spawn path.
  - "Clear Enemies" stays a plain despawn and drops nothing.

### 7.7 Documentation

- **`GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`:**
  - HUD layout: the player health bar is above the character; the XP bar and level are at the top of the screen. The rest of the layout stays [Open].
  - Until the phase 3 level-up interface exists, gained levels are queued.
- **`TECHNICAL_DESIGN.md`:**
  - Section 6: tick order with the death-frame stop.
  - Section 7.8: starting pickup values, all [Open].
  - Section 7.9: HUD placement.
  - The `RunPhase` rename.
  - Section 17: close the "kills in the defeat frame" row; move the "enemies stay white" row to the art phase (sprites and animations); keep the pause row until the pause slice verifies it; add this slice's rulings and deferred findings.

## 8. Testing and verification

**EditMode tests, written first:**
- **XP curve:** steps 5, 8, 11 for levels 1–3 with base 5 and growth 3.
- **`RunState.AddXp`:**
  - a gain below the threshold;
  - an exact threshold (level up, 0 XP left);
  - surplus carried over;
  - several levels from one large gain;
  - a non-positive amount ignored;
  - pending level-ups counting each level gained.
- **Drops:** a kill in step 7 spawns one pickup worth the XP reward at the death position and raises `EnemyKilled`. Several kills in one frame drop one pickup each.
- **Death frame:** when contact damage kills the player in step 3:
  - the skill does not swing;
  - no pickup is dropped;
  - no XP is added;
  - the run ends.
- **Magnet:**
  - A pickup inside the radius starts moving toward the player; one outside it stays.
  - A pulled pickup keeps moving after the player leaves the radius.
  - A pulled pickup catches a player moving away at 5 units/s.
- **Collection:** reaching the player adds the XP, raises `LevelGained` per level gained, and despawns the pickup.
- **Merging:**
  - The total XP is preserved.
  - Only candidates merge: on-screen, near or pulled pickups never do.
  - No more than 4 merges happen per frame.
  - Nothing merges while the count is at or below the cap.
  - With no candidate pair, nothing is deleted.
- **Pool reuse:** a reused pickup is not pulled and has its new value.
- **HUD:** the health bar update rule keeps its existing tests, adapted to the world-space bar. The XP bar fill and level text follow `RunState` changes.

**Completion:** all EditMode tests pass, the compile is clean, and the Unity Console is clean.

**A. Unity Editor manual tests:**
- Killed Chasers drop pickups. Walking near them pulls them in; the XP bar fills and the level text rises.
- "+XP 10" levels up correctly.
- The health bar sits above the player and stays visible in a crowd.
- The developer overlay sits below the XP bar in both orientations.
- Pressing "Spawn 50 pickups" repeatedly and moving away: the pickup count settles near the cap as distant pickups merge into higher tiers; walking back and collecting them, the total XP gained matches the "dropped" total.

**B. Android device test:** recommended, to judge the collection feel, the pickup radius and the HUD placement on the phone. The phone is connected.

## 9. Left to the builder

- Exact file and folder names within the existing layout.
- The pickup acceleration curve, within "starts at the player's speed, max 12 units/s, always catches a fleeing player".
- The per-frame candidate budget for merging, and how the search resumes across frames.
- How dead enemies are handed from `EnemySystem` to step 7: a callback, an event, or a list the session iterates. It must allocate nothing per frame.
- Placeholder pickup sprites, colours, sizes and tier thresholds; the sizes of the health bar and the XP bar.
- Whether `EconomyConfig` reaches `StageRoot` by serialized reference or through the content catalog.
