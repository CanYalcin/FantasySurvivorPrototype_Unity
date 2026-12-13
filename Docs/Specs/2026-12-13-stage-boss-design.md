# Stage Boss, Elites, Exploder and Victory — Design (Phase 4c-2)

**Status:** Approved (2026-12-13); implemented. After the user's test the four strikes hug the boss, waves come every 20 s, Runners run at 6, and the XP curve got steeper; the design documents hold the current values
**Date:** 2026-12-13
**Branch:** `feature/stage-boss`
**Phase:** Phase 4. Slices: 4a spawning, 4b enemy variety and 4c-1 mini-boss (done); **4c-2, this slice**; 4d run end, save and results.

**Rules this builds on:**
- `GAME_DESIGN_OVERVIEW.md`, Sections 3, 7, 8 and 9.
- `PROTOTYPE_SCOPE.md`, Sections 5.7, 5.8, 5.13 and 5.15.
- `TECHNICAL_DESIGN.md`, Sections 6, 7.4, 7.5, 7.9, 7.10, 9.4 and 17.

Every number is a starting value and stays [Open].

## 1. Intent

The run ends in a fight worth reaching. At 15:00 a fire boss arrives and a ring of fire closes around the player and the boss. Winning that fight wins the run.

**The feeling.** The mini-boss says "wait, read, escape". The stage boss says "never stand still, keep your eyes on the ground": it jumps to the player and slowly takes space away with lava.

**Reference.** The user enjoyed a fire boss in *Jotunnslayer: Hordes of Hel* for exactly that. Its four mechanics are adapted to this game's rules. The boss's name, look and numbers are our own.

**A second aim, set by the user:** development continues after the prototype, with perhaps 20 mini-bosses and 10 stage bosses. A new boss built from known attacks must need no code.

## 2. Decisions made with the user (2026-12-13)

**Stage boss attacks:**

| Attack | What happens |
|---|---|
| **Teleport** | The boss vanishes at once and cannot be hit. Its landing spot, where the player stood, is marked. About 1 s later it lands there and strikes, then stands still for 0.5 s |
| **Four strikes** | Four circles around the boss fill and land together: one toward the player, one opposite, one on each side. The gaps are on the diagonals. The aim is to drive the player away or into a gap |
| **Flame wave** | A wide crescent flies at the player and grows wider as it goes. It is dodged sideways |
| **Lava** | Marked areas turn into pools that burn while the player stands in them |

**The ring of fire:**
- It rises when the stage boss arrives, around the player, with a diameter of 40 units, about 8 s to cross. The user wants to test this size: there is no dash, so it must not squeeze too hard.
- Obstacles inside burn away as it rises.
- Near the play-area edge the ring is shifted so that it fits. In a corner it reaches a little past the area instead of moving the player (changed after the review).
- Lava covers at most 20% of it.

**Rules changed from 4c-1:**
- "No invulnerable phases" is dropped. Moments when an enemy cannot be hit must be short and readable. Shielded enemies are an idea for later.
- "No forced arena" now has one exception: the finale.

**Order and tempo:**
- Attacks come in a shuffled order, never the same one twice in a row.
- After every 5 attacks the boss is exhausted and stands still for 2 s. This also applies below half health.
- **Below half health** the gaps between attacks shrink, and the flame wave goes out in several directions at once. How tiring this is gets judged in the test.
- The fight lasts 60–90 s.

**Crowd during the stage boss:** the constant flow stops. About 20 enemies stay around, and a wave of 20–25 arrives every 30 s. No ranged enemies and no exploders come in this phase. To be judged in the test.

**Elites** are stronger individuals of a known type, neither ordinary nor bosses: bigger, with a golden ring, ×4 health and ×1.5 damage.

| Encounter | Escorts |
|---|---|
| Mini-boss, 5:00 | none, as today |
| Mini-boss, 10:00 | 2 elite Heavies |
| Stage boss, 15:00 | 4 elite Heavies and 2 elite Chargers |

**Exploder,** an ordinary enemy, not an escort:
- It appears in the normal run with at most 2–3 alive at a time, and never during a boss fight.
- It runs at the player, stops, and a circle fills for 1 s before it explodes.
- Killing it also triggers the same marked explosion where it died.

**Mini-bosses still alive** at 15:00 are brought into the ring, and winning needs them dead too.

**Victory:** when the last boss dies, the remaining enemies, the lava and the ring vanish and the player can no longer be hurt. About 1.5 s later "Victory" appears. Escorts need not be killed.

**Gold:** once the stage boss has spawned, ordinary enemies give no Gold (already agreed).

**Boss architecture:** modular attacks (Section 6).

## 3. Goals

1. The stage boss is readable, can be beaten on foot in 60–90 s, and feels different from the mini-boss.
2. The run can be won.
3. A new boss from existing attacks is assets only; a new kind of attack is one small class.
4. The mini-boss plays exactly as it does now.

## 4. Non-goals

- The Results screen, the victory reward and saving (4d).
- Shielded enemies, new art, sound, a boss introduction.
- An attack editor, conditional attack graphs or more than one health threshold.

## 5. Anti-goals

- An attack that cannot be escaped on foot, or lava that leaves no way out.
- A fight so tiring that the player does not want another run.
- A screen full of shots, or markers hidden under a crowd.
- A player who wins and dies in the same moment.
- Ordinary enemies that carry anything for elites or bosses.

## 6. Approaches

| Approach | Verdict |
|---|---|
| **Modular boss attacks:** one boss behaviour runs a list of attack assets | **Chosen** (user). With many bosses planned, the shared chase, gap, recovery and rest logic exists once. Seven known attacks are enough examples to shape it |
| One behaviour class per boss | Rejected: the same logic would be copied into every boss |
| **A `StageBossEncounter` class** for the ring, waves, escorts' arrival and victory | **Chosen.** It has its own start and end |
| The encounter inside `SpawnDirector` | Rejected: it would mix two modes in one class |
| **The ring as a circular limit in `StageWorld`** | **Chosen.** Movement already resolves there |
| The ring as a circle of obstacles | Rejected: it would also block enemies, and leaks between circles |

## 7. Design

### 7.1 Modular boss attacks

**`BossBehaviour`** (an `EnemyTickBehaviour`; replaces `MiniBossBehaviour`) is configured with:
- the stopping distance and the gap between attacks;
- a list of `BossAttack` assets;
- the order: fixed, or shuffled without repeating the last attack;
- how many attacks before a rest, and the rest's length (0 = never);
- a low-health fraction and the gap used below it.

It runs Approach → Attack → Recover → Approach, with a Rest after the set number of attacks. An attack starts only while the boss is on screen, unless the attack says that it may start off screen. While the boss is off screen, only such attacks are considered, and they may then repeat. The gap counts from the end of a recovery or rest.

**`BossAttack`** is an abstract ScriptableObject with its own recovery time. It can begin, and it ticks until it reports that it is finished. An attack may refuse to begin (lava at its limit); the behaviour then takes the next one.

**State.** Attack assets are stateless, like behaviours. What an attack needs while running (elapsed time, counter, direction, target) lives in the boss's per-enemy state. `StatelessBehaviourRulesTests` also covers `BossAttack` types.

**Six attack classes cover the seven attacks:**

| Class | Used for |
|---|---|
| `StrikeAttack`: a number of circles at an offset around the boss, aimed at the player | Slam (1 circle, offset 0) and Four strikes (4 circles) |
| `ChargeAttack` | Mini-boss |
| `MeteorAttack` | Mini-boss |
| `TeleportAttack` | Stage boss |
| `FlameWaveAttack` | Stage boss |
| `LavaAttack` | Stage boss |

**The mini-boss moves to this structure** with a fixed order, no rest and no low-health change. Its existing tests are ported and must show the same timings, damage and positions.

### 7.2 Stage boss

| Value | Start |
|---|---|
| Health | 1500 before the minute's multiplier (×3.4), then tuned to 60–90 s with the play-mode bot |
| Speed; contact damage; contact range | 2.4; 10; 1.8 |
| Collision radius; scale | 1.3; 2.6 |
| Gap between attacks | 1.6 s; 1.1 s below half health |
| Rest | 2 s after every 5 attacks |
| Stun and slow resistance | 0 and 0.5 |
| Reward | 50 Gold, added on the kill |

**Attacks:**

| Attack | Values |
|---|---|
| Teleport | may start off screen; gone for 1.0 s; landing strike radius 2.5, damage 15; recovery 0.5 s |
| Four strikes | radius 1.9, centres 4 units from the boss, warning 1.2 s, damage 15; recovery 1.0 s |
| Flame wave | warning 0.9 s; speed 7, range 16, damage 15; half-width 1.0, growing by 0.15 per unit up to 3; recovery 0.8 s |
| Flame wave below half health | 6 waves, evenly around, one at the player |
| Lava | 5 pools of radius 3 per cast, warning 1.2 s, burning for 25 s; 4 damage every 0.5 s; at most 9 pools alive; recovery 0.6 s |

**Why these numbers:**
- **Four strikes:** a strike hits when the player's centre is within 2.4 of a circle's centre. Neighbouring centres are 5.7 units apart, so the player's centre has a lane about 0.9 wide on each diagonal, also within melee reach of the boss. Running outward works too.
- **Teleport off screen:** the view is only 10 units on its short side, and the player is twice as fast as the boss. Otherwise a running player could keep the boss just off screen, where it would never attack. The marker is on the player, so it stays readable.
- **Six waves, not more:** from about 4 units away there is room between them. With eight the room would open only from about 8 units.
- **Nine pools** are about 20% of a ring 40 units wide.
- **Lava for 25 s:** with a shorter life the pools would vanish before the next cast, and the pressure would never build up.

**While teleporting,** the boss is hidden, deals no contact damage, and is ignored by targeting, projectiles, area hits and new statuses. Its bar is hidden, and no arrow points at it. A burn already running continues.

**Lava placement:**
- A pool never appears where the player stands; its marker starts at least 1 unit away from them.
- It lies within 10 units of the player and fully inside the ring.
- Pools keep at least 1.5 units between them, so there is always a path.
- A pool that finds no valid place is skipped.
- Lava burns the player only when their centre is inside it.
- Lava and Teleport never follow each other directly, except for a teleport from off screen.

### 7.3 Ground hazards and shots

**`EnemyHazardSystem` gains:**
- **Pool:** a strike's warning, then a burning area for a duration, hitting every interval. It vanishes with its owner.
- **Lane marker:** a warning only, for the flame waves' directions. It vanishes with its owner.

**`EnemyProjectileSystem` gains a wide shot** with a half-width that grows with the distance travelled. It hits when the player's circle touches the crescent's front during the frame, relative to the player's movement, so it does not tunnel. The drawn crescent matches its hit width. Ordinary shots are unchanged. Waves already in flight are removed when the boss dies.

### 7.4 Stage boss encounter

**`StageBossEncounter`** (Runtime), owned by `RunSession`, starts when a boss with the `StageBoss` role spawns, whether by the schedule or the developer tools.

**At the start:**
1. The ring is placed around the player, shifted to fit the play area, and rises over 1 s.
2. Obstacles inside or touching it burn away, for collision and on screen.
3. The rising ring burns the crowd down, without rewards: every ranged enemy and exploder, every ordinary enemy outside the ring, and all but the 20 nearest of the others. Up to 100 enemies can be alive at 15:00, which would hide the first markers and block the waves.
4. Living mini-bosses outside are moved inside, off screen if possible.
5. The escorts arrive with the boss.

**During the fight:**
- `StageWorld` keeps the player and the bosses inside the ring. Other enemies may walk in from outside.
- The refill holds a target of 20 from the encounter's own list: Chasers and a few Chargers.
- Every 30 s a wave arrives from around the player, alternating 24 Chasers and 24 Runners, the first after 30 s. Waves that come due while more than 40 enemies live are skipped.
- The stage's normal refill, swarms and breathers are off.
- Kills of ordinary enemies and elites give no Gold. XP and health drops continue.

### 7.5 Elites and escorts

**`EnemySystem.Spawn` gets an elite option:** ×4 health, ×1.5 damage, ×1.3 size including the collision radius and contact range, and stuns last half as long. These multipliers live in one settings place.

**The golden ring** is a pooled marker that is attached when an elite spawns and returned when it leaves. Ordinary enemies carry nothing.

**Rewards,** by multiplying the type's own: XP ×5, Gold amount ×5 with a certain drop, and a 25% health drop.

**`BossEvent` gains escorts:** a list of enemy type and count. They spawn just off screen with their boss.

**Elites are never culled.** One left far behind is relocated like a boss. They do not count toward the refill target.

### 7.6 Exploder

| Value | Start |
|---|---|
| Health; speed | 15; 3.4 |
| Contact damage | 0 |
| Trigger distance | 1.8 |
| Explosion | radius 2.5, after 1 s, damage 12 × the minute's multiplier |
| Reward for a kill | 2 XP, 15% × 1 Gold, 0.5% health |
| Schedule | from 6:00, weight 0.5, at most 3% of the target (2 at 6:00, 3 at 14:00); none spawn while a boss lives, but those already alive stay when a mini-boss arrives |

- It stops at the trigger distance and its marker starts. When the marker ends, it explodes and is gone, without rewards.
- Killed earlier, it drops its rewards and leaves the same 1 s marker where it died.
- Killed after its marker started, no second explosion follows.
- The explosion has no owner, so it outlives the exploder. It hurts only the player.
- An exploder that is culled or cleared does not explode.

### 7.7 Victory

**Condition,** checked after the frame's kills: a stage boss was defeated and no boss is living. A boss removed by the developer Clear is not defeated, so clearing never wins.

**Sequence:**
1. All remaining enemies, shots and hazards vanish without rewards, and the ring falls.
2. The player cannot be hurt, spawning stops, and the player can still move.
3. Level-ups earned in this time are not shown.
4. After 1.5 s the run ends with `RunOutcome.Victory`, and the overlay shows "Victory" / "Zafer".

**The death frame still wins over victory:** if the player dies earlier in the same frame, the run is lost.

`DefeatOverlay` becomes the overlay for both outcomes. The Results screen replaces it in 4d.

### 7.8 Developer tools

- Spawn buttons for the stage boss, the exploder, an elite Heavy and an elite Charger.
- "Clear" also ends a running encounter: the ring falls and normal spawning returns.

## 8. Testing and verification

**EditMode tests, written first:**

| Area | Tests |
|---|---|
| **Boss behaviour** | the ported mini-boss tests; shuffled order never repeats; rest after 5; low-health gap; a refused attack is replaced; nothing starts off screen except an attack that may; stateless attacks |
| **Attacks** | circle positions of the four strikes, and their gaps; teleport target, no damage taken or dealt while gone, 0.5 s stand; wave count and directions per health; lava placement rules and limit; lava and teleport not in sequence |
| **Hazards and shots** | pool timing and interval; leaving stops the burn; owner cancel; a growing wave hits, can be sidestepped and does not tunnel; no allocation |
| **World** | the ring clamps the player and bosses but not others; it fits near edges; obstacles inside are gone and others remain |
| **Encounter** | start order, the crowd burnt down to 20, refill target, waves, no ranged or exploders, no Gold, mini-boss brought in |
| **Elites** | multipliers, ring returned to its pool, no cull, relocation, escorts per boss event |
| **Exploder** | both explosion paths, only one explosion, none on cull, limit, none during a boss |
| **Victory** | condition with and without a living mini-boss, Clear does not win, invulnerable meanwhile, level-up suppressed, defeat in the same frame |

**Play mode:** the bot measures the fight's length; captures of each attack, the ring and the victory; a clean Console.

**Device** (Redmi Note 8 Pro): readability, ring size, crowd, tiredness, elites and exploders, frame rate in the ring.

## 9. Calls made by me, to check while reading

- Lava burns for 25 s, not the 15 s I first suggested (Section 7.2).
- The ring burns the existing crowd down to the 20 nearest enemies as it rises.
- The teleport may start while the boss is off screen: an exception to the 4c-1 rule, so that the boss cannot be outrun.
- The wave goes in 6 directions below half health.
- Elites ×1.3 size, their rewards, and relocation instead of culling.
- The exploder from 6:00, its values, and that it hurts only the player.
- A wave is skipped while more than 40 enemies live.
- Escorts give no Gold in the stage boss fight.

**Left to the builder:** how the ring and burnt obstacles look, how attack state is stored, the marker pool, and the exact class split of the encounter.

## 10. Documentation

- **`PROTOTYPE_SCOPE.md` and `GAME_DESIGN_OVERVIEW.md`:** the stage boss, the changed boss rules, the ring, elites, the exploder, the crowd during the fight and the victory sequence; shielded enemies as a later idea.
- **`TECHNICAL_DESIGN.md`:** Sections 6, 7.4, 7.5, 7.9, 7.10, 9.2, 9.4 and 17. Close the rows "Stage boss attacks", "`BossTracker` owned by `SpawnDirector`" and "Cleared bosses never count as defeated".
