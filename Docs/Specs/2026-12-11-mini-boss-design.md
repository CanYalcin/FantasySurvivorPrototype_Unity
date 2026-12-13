# Mini-Boss and Boss Framework — Design (Phase 4c-1)

**Status:** Approved (2026-12-11); implemented. After the user's test (2026-12-13), falling meteors replaced the shockwave, the slam grew to radius 4 with a 1.4 s warning, and a far boss returns ahead of a running player; the design documents hold the current values
**Date:** 2026-12-11
**Branch:** `feature/mini-boss`
**Phase:** Phase 4. Slices:
- 4a spawning (done);
- 4b enemy variety (done);
- **4c-1, this slice:** the mini-boss and the boss framework;
- 4c-2: the stage boss, elites as bodyguards, the exploder and victory;
- 4d: run end, save and results.

**Rules this builds on:**
- `GAME_DESIGN_OVERVIEW.md`, Sections 3, 7 and 8.
- `PROTOTYPE_SCOPE.md`, Sections 5.7, 5.8 and 5.15.
- `TECHNICAL_DESIGN.md`, Sections 6, 7.4, 7.5 and 17.

## 1. Intent

The run has no climax yet. This slice adds the first one: a mini-boss at 5:00 that returns, stronger, at 10:00. It also builds everything every boss needs, so that 4c-2 only adds content:
- the boss schedule;
- living-boss tracking;
- relocation of a boss left far behind;
- a health bar over each boss;
- off-screen boss arrows;
- ground hazards;
- status resistances;
- one pool per enemy prefab.

**The user's references:** they liked the bosses in *Jotunnslayer: Hordes of Hel*. Those are big bosses with learnable patterns and red ground warnings, and the horde keeps attacking during the fight.

**Research** (summarised and approved by the user on 2026-12-11).

Players love:
- readable, telegraphed patterns;
- a recovery window to hit back;
- a distinct identity for each boss;
- the boss as a payoff.

Players hate, as bad design rather than difficulty:
- damage sponges;
- untelegraphed or off-screen attacks;
- long invulnerable phases;
- forced arenas;
- bosses that melee builds cannot approach;
- endless pressure with no respite.

## 2. Decisions made with the user (2026-12-11)

**Split.** Phase 4c is split into 4c-1 (this slice) and 4c-2 (stage boss, elites, exploder, victory). The victory condition moves to 4c-2, because it needs the stage boss. 4c-1 builds the tracking it will read.

**Boss rules:**
- No invulnerable phases.
- Every attack is telegraphed for at least about 0.8 s.
- A boss starts an attack only while it is on screen.
- Every big attack is followed by a recovery window in which the boss stands still and can be hit, also with the melee basic attack.
- No forced arena.
- Target fight length: 45–90 s with an average build. Health is tuned to that.
- The player has no dash, so every attack must be escapable on foot. Telegraph sizes and timings are set against the player's speed of 5 units per second.

**Mini-boss moves.** It is a big, slow brute that cycles three moves:
1. **Slam:** a red circle around itself, then damage inside it. It punishes standing next to it, and a recovery window follows.
2. **Charge:** a wide warning lane, then a dash along it. This is the 4b charger mechanic, scaled up.
3. **Shockwave:** an expanding ring.

**Second appearance (10:00).** The same archetype and the same moves. It is strengthened only by the minute's health and damage multipliers, which give about ×1.5 health over 5:00. No extra multiplier. If needed after testing, attack frequency may rise; the design documents allow this.

**Status resistances.** Each enemy definition gets a stun resistance and a slow resistance (multipliers):
- Ordinary enemies keep 1 for both: no change.
- Bosses: stun 0, which makes them immune. Tremor still damages them, but a stun would freeze the boss's whole behaviour and allow a stun-lock. Slow 0.5: Icicle Shard still matters, but the boss never crawls.

**Health bar.** Each boss carries its own bar above its head. A single HUD bar would not work with two bosses alive at once.

**Off-screen arrows.** Each off-screen living boss gets an arrow at the screen edge, pointing at it:
- mini-boss: an orange close to red, normal size;
- stage boss (4c-2): red and larger.

**Breathers.** The clock breathers at 5:00 and 10:00 are removed. A boss kill starts the 12 s breather instead: the boss is the peak of tension, and the rest comes after it. Swarm breathers are unchanged.

**One pool per enemy prefab** (after research, approved by the user):
- **Prefab field:** an `EnemyDefinition` may name its own prefab. When it names none, it uses the shared `Enemy` prefab.
- **Pools:** `EnemySystem` keeps one pool per prefab. There is still a single active registry, so targeting, skills and collision are unchanged.
- **Mini-boss prefab:** a **prefab variant** of `Enemy.prefab` that also carries the health bar. Ordinary enemies carry nothing extra.
- **Later:** this is the structure the art phase needs. Each creature gets its own variant, with its sprite, animation and size. Crowd enemies can then use a light sprite-flipbook animator, and bosses can use an Animator.
- Variants inherit every later change to the base prefab.

**Rewards.** The values are proposals and stay [Open]:
- a guaranteed health pickup (the agreed "more reliable health pickup");
- 30 XP;
- a 100% chance of 10 Gold.

The existing per-definition reward fields already express this, so no new code is needed.

**Developer tools.** The Enemies tab gets a "Spawn Mini-boss" button. It spawns through the same path as the schedule, so the boss is registered with the tracker.

**Area hits reach the target's edge** (user decision after the builder check):
- **The rule:** the melee arc, Tremor and projectile explosions add the target's collision radius to their reach, as projectiles and Orbiting Blades already do.
- **Why:** without it, a melee player could hit the 1.1-radius mini-boss only from a 0.4-unit band inside its contact range.
- **Keeping today's feel:** every one of those reaches drops by the Chaser's radius (0.4), so against Chasers nothing changes:

  | Skill | Reach now | Reach after |
  |---|---|---|
  | Basic attack, levels 1–4 | 2.0 | 1.6 |
  | Basic attack, level 5 | 2.4 | 2.0 |
  | Twin Slash | 2.2 | 1.8 |
  | Tremor, levels 1–2 | 2.5 | 2.1 |
  | Tremor, levels 3–4 | 3.0 | 2.6 |
  | Tremor, level 5 | 3.5 | 3.1 |
  | Fireball explosion, level 5 | 1.2 | 0.8 |

  The arc and the Tremor ring are drawn at the new reach, so an enemy whose edge the drawing touches is hit. Against the mini-boss, the basic attack reaches 1.6 + 1.1 = 2.7 units from its centre, beyond its contact range of 1.6.

**Builder-check rulings** (my calls, approved by the user):
- **Hazards and their owner:** a hazard can be cancelled when its owner dies. The mini-boss's slam and shockwave are cancelled with it, so nothing lands during the payoff and the breather. The 4c-2 exploder's blast will not be cancelled: it must outlive the exploder.
- **Shockwave recovery:** the shockwave gets a short recovery (0.6 s), so every big attack is followed by a hit window. The 2.5 s between attacks counts from the end of each recovery.
- **Escorts:** the mini-boss encounters will get elite bodyguards in 4c-2 (`PROTOTYPE_SCOPE.md` 5.8). The boss event gains its escort fields then, and the mini-boss's health is reviewed once escorts exist.
- **Hazard damage:** slam and shockwave damage scale with the minute's damage multiplier, like contact damage and shots.
- **Population:** bosses are not counted toward the refill target.

## 3. Goals

1. A mini-boss appears at 5:00 and at 10:00. It is readable, fair on foot and beatable in about 45–90 s.
2. A boss is never lost: one left far behind is brought back off-screen near the player, and its arrow always shows where it is.
3. The framework (schedule, tracking, hazards, resistances, prefab pools, bars and arrows) serves the stage boss and elites in 4c-2 without rework.
4. Ordinary enemies pay nothing for bosses: no extra children and no extra per-frame work.

## 4. Non-goals

- The stage boss, elites, the exploder, victory, and the end of ordinary Gold after the stage boss (all 4c-2).
- The Results screen (4d).
- Boss pathfinding (still [Deferred]).
- Real art, animation and a sprite animator (phase 7).
- A boss arrival banner or music.

## 5. Anti-goals

- **An attack you cannot escape on foot,** or one that starts off screen.
- **A stun-locked boss,** or a boss that cannot be hit.
- **A boss hazard that hits after the run ended,** or a boss death that grants rewards on the death frame.
- **A boss that disappears** through culling or ends up stuck far away.
- **Per-frame allocations,** or a cost for ordinary enemies.

## 6. Approaches

| Approach | Verdict |
|---|---|
| **Boss = an ordinary `Enemy`** with its own behaviour asset and a role on its definition | **Chosen.** Every skill, status and collision rule works unchanged. `TECHNICAL_DESIGN.md` Section 7.4 already plans this |
| A separate boss system | Rejected: it would rewire every skill and status a second time |
| **A ground-hazard system** (pooled, beside the enemy shots): "strike this circle after N s", "expanding ring" | **Chosen.** The stage boss's markers at the player's position and the exploder reuse it, the boss behaviour stays a plain state machine, and it is testable alone |
| Hazards drawn and resolved inside the boss behaviour | Rejected: anything detached from the boss would need a rewrite in 4c-2 |
| **Prefab per definition + one pool per prefab;** the bar is a child of the boss variant | **Chosen** (user, after research) |
| A hidden bar child on the shared prefab | Rejected: every pooled enemy would carry a boss feature |
| A separate pool of bars following the bosses | Rejected: superseded by the per-prefab pools; it needs attach and follow logic that a child does not |

## 7. Design

### 7.1 Data

**`EnemyDefinition` (Core) gains:**
- `Role` (`EnemyRole`: `Ordinary`, `MiniBoss`, `StageBoss`). Default `Ordinary`.
- `Prefab`, an optional `Enemy` reference. Null uses the default prefab. This is a Runtime type, so the field is a plain `GameObject`/`Component` reference checked at runtime; the builder may choose the form that respects Core ← Runtime.
- `StunResistance` and `SlowResistance`, multipliers with default 1:
  - a stun's duration is multiplied by `StunResistance`, so 0 ignores the stun;
  - a slow's strength (the slowed fraction) is multiplied by `SlowResistance`.

**`SpawnSettings` (Core) gains `Bosses`:** an array of `{ TimeSeconds, Enemy }`, sorted.
- Stage01 lists the mini-boss at 300 and 600.
- 4c-2 adds the stage boss at `BossTime` (900).
- Stage01's `Breathers` becomes empty. A boss kill starts a breather instead (Section 7.6).

### 7.2 Enemy pools

**`EnemySystem`:**
- It takes the default prefab, as today, and keeps one `ObjectPool<Enemy>` per prefab, created on first use.
- Each spawned `Enemy` remembers the pool it came from and returns to it.
- The active registry, its iteration order, swap-remove and the deferred removal are unchanged.
- No allocation once the pools are warm.

### 7.3 Boss tracking

**A `BossTracker` (Runtime), owned by `RunSession`:**
- **What it keeps:** the list of living bosses, and counts of bosses spawned and defeated by role (4c-2's victory reads these).
- **Updates:** a boss is added when spawned. It is removed when killed (through the kill handler) or despawned (only the developer Clear button; bosses are never culled).
- **Boss kill:** it starts the boss breather (Section 7.6).

### 7.4 Boss spawning and relocation

**Spawning.** `SpawnDirector` fires each due boss event once, also across a time skip, like swarms:
- The boss spawns at an off-screen point found with the existing `FindSpawnPoint`.
- It gets the minute's multipliers and is registered with the tracker.
- Bosses ignore the cap and are never culled.

**Relocation.** In the cull step, a boss that is off screen and farther than 22 units (`RelocationDistance` in `SpawnSettings`; [Open]) is moved to a new off-screen point near the player. Its health and behaviour state are kept.
- A boss that far cannot be mid-attack: attacks start on screen, and the longest move covers 8 units. So relocation needs no attack guard.

### 7.5 Ground hazards

**`EnemyHazardSystem` (Runtime):**
- **Ownership and tick:** owned by `RunSession` and ticked with the enemy shots, right after the enemy tick and before the death check. So a hazard that kills ends the frame (Section 6), and nothing ticks after the run ends.
- **Pooling:** hazards are pooled and allocate nothing once warm.

**Hazard kinds:**

| Kind | Telegraph | Hit |
|---|---|---|
| **Circle strike** `(centre, radius, delay, damage, owner)` | A red, translucent disc whose fill rises over the delay, with an outline | Once, at the end of the delay, if the player's centre is within radius + the player's radius. A short flash, then despawn |
| **Ring wave** `(centre, maxRadius, speed, thickness, damage, owner)` | The boss behaviour's wind-up; the ring itself is visible as it grows | Once per ring, when the player's centre is inside the band (radius ± (thickness/2 + player radius)) during a tick |

**Ring wave details:**
- The band grows about 0.06 units per frame at 60 fps, which is narrower than the band, so it does not tunnel.
- **How to avoid it on foot (my call, Section 9):** the wave expands at 3.5 units per second, slower than the player's 5, and stops at 7 units. The player can outrun it. Its damage is deliberately small, so walking through it is a fair choice. A ring with gaps would need a new segmented-ring mesh, and walking through a moving band can never be fully avoided without a dash.

**Owner:** an optional owner enemy. A hazard whose owner dies or despawns is removed without hitting (Section 2).

**Developer Clear** also clears hazards.

### 7.6 Breather on a boss kill

- `SpawnSchedule` (Core) accepts breather starts recorded at runtime, beside the swarm and table breathers. The builder decides the exact form, for example a single "breather until" time the director passes in.
- A boss kill starts a breather of `BreatherSeconds` at `BreatherFactor`, as today.

### 7.7 Mini-boss behaviour

**`MiniBossBehaviour`** is a stateless ScriptableObject with per-enemy state, like the charger. It runs a cycle with a fixed order, so the pattern can be learned:

| Phase | What happens | Values ([Open]) |
|---|---|---|
| Approach | Chases at its speed (1.8). It starts the next attack when it is **on screen** and 2.5 s have passed since the last recovery ended | 2.5 s between attacks |
| **Slam** wind-up | Stops; a circle strike centred on itself | radius 3.0, delay 1.0 s, damage 15 |
| Recover | Stands still | 1.2 s |
| **Charge** wind-up | Stops; the direction to the player is locked; a warning lane as wide as the boss is shown with the existing `ShowTelegraph` | 0.9 s; lane length 8 |
| Charge dash | Moves along the lane for 8 units at 14 × `MoveSpeedMultiplier`; contact damage works as usual | Ends by distance, like the charger |
| Recover | Stands still | 1.0 s |
| **Shockwave** wind-up | Stops; a short pulse of its tint (or a ring outline at 7 units) shows it is coming | 0.8 s |
| Shockwave | Starts a ring wave at its centre (cancelled if the boss dies) | max radius 7, speed 3.5, damage 8 |
| Recover | Stands still | 0.6 s |

**Stun and slow:**
- A stun cannot freeze the boss (resistance 0).
- A slow halves only half its strength (resistance 0.5): movement and the dash slow; the timers run as normal.

**The warning lane width** comes from the prefab (`m_TelegraphWidth` overridden on the boss variant), so the lane matches the boss's size.

**Mini-boss definition** (all [Open]):
- base health 2000 (1200 after measuring the fight length in play mode);
- speed 1.8;
- contact damage 8; contact range 1.6;
- collision radius 1.1;
- scale 2.2;
- a dark red-orange tint.

The health is tuned during the slice with the developer tools to reach the 45–90 s target.

### 7.8 Health bar and arrows

**Health bar:**
- A small component on the mini-boss prefab variant: a background and a fill sprite above the boss.
- It updates only when health changes.
- It is compensated for the boss's scale, so its size on screen is fixed.
- It sorts above enemies.

**Off-screen arrows:**
- A HUD component inside the safe area with a pool of 3 arrows.
- Each frame, for each living boss in the tracker that is off screen, it places an arrow on the screen edge along the direction from the screen centre to the boss, and points it at the boss.
- The colour and size come from the boss's role: mini-boss orange-red (about 1, 0.45, 0.2) at normal size; stage boss red at about 1.5× size.
- It allocates nothing per frame.

## 8. Testing and verification

**EditMode tests, written first:**

| Area | Tests |
|---|---|
| **Pools** | an enemy with its own prefab is pooled separately and returns to its own pool; the default-prefab path is unchanged; no allocation once warm |
| **Resistances** | a stun on a resistance-0 enemy does nothing; a slow on a 0.5 enemy is half as strong; ordinary enemies are unchanged |
| **Boss schedule** | each boss event fires once, also across a skip; bosses ignore the cap and are not culled; a far off-screen boss is relocated near the player and keeps its health and state |
| **Tracker** | spawn adds the boss and kill removes it; counts by role; a boss kill starts a breather; the clock breathers no longer exist on Stage01 |
| **Circle strike** | hits a player inside at the end of the delay, once; misses one who left; nothing before the delay |
| **Ring wave** | hits once when the band passes the player; does not tunnel; a player outrunning it is not hit |
| **Area reach** | the arc, Tremor and an explosion hit an enemy whose edge, not centre, is inside the reach; the shipped reaches are the reduced values |
| **Hazard owner** | a boss's pending slam and ring are removed without hitting when the boss dies |
| **Death on the frame** | a hazard that kills stops the frame, as `ShotDeathStopsTheFrame` does |
| **Mini-boss** | the phases follow their order and timings; no attack starts off screen; the slam places its strike at its own position; the charge direction locks at the wind-up and the dash covers 8 units; the shockwave starts a ring; a stun has no effect; a recovery window follows each big attack |
| **Content** | Stage01 lists the mini-boss at 300 and 600; the mini-boss definition's role, resistances and rewards |

**Play mode:**
- Use "Spawn Mini-boss" and "+1 min" to 5:00 and 10:00.
- Check each move's telegraph, the recovery windows, the bar, the arrows, relocation, the breather on its death, and a clean Console.
- Capture the moves.

**Device.** On the Redmi Note 8 Pro, check:
- readability of the slam circle, the lane and the ring;
- that fighting the boss on foot feels fair;
- that the arrows are readable in both orientations.

## 9. Calls left to the builder, or made by me

**My calls,** to be checked by the user while reading:
- The shockwave can be outrun and walking through it does only small damage, instead of a ring with gaps (Section 7.5).
- All numbers in Sections 2 and 7.7.
- A relocation distance of 22.
- The tint and the arrow colours.

**Left to the builder:**
- the form of the runtime breather in `SpawnSchedule`;
- how `EnemyDefinition` references a prefab without Core depending on Runtime;
- the hazard sprites (placeholders: `Circle.png` and `Ring.png`);
- the exact layout of the bar.

## 10. Documentation

- **`PROTOTYPE_SCOPE.md` and `GAME_DESIGN_OVERVIEW.md`:**
  - the 4c-1/4c-2 split;
  - the boss rules from the research;
  - the mini-boss's moves (values [Open]);
  - stun immunity and halved slow for bosses;
  - the bar above each boss and the role-coloured arrows;
  - the breather on a boss kill instead of the clock breathers;
  - the mini-boss rewards.
- **`TECHNICAL_DESIGN.md`:**
  - **Section 6:** hazards ticked with the shots.
  - **Section 7.4:** roles, resistances, per-prefab pools, the mini-boss behaviour, the bar, and the sprite-animation direction for phase 7.
  - **Section 7.5:** the boss schedule, tracker, relocation and breather.
  - **Section 9:** the hazard hit tests.
  - **Section 17:** rulings and deferred findings; close the 4a row "Breathers may start when a boss dies".
