# Spawning, Pressure and Kill Rewards — Design (Phase 4a)

**Status:** Approved (2026-12-11)
**Date:** 2026-12-11
**Branch:** `feature/spawning`
**Phase:** Phase 4, encounters and run end. Slices: **4a this slice**; 4b enemy variety; 4c bosses, elites and victory; 4d run end, save and results.
**Rules:**
- `PROTOTYPE_SCOPE.md`: Sections 5.3 (health pickups), 5.8 (pacing), 5.13 (Gold).
- `TECHNICAL_DESIGN.md`: Sections 6 (tick order), 7.4, 7.5, 7.8, 15 and 17.

## 1. Intent

Until now enemies only appear through developer buttons. This slice makes a run play itself: enemies arrive from the stage's schedule, and pressure rises over the 15 minutes with tension-and-release beats. Kills now pay Gold, and sometimes drop health.

It is the foundation of phase 4's gate question: is the core loop enjoyable over a full run?

## 2. Decisions made with the user (2026-12-11)

**Pressure model:** a steady rise, plus **swarm bursts** and **short breathers**. A steady rise alone would turn boring quickly. The research and its sources are in the conversation record.

**Spawning** ([Open] starting values):
- **Minute table:** each minute of the stage has a **target number of living enemies**, from 15 at 0:00 up to about 100 at 14:00. After the last minute, the last value holds.
- **Refill:** when fewer enemies are alive than the target, the director refills toward it at up to **10 enemies per second**, so enemies never pop in all at once.
- **Cap:** normal refill keeps the count at or below **150 living enemies**.
  - Swarms are "half counted" (user decision): a swarm always spawns in full, even with the cap reached.
  - Normal refill then waits until the total, swarm included, is back below the cap and below the target.
  - In the worst case about 180 enemies are briefly alive; the device test checks this.
- **Placement:** enemies spawn just outside the camera's view, inside the play area and clear of obstacles, through the existing `StageWorld.FindSpawnPoint`.

**Swarms:**

| Kind | When | What |
|---|---|---|
| **Ring** | 2:00, 6:00, 11:00 | 24 enemies placed around the player, just off-screen |
| **Stampede** | 4:00, 8:30, 13:00 | 30 enemies in a tight cluster arriving from one random side |

- Both use the Chaser for now; nothing new moves differently.
- **User's note for 4b:** once new enemy types exist, stampedes will use fast, fragile enemies and rings slow, tough ones.

**Breathers:** for **12 s** after each swarm and after the 5:00 and 10:00 thresholds, the target count is halved.

**Strength thresholds** (the user's idea): enemies spawned after each threshold are stronger.

| From | Health | Contact damage |
|---|---|---|
| 5:00 | ×1.6 | ×1.25 |
| 10:00 | ×2.5 | ×1.5 |
| 15:00 | ×4 | ×1.75 |

- In this slice they follow the clock. In 4c the mini-bosses and the boss arrive at the same moments.
- Enemies already alive keep their stats.

**Gold:**
- Each enemy type has its own **Gold chance and amount**. The Chaser has a 10% chance of 1 Gold.
- Gold goes straight to Run Gold and the HUD counter, with no pickup.
- The "no ordinary Gold after the stage boss spawns" rule comes with the boss in 4c.

**Health pickups:**
- Ordinary enemies drop one with a chance set per enemy type, 1% for the Chaser.
- It restores **15% of maximum health**; healing at full health is wasted, but the pickup is still collected.
- It is a red orb pulled by the magnet like XP, but it never merges.

**Distant enemies:** an ordinary enemy that is off-screen and more than **18 units** from the player is removed without rewards, as already agreed in Section 7.5. The refill then replaces it.

**Elites → 4c:** elites arrive in 4c as the **bodyguards** of the mini-boss and the boss.

**Future level design (user's idea):** a previous stage boss's bodyguards become the next stage's ordinary enemies, giving a sense of story progression and rising difficulty. This is recorded for the full game, not built now.

**Developer tools:** a new **Spawn** tab with:
- a readout of the run time, the target and active counts, the next swarm and the current threshold;
- a **"+1 min"** button that jumps the run time, so swarms and thresholds can be tested without waiting;
- *(my call)* a **spawning on/off** toggle, so skills can still be tested on hand-spawned enemies.

## 2a. Revised after the user's test (2026-12-11, approved)

- **Strength per minute:** strengthening only at 5:00 and 10:00 left minutes 2–5 and 7–15 too easy.
  - Each minute now has its own health and contact-damage multiplier, with bigger steps at the 5:00 and 10:00 boss moments.
  - Health: 1.0, 1.1, 1.25, 1.4, 1.55, **2.0**, 2.2, 2.4, 2.6, 2.8, **3.4**, 3.7, 4.0, 4.3, 4.6, **5.0** from 15:00.
  - Damage: 1.0, 1.0, 1.05, 1.1, 1.15, **1.3**, 1.35, 1.4, 1.45, 1.5, **1.65**, 1.7, 1.75, 1.8, 1.85, **2.0**.
  - The 5:00 and 10:00 breathers stay.
- **Health-drop chance:** halved, from 1% to **0.5%** for the Chaser.
- **Developer overlay:** the Progress tab's buttons get their own row, so the tab fits a portrait screen.

## 3. Goals

1. A run plays itself, with a rising crowd, the swarm beats and breathers, and the thresholds.
2. Kills grant Gold and occasionally health, as specified.
3. Distant enemies are culled and replaced, so the crowd stays around the player.
4. The pacing can be inspected and fast-forwarded in the Editor and on the device.

## 4. Non-goals

- New enemy types (4b).
- Bosses, elites, victory and the post-boss Gold rule (4c).
- Saving Gold and results (4d).
- An adaptive director, which was rejected as hard to tune and test.
- Spawn-direction opening (an optional idea, not taken).
- Balance tuning beyond starting values.

## 5. Anti-goals

- Enemies popping in visibly on screen.
- Enemies spawning inside obstacles or outside the play area.
- Refill floods that stall a frame.
- Rewards from culled enemies.
- Per-frame allocations.
- Swarms or thresholds firing twice, or being skipped, during normal play.

## 6. Approaches

There is one sensible way, the one `TECHNICAL_DESIGN.md` Section 7.5 already describes:
- the schedule is plain data on `StageDefinition`;
- the scheduling rules are pure functions in `Game.Core`, test-first;
- a Runtime `SpawnDirector`, owned by `RunSession`, spawns through `EnemySystem`.

| Rejected alternative | Why |
|---|---|
| Hand-scripted timeline objects in the scene | Not data-driven; hard to test or reuse for later stages. |
| An adaptive director | See the non-goals. |

## 7. Design

### 7.1 Data (Core, on `StageDefinition`)

**Spawn entries:**
- Each entry has an enemy definition, a time window and a weight.
- When an ordinary enemy is spawned, one entry active at the current time is picked by weight.
- This slice has one entry: Chaser, the whole run, weight 1.

**Values:**
- `TargetAlivePerMinute`: an int array, starting 15, 22, 29, 36, 43 / 50, 56, 62, 68, 74 / 80, 85, 90, 95, 100.
- `RefillPerSecond` 10; `MaxAlive` 150.
- **Swarm events:** time, kind (`Ring` or `Stampede`), count, and an enemy definition (the Chaser for now).
- **Breather:** seconds 12, target factor 0.5.
- **Thresholds:** time, health multiplier, damage multiplier.
- `DespawnDistance` 18.

### 7.2 Rules (Core, test-first)

`SpawnSchedule` gives, for a run time:
- the target count, with any active breather applied;
- the threshold multipliers in force;
- the swarm events due since the last check, each exactly once;
- a weighted enemy pick.

### 7.3 SpawnDirector (Runtime)

**Placement in the tick:** `SpawnDirector` is owned by `RunSession` and runs after step 7, the resolution of kills, so the refill sees this frame's deaths.

**Each tick:**
- **Distant cull:** ordinary enemies that are off-screen and beyond `DespawnDistance` are removed without rewards (step 8, squared distances).
- **Swarms:** any swarm that is due is fired.
- **Refill:** the director spawns up to `RefillPerSecond × dt` enemies (with the fraction accumulated) while the count is below the target and below the cap.

**Every spawn:**
- passes the current threshold's multipliers to `EnemySystem.Spawn`;
- needs a damage multiplier, which `Enemy` stores and applies to contact damage.

**Swarm placement:**
- **Ring:** `count` points evenly around the player, just outside the view's half-diagonal, each resolved into the play area and clear of obstacles. A point that cannot be placed is dropped.
- **Stampede:** a random side of the view; `count` points scattered in a tight band just outside that edge, resolved the same way.

### 7.3a Details settled for the builder *(my calls)*

- **Targets:** each minute's target holds for that whole minute; there is no blending between minutes.
- **Swarm counting:** swarms count toward the living total, so refill waits while the total is at or above the target or the cap. A swarm itself is never cut by the cap (user decision).
- **Breathers:** a breather starts at the event's scheduled time.
  - After a swarm, the extra enemies already keep the count above the target, so the breather mainly takes effect once the player clears the swarm quickly.
  - After the 5:00 and 10:00 thresholds, it acts as a 12-second pause in refill.
  - Tuned in playtesting. The user notes that the breathers are when the mini-bosses and elites will be fought, so they should not become easy; 4c may switch breathers to start when a boss dies instead.
- **Spawning off** (developer toggle only, never in normal play): no refill, no swarms and no cull, so hand-spawned test enemies are not removed when the player walks away. Confirmed with the user.
- **Play-area edge:** near the edge, swarm points use the same mirroring as `FindSpawnPoint`, so they neither appear on screen nor get skipped.
- **Cull distance against the view:** the camera shows 10 units across its short side, so the view's half-diagonal is about 12 units on a 20:9 phone. Fresh spawns therefore start inside the 18-unit cull distance and are never culled straight away.

### 7.4 Rewards

**On kill** (`RunSession`, step 7, in the existing kill handler):
- Roll the enemy type's Gold chance, then add its Gold amount to Run Gold.
- Roll its health-drop chance, then spawn a health pickup at the enemy's position.
- Rolls use the run's random source.

**Health pickups:**
- `PickupSystem` gains a pickup kind: XP or Health.
- Health pickups are magnet-pulled like XP, never merge, never count toward XP, and look different (red, a little larger).
- Collecting one heals 15% of maximum health through `PlayerHealth.Heal`.
- The heal fraction lives in `EconomyConfig`.

### 7.5 Developer tools

**The Spawn tab:**
- shows the run time, target, active count, cap, the next swarm with its time, and the threshold in force;
- offers "+1 min" and "Spawning on/off".

**"+1 min":** advances the run time through a developer method on `RunSession`. Events that become due fire on the following ticks, at most one per tick, so none is lost.

### 7.6 Documentation

- **`GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`:**
  - the pressure model, with values [Open];
  - the Gold model per enemy type;
  - health-pickup values;
  - elites as boss bodyguards (4c);
  - the future-level bodyguard idea, as [Deferred].
- **`TECHNICAL_DESIGN.md`:**
  - Section 6: the tick order, with spawning after step 7 and the cull in step 8;
  - Sections 7.4 and 7.5: the director and the data;
  - Section 7.8: health pickups;
  - Section 15: the developer tab;
  - Section 17: rulings and deferred findings.

## 8. Testing and verification

**EditMode tests, written first.**

**Schedule:**
- the target follows the minute table and holds after it;
- a breather halves it for 12 s after a swarm or a threshold;
- each swarm fires exactly once, including across a time skip;
- the thresholds apply from their times;
- the weighted pick respects the time windows.

**Director:**
- it refills toward the target without exceeding the per-second rate or the cap;
- a swarm spawns in full even at the cap, and refill waits until the total is below the cap;
- spawned enemies get the threshold multipliers;
- a ring places its enemies around the player outside the view;
- a stampede comes from one side;
- distant off-screen ordinary enemies are culled without XP, Gold or `EnemyKilled`;
- on-screen enemies are never culled.

**Rewards:**
- Gold chance 1 adds the amount and chance 0 adds nothing;
- a health pickup heals 15% when collected, also at full health (wasted);
- health pickups never merge and give no XP.

**Allocations:** the director's tick allocates nothing once warm.

**Completion:** all EditMode tests pass, the compile is clean, and the Unity Console is clean.

**A. Unity Editor manual tests:**
- watch the first minutes rise;
- use "+1 min" to see a ring, a stampede, the breathers and the thresholds (tougher enemies);
- see Gold tick up and a health orb heal;
- check that enemies never appear on screen or inside obstacles.

**B. Android device:**
- a long run, or several "+1 min" jumps up to 100+ enemies, checking the frame rate in both orientations;
- the readability of swarms and health orbs.

## 9. Left to the builder

- File and type names.
- The health-orb look.
- The exact stampede band shape.
- How the per-second refill fraction is accumulated.
- Where exactly the cull runs in step 8.
