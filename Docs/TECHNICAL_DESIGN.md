# Fantasy Survivor-like — Technical Design

**Document status:** Pre-production working document  
**Version:** 1.18  
**Last updated:** 2026-12-16  
**Sources of truth:** `GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md` define the product requirements. This document defines how the prototype is built. If the two ever disagree, the design documents win and this document is corrected.

> This is an engineering guide for implementing the prototype. It records settled architectural decisions, the reasoning needed to apply them, and the implementation details that remain open.
>
> Decision labels follow the convention of the design documents: **[Agreed]**, **[Working Proposal]**, **[Open]**, **[Deferred]**. A section's **Status** line applies to everything in that section unless an individual item carries its own label.
>
> This document does not authorize creating the Unity project, writing code, or performing Git operations. Those follow the user's explicit approval process.

---

## 1. Scope

This document covers the technical foundation, architecture, data, persistence, front end, supporting systems, development workflow, and implementation phases of the **prototype** described in `PROTOTYPE_SCOPE.md`.

It does not define gameplay content (specific skills, passives, enemies, values). Those remain design decisions, and their open status is tracked in the design documents.

The eventual commercial game will be a separate, clean project. The architecture is chosen so that its foundations can inform that project, but no commercial infrastructure is built now.

## 2. Project foundation

**Status:** [Agreed] unless marked

| Area | Decision |
|---|---|
| Unity Editor | **6000.3.11f1**, pinned through `ProjectSettings/ProjectVersion.txt`. Do not upgrade preemptively. A newer 6.3 LTS patch is evaluated only if a concrete bug, incompatibility, or technical issue justifies it. |
| Render pipeline | Universal Render Pipeline (URP) with the **2D Renderer**. Simple sprites using unlit sprite materials. No 2D lights, shadows, or post-processing until they provide a demonstrated benefit. |
| Input | Unity **Input System** package. **Active Input Handling = Input System Package (New)** (the legacy Input Manager is disabled). UI uses the Input System UI input module. |
| Joystick | The Input System's **On-Screen Stick** with a dynamic origin, accepted after the device test (2026-12-05). One stick writes the single Move action, and its activation region spans the full width of the lower safe area so either hand can use it; never two sticks writing to the same control. `JoystickView` only draws it, appearing at the touch origin and invisible while idle. The accepted tuning values are preserved unless there is a concrete technical reason. |
| UI | uGUI with TextMeshPro. |
| Visual effects | Built-in Particle System where effects are needed. No VFX Graph. |
| Physics | No 2D physics is required by the settled collision decisions (Section 9). Physics2D is used only if it is selected for projectile hit detection. |
| Serialization | `JsonUtility` for save files. The game does not use Newtonsoft; only the Editor automation package brings it. |
| Domain reload | Unity's default Enter Play Mode behaviour (domain reload enabled). |
| Target platform | Android. IL2CPP scripting backend, ARM64 architecture. |
| Orientation | Landscape is the primary design orientation and the layout reference; portrait is also supported, with no orientation lock and no orientation-specific gameplay logic. A development-only switch changes orientation at runtime. **[Open]** Final orientation of the full game. |
| Frame rate | `Application.targetFrameRate` is set explicitly at startup from a single configuration value, because Android otherwise renders at a fixed 30 fps. **[Agreed]** 60 (Section 13). |

### Packages

**Status:** [Agreed]

- Keep: URP and the 2D packages the project actually uses, Input System, uGUI (includes TextMeshPro), Test Framework.
- Remove unused template packages (for example Visual Scripting or Timeline, if present) to keep the project and build lean.
- Not used: Addressables, Cinemachine (a simple follow camera is sufficient for the stage play area), Unity Localization package, VFX Graph, dependency-injection frameworks, Newtonsoft JSON, Unity Gaming Services, ads or IAP SDKs.
- 2D Animation and other art-pipeline packages are added only when the art style and asset approach are selected. **[Open]**

### Android build and signing

**Status:** [Agreed]

- Initial test builds use Unity's normal development/debug signing.
- No release keystore, release-signing workflow, or Play Store configuration.
- The Tester APK is published under GitHub Releases; there is no store release.
- A debug-signed APK can be installed over a previous one only when both are signed with the same debug key, which is stored on the build machine. If repeated private updates ever need a stable signing identity across machines, the simplest approach is evaluated at that time.
- Signing credentials and private keys are never committed.

## 3. Repository and code organization

### Repository rules

**Status:** [Agreed]

- Use Unity's standard `.gitignore` (excludes `Library/`, `Temp/`, `Obj/`, `Build/`, `Logs/`, `UserSettings/`, and similar generated folders).
- Additionally ignore `*.apk`, `*.aab`, `*.keystore`, and `*.jks` so player builds and signing keys cannot be committed by accident.
- Keep Unity's default text serialization and visible `.meta` files; every asset is committed together with its `.meta`.
- The repository contains the Unity project source and documentation needed to clone and build the project. It never contains prebuilt builds, credentials, signing keys, or private service configuration.
- **[Open]** Git LFS. Not needed while assets are placeholders; reconsider when real art and audio arrive.
- All rights reserved since 2026-12-17 (`PROTOTYPE_SCOPE.md`, decision 74); there is no `LICENSE` file. Versions up to and including release v1.0 were MIT licensed, without `Audio/Music/Fight.ogg`.

### Folder layout

**Status:** [Working Proposal]

```
Assets/
  _Project/
    Code/
      Core/          Game.Core assembly
      Runtime/       Game.Runtime assembly
      DevTools/      Game.DevTools assembly (define-constrained)
      Editor/        Game.Editor assembly
    Tests/
      EditMode/      Game.Tests assembly
    Content/         ScriptableObject definitions (skills, passives, enemies, stages, upgrades, economy)
    Localization/    Text table
    Prefabs/
    Scenes/          Menu, Stage
    Resources/       AppRoot prefab only
    Art/  Audio/  Fonts/  Settings/ (URP and quality assets)
```

The exact layout may be adjusted during implementation; the assembly boundaries below may not change without review.

### Assemblies

**Status:** [Agreed]

| Assembly | Contents | References |
|---|---|---|
| `Game.Core` | ScriptableObject definitions, runtime state models, save-data model, and pure rules: level-up choice generation, evolution eligibility, XP curve evaluation, damage reduction, Gold settlement, save validation and migration | UnityEngine |
| `Game.Runtime` | MonoBehaviours, gameplay systems, app services, scene roots, UI | Game.Core |
| `Game.DevTools` | Debug overlay and development tools (Section 15). Compiled **only** when `GAME_DEVTOOLS` is defined (assembly Define Constraint) | Game.Runtime, Game.Core |
| `Game.Editor` | Editor-only utilities, if any are needed | Game.Core, Game.Runtime |
| `Game.Tests` | EditMode tests (Test Assemblies option) | Game.Core (and Game.Runtime where needed) |

Dependency direction is one-way: Core ← Runtime ← DevTools. Core never references Runtime; Runtime never references DevTools. All project scripts belong to an assembly definition, as Unity recommends using them for all scripts or none ([Introduction to assemblies](https://docs.unity.com/en-us/engine/6000.0/manual/scripting/compilation-and-code-reload/script-compilation/assembly-definition-files/assembly-definitions-intro)).

## 4. Architecture overview

### Object lifetimes

**Status:** [Agreed]

Every object belongs to exactly one lifetime and must not outlive its owner.

| Lifetime | Owner | Contents |
|---|---|---|
| **Application** | `AppRoot` (persists across scene loads) | App services and the content catalog |
| **Scene** | `MenuRoot` or `StageRoot` | The scene's systems, screens, and pools |
| **Run** | `RunSession` (created by `StageRoot`) | Run state, run events, and the run's gameplay activity. A run ends at `EndRun`; its objects remain frozen until the Stage scene unloads. |

```
Application lifetime
  AppRoot
    SaveService · SettingsService · LocalizationService · ProgressionService
    AudioService · SceneFlow
    ContentCatalog (read-only asset reference held by AppRoot; not a service)

Menu scene
  MenuRoot ── ScreenNavigator: MainMenu · StageSelection · Upgrades · Settings

Stage scene (lives until leaving Results)
  StageRoot
    RunSession ── RunState · RunEvents · RunController (state machine)
    PauseController
    Player · CameraRig
    EnemySystem · ProjectileSystem · PickupSystem · SkillSystem · SpawnDirector
    LevelUpService
    HUD · LevelUpScreen · PauseScreen · SettingsScreen · ResultsScreen
```

### Composition roots and dependency access

**Status:** [Agreed]

- `AppRoot`, `MenuRoot`, and `StageRoot` are the composition roots. They create or locate objects and pass dependencies to them through explicit `Initialize(...)` calls or serialized references. Roots contain wiring, not game logic.
- `App.Services` is the single global access point. **Only composition roots use it.** Ordinary classes, including UI screens and gameplay systems, receive their dependencies explicitly.
- No dependency-injection container is used. Because dependencies are already explicit, a container could be introduced later (for example in the commercial project) without restructuring gameplay code.
- No per-service singletons.

### Bootstrap and initialization order

**Status:** [Agreed]

1. A `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]` method instantiates the `AppRoot` prefab from `Resources` if no instance exists and marks it `DontDestroyOnLoad`. This runs before the first scene's `Awake`, regardless of which scene Play mode starts in.
   - The `AppRoot` prefab holds a serialized reference to the `ContentCatalog` asset. The catalog is therefore loaded with `AppRoot`, is available before any service is created, and stays loaded for the application lifetime. It is read-only content, not a service.
2. `AppRoot.Awake` creates services in this order, passing the `ContentCatalog` to the services that need definitions (for example `ProgressionService` for upgrades):
   1. `SaveService` — reads and writes the profile file (phase 5a) and the settings file (phase 6; Section 10).
   2. `LocalizationService` — loads the text table.
   3. `SettingsService` — sets the language: the saved choice, else the device's.
   4. `ProgressionService` — owns the loaded profile (wallet and stage results in phase 5a, upgrades in 5b) and saves every change at once.
   5. `AudioService` — creates audio sources on the `AppRoot` object. `AppRoot.Start` applies the volumes: the Audio Mixer ignores values set earlier.
   6. `SceneFlow` — loads the Menu and Stage scenes and carries the selected `StageDefinition`.
3. Scene roots read services and the `ContentCatalog` reference from `App.Services` in their own `Awake` and wire their scene. They pass the specific definitions each system needs (for example the selected `StageDefinition` to `SpawnDirector`, and the skill and passive pools to `LevelUpService`) rather than giving every system the whole catalog.
4. The first scene in the build is the Menu scene.
5. Entering Play mode directly in the Stage scene (Editor only) uses the `StageDefinition` assigned in the scene because none was selected. This fallback is editor-only.
6. The only static (`App.Services`) has an explicit reset hook, so the project remains correct if domain reload is disabled later.

### Patterns used and avoided

**Status:** [Agreed]

| Used | Where |
|---|---|
| Systems owning coherent groups of objects | `EnemySystem`, `ProjectileSystem`, `PickupSystem`, `SpawnDirector`, services |
| Normal component-based GameObjects | Unique objects: player, camera, UI screens |
| ScriptableObject definitions with separate runtime state | All authored content (Section 8) |
| Stateless ScriptableObject strategies | Enemy behaviours (Section 7.4) |
| Plain C# events owned by the emitting object | Few, specific listeners |
| Run-scoped typed event object (`RunEvents`) | Gameplay moments with many unrelated listeners |
| Enum-based state machine | Run lifecycle; boss attack patterns |
| Pause-reason set | Pause handling |
| `UnityEngine.Pool.ObjectPool<T>` | Enemies, projectiles, pickups, effects |
| Assembly definitions | Section 3 |

| Not used | Reason |
|---|---|
| Dependency-injection container | Adds indirection without solving a problem at this scale |
| Global event bus / ScriptableObject event channels | Hide control flow and ordering; channel assets persist between Play sessions in the Editor |
| Per-service singletons | Hidden dependencies and unclear initialization order |
| Interfaces with a single implementation | Extract only when a second implementation actually exists |
| Generic stat-modifier framework | Not justified before the stats are defined (Section 7.2) |
| Generic data-driven skill-composition system | Eight hand-written skill behaviours are clearer and cheaper |
| MVP/MVVM on every screen | Logic lives in services; only screens with real logic separate it |

A larger class is acceptable when its responsibilities are cohesive. A separate class is created when it represents a meaningful responsibility.

## 5. Communication rules

**Status:** [Agreed]

| Mechanism | Use when | Examples |
|---|---|---|
| Direct method call | A clear, single dependency | Upgrades screen → `ProgressionService.TryBuy`; `StageRoot` → `ProgressionService.ApplySettlement` |
| Plain C# event on the owning object | An owner notifies a few listeners | `RunState.RunGoldChanged` → HUD; player health changed → HUD |
| `RunEvents` | A gameplay moment that several unrelated systems react to | `EnemyKilled`, `PlayerDamaged`, `LevelGained`, `BossSpawned`, `RunEnded` |

Rules:

- `RunEvents` is created by `StageRoot` for each run and discarded with the Stage scene. It is not static and not global.
- Frequently raised events use small struct payloads to avoid allocations.
- Listeners subscribe during initialization or `OnEnable` and unsubscribe in `OnDisable` or teardown.
- There is no global event bus. A global mechanism may be reconsidered for the commercial game if cross-scene listeners (for example analytics) justify it.

## 6. Run lifecycle, gameplay tick, and pause

### Stage scene and run lifecycle

**Status:** [Agreed]

```
Stage Selection → Play
  SceneFlow.StartRun(stage) keeps the selected StageDefinition and loads the Stage scene (single mode)
  StageRoot wires the scene and creates RunSession
  RunController: Starting → Playing ⇄ LevelUp
  EndRun(outcome)            ← victory, player death, or confirmed Abandon Run
     1. Freeze gameplay: stop spawning, stop ticking systems, disable player input
     2. Create RunSummary (immutable snapshot)
     3. Compute Gold settlement (pure function in Game.Core)
     4. ProgressionService.ApplySettlement → SaveService writes the profile
     5. Show ResultsScreen(RunSummary)
  Ended: Results is shown; nothing simulates
Results → Continue
  SceneFlow loads the Menu scene and opens Stage Selection; the Stage scene unloads
```

- **One run per Stage-scene load.** A new run always means a fresh scene load, so no system or pool needs reset logic between runs. A future retry reloads the scene.
- **Exactly-once settlement.** `RunController` permits a single transition into `Ended`. Victory, death, and Abandon Run all call the same `EndRun`. A second call is ignored.
- **Settlement happens before Results is shown**, so the Gold is already saved if the application is terminated while Results is visible.
- Results displays the `RunSummary` snapshot and never reads live gameplay systems.
- Settlement rules (from the design documents): accumulated Run Gold is added to the wallet on victory, defeat, and confirmed Abandon Run; the victory reward is added only on victory.

**Phase 4d (implemented):**

- `RunSession.Summarize` copies the run's numbers into a `RunSummary` (Core) once the run has ended. Its `Gold` is the settled amount: Run Gold, plus the stage's `VictoryReward` on victory. `RunSession.Kills` counts the player's kills; despawned and cleared enemies do not count.
- `ResultsScreen` shows the summary. The build row is a second `SlotRowsView` on the run's `Loadout`, the one exception to the snapshot rule: the loadout cannot change after the run has ended.
- Step 4 (phase 5a): `StageRoot` passes the summary to `ProgressionService.ApplySettlement`, which adds `RunSummary.Gold`, updates the stage's best result and saves, before the screen is shown. Continue returns to Stage Selection through `SceneFlow`.
- Enemies, projectiles, shots and warnings stay frozen behind the screen on purpose: they show what killed the player.
- `RunSession.Abandon` ends the run as a defeat, or as the victory it already is during the victory moment.

### Gameplay tick

**Status:** [Agreed]

`StageRoot` has the only gameplay `Update()`. It calls `RunSession.Tick(Time.deltaTime)` only while the run is `Playing` and no pause reason is active. Enemies, projectiles, and pickups have no `Update()` methods of their own.

Tick order within a frame:

1. Read the movement input.
2. Player: move, regenerate health.
3. `EnemySystem`: behaviours, movement (including obstacle sliding), and player-contact checks using this frame's positions. Then `EnemyProjectileSystem` (phase 4b) moves the enemy shots and `EnemyHazardSystem` (phase 4c-1) advances the ground hazards; both test against the player. If the player is dead after this step, the run ends and the frame stops there: no skills, pickups or resolution run, so the death frame grants nothing.
4. `SkillSystem`: cooldowns, targeting, area damage, projectile spawning.
5. `ProjectileSystem`: movement and hit detection against this frame's enemy positions. Then `SkillEffectSystem` (phase 5d) slows the enemies in the ice pits and fades the explosion visuals.
6. `PickupSystem`: magnet, collection, and over-cap merging.
7. Resolution: deaths, despawns, XP drops, Run Gold, `RunEvents`, level-up queue. Enemies killed during steps 3–5 stay registered, marked dead, until this step removes them, so no system changes the registry while another iterates it; dead enemies are skipped by targeting and deal no contact damage.
   Then the spawn director runs (phase 4a): it culls distant off-screen enemies without rewards, brings far bosses back, fires a due boss and a due swarm and refills toward the target, so the refill sees this frame's deaths.
8. Run checks: victory and defeat conditions. (The boss schedule and relocation run in the spawn director, step 7.)
   - **Victory (phase 4c-2)** is checked right after the kills of step 7: a stage boss was defeated and no boss lives. Enemies, shots, hazards and the ring are then removed without rewards, the player becomes invulnerable, nothing spawns, and level-ups are not shown. After 1.5 s the run ends with `RunOutcome.Victory`. A death earlier in the same frame has already ended the run.

The level-up interface is opened only after step 8. If the run ended during the frame, the queued level-ups are discarded and `EndRun` proceeds: a run end takes precedence over a level-up earned in the same frame.

HUD updates happen in `LateUpdate` and only for values that changed.

Every system reads positions written earlier in the same tick, so no system queries positions from a previous frame. If Physics2D is later selected for projectile hits, its simulation and queries must be placed so that queries see this frame's positions (Section 9.3).

### Pause model

**Status:** [Agreed] unless marked

- `PauseController` maintains a set of active pause reasons: `PauseMenu`, `LevelUp`, `AppBackground` and `RunEnded`. The last one is added when the run ends and never removed, so anything animated by scaled time freezes behind the Results screen.
- While any reason is active, `Time.timeScale` is 0 and the gameplay tick does not run. Gameplay resumes only when every reason has been cleared.
- UI animation uses unscaled time.
- **Level-up:** the interface keeps the game paused until a choice is made and gameplay resumes immediately afterwards. If several levels are gained at once, they are queued and presented one at a time. The pause button is hidden while the level-up interface is open. The back action has no effect on it.
- **Pause menu:** the back action resumes gameplay.
- **Background and resume:**
  - When the application enters the background during `Playing`, the `AppBackground` reason is added, unsaved data is saved, and the session is marked to show the pause menu on return.
  - On return, the pause menu opens (adding `PauseMenu`) before `AppBackground` is removed, so no gameplay frame runs unpaused.
  - If the level-up interface was open, it is preserved and the pause menu is not shown.
  - During Results, nothing changes.
- **Focus loss** without backgrounding (notification shade, system dialogs, app switcher, screen lock) is treated like entering the background (agreed 2026-12-09): `StageRoot` routes both `OnApplicationFocus(false)` and `OnApplicationPause(true)` to `PauseController.EnterBackground()`, and the return to `ReturnFromBackground()`; repeated calls act as one. The callbacks are logged in Editor and Dev builds for device checks.
- **Implementation:** `PauseController` (plain C#) holds the reasons and the background and back-action flows; `StageRoot` applies it to `Time.timeScale`, ticks the run only while not paused, reads the back action (the Escape key) during `Playing`, and restores `Time.timeScale = 1` when destroyed. Visuals timed with `Time.time` freeze while paused, because `Time.time` stops at time scale 0. No pause reason is added after the run has ended.

## 7. Gameplay systems

### 7.1 Player and camera

**Status:** [Agreed] unless marked

- The player moves by Transform from the joystick vector. The player needs no Rigidbody2D: enemies pass through one another, contact damage uses distance checks, and the play-area boundary and obstacles use simple geometric checks (Section 7.10).
- The player tracks a current/last facing direction for fixed-direction attacks.
- Health, baseline regeneration, and defence belong to the player. The defence damage reduction is a single function in `Game.Core`: `DamageTaken = BaseDamage × 100 / (100 + Defence)`, with Defence clamped to zero or more. **[Open]** Values.
- Health is stored as a `float` and displayed rounded, so small hits are not lost to rounding. Healing is clamped to maximum health; the excess is wasted.
- When maximum health increases during a run, current health increases by the same amount and never exceeds the new maximum.
- The camera follows the player with a simple script. **[Open]** Camera behaviour near the play-area edge.
- **[Working Proposal]** Camera sizing keeps the short side of the visible play area constant in world units across orientations.
- Spawn positions are derived from the camera's visible bounds plus a margin, so spawning works in both orientations without orientation-specific logic. A position outside the play area or inside an obstacle is replaced by a valid position inside the play area.
- **Safe area:**
  - The game world renders edge to edge. The HUD root and every touch control are fitted to `Screen.safeArea` plus a fixed extra margin (about 16 dp), which also covers rounded corners and system gesture areas that the safe area may not include.
  - On Android 15 and later, Unity always renders into the display cutout and `Screen.safeArea` excludes it ([Screen.safeArea](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/screen/safearea)).
  - The fitted rectangle is recomputed when `Screen.safeArea` or the orientation changes.
  - Touch targets are at least 48 dp.
  - Layouts are verified with Device Simulator profiles covering different cutouts and aspect ratios (from 16:9 to about 20:9 phones, plus a 4:3 tablet), then on the test device.
- Touches that begin on a HUD control, such as the pause button, do not start the joystick.

### 7.2 Player stats (StatBlock)

**Status:** [Open]

**Phase 3a (implemented):** `PlayerStats` (Core) is deliberately minimal. Four explicit stats (max health, move speed, damage multiplier, pickup radius), each `base × (1 + Σ bonus × level)`, are recomputed when a passive level changes. The base values come from `PlayerHealth`, `PlayerMovement` and `PickupSettings`. It is not a modifier framework.

**Phase 3b-2 (implemented):** two more multipliers: `CooldownMultiplier = 1 − Σ bonus` (Haste) and `AreaMultiplier = 1 + Σ bonus` (Expanse). Like the damage multiplier, they reach skills through `RunSession` and `SkillTickContext`, set by `StageRoot.ApplyStats`. Cards keep showing base values.

**Phase 5b (implemented):** permanent upgrades.

- An `UpgradeDefinition` (Core) has an ID, a group and a list of levels, each an `UpgradeEffect`, an amount and a price. `UpgradeTotals` sums the bought levels per effect. A new upgrade needs only an asset in the `ContentCatalog`; a new kind of effect needs an enum value, a text key and the place where it applies.
- **Formula:** `(base + flat) × (1 + permanent %) × (1 + Σ passive bonus × level)`; cooldowns `(1 − permanent %) × (1 − Haste)`, at lowest 0.63. Groups multiply, bonuses within a group add.
- `StageRoot` reads `ProgressionService.Totals()` once at the start of a run and passes it on: `PlayerStats` (health, damage, area, cooldown, pickup radius), `PlayerHealth.ApplyUpgrades` (regeneration, defence), `RunSession.Upgrades` (health pickups, XP) and `EnemySystem.StrongEnemyDamageMultiplier` (bosses and elites, stored on the enemy at its spawn, so burn ticks are included).
- The XP bonus carries fractions over, so it counts on pickups of 1 XP.
- **Skill upgrades (phase 5d)** are `UpgradeDefinition`s of the group `Skill` that name the skill they belong to. `ProgressionService.Totals(skill)` sums one skill's levels; `SkillSystem.UpgradesFor` gives them to each `SkillInstance`, which keeps them when it evolves. `SkillTickContext.For` multiplies the skill's damage, cooldown and area into the player's multipliers, so the lowest cooldown is 0.58. The other effects are read by the behaviour that has them.

The general stat model stays **intentionally undecided** until the actual player stats, passive effects, and permanent upgrades are listed. Do not build a generalized formula or modifier framework before then.

Constraints that already apply:

- Stats are derived from three sources: base values, permanent upgrades (applied at run start), and in-run passive upgrades.
- Derived values are recalculated from their sources when a source changes; they are never stored in ScriptableObject assets.
- The maximum-health rule in Section 7.1 applies.

### 7.3 Damage and contact

**Status:** [Agreed]

- All damage to the player goes through one path that applies the defence reduction.
- Each `EnemyDefinition` has a **contact range**. An enemy deals contact damage when its distance to the player is within that range and its cooldown has expired.
- The contact range must be longer than the behaviour's stopping distance, or that enemy could never damage the player. An EditMode content test enforces this for every enemy definition; it is a test rather than an Editor warning because `EnemyDefinition` (Core) cannot see the behaviour's stopping distance (Runtime). The range does not limit how many enemies hit at once: in a measured crowd of 50 Chasers, 31 stood exactly at the stopping distance and 38 within 1.1. Every touching enemy may hit, and the danger is balanced through contact damage values.
- **[Working Proposal]** Chaser starting contact values: range 1.1 world units (just beyond its stopping distance of 1.0), damage 1, cooldown 1 second. With these, a player standing still inside a full crowd of 50 Chasers loses about 38 health per second; 8 Chasers deal about 8 per second.
- Each enemy has its own contact-damage cooldown, stored on its Enemy component. There is no global post-hit invulnerability window.
- Ranged enemy attacks must not hit the player from outside the visible play area.

### 7.4 Enemies

**Status:** [Agreed]

**`EnemySystem`** owns:

- spawning on request from `SpawnDirector`,
- pooling (`ObjectPool<T>`),
- the registry of active enemies used by targeting and area queries,
- the centralized per-frame update in a predictable order,
- despawning. Removal is deferred until the iteration ends and uses swap-remove.

**`Enemy` component** owns its runtime state: its definition reference, current health, contact-cooldown timestamp, its behaviour-state object, and cached component references. It has **no `Update()` method**; `EnemySystem` calls its update logic. Its state remains visible in the Inspector for debugging.

**Behaviours** are stateless ScriptableObject strategies (for example chase, ranged, charger, exploder, mini-boss, stage boss):

- A behaviour asset contains only private serialized configuration with read-only accessors.
- `CreateState()` returns a new behaviour-specific state object. The Enemy component stores it; it is reset when the enemy is reused from the pool.
- `Tick(enemy, state, context, deltaTime)` receives everything it modifies as parameters. A behaviour never writes to its own fields.
- An EditMode test fails if any behaviour class declares an instance field other than private serialized configuration.
- Bosses use the same mechanism. Their attack patterns are small enum-based state machines inside their behaviour state.
- The second mini-boss appearance uses the same archetype and attack patterns. Its numerical multipliers are applied to the Enemy instance at spawn, never to the asset.

Enemy Gold rewards are configured per enemy definition (probability and amount, which may vary by identity/type and strength or encounter role) and are added directly to Run Gold on death. **[Open]** Reward model and values.

Enemies are allowed to overlap and pass through each other. **There is no physical enemy-to-enemy collision:** no Rigidbody2D, colliders, or Physics2D are used between enemies.

**Chaser soft separation.** The Chaser's behaviour adds a subtle, configurable push between nearby Chasers so that they do not end up at exactly the same position:

- Chasers still pursue the player directly and overlap substantially. The push is capped at a small fraction of their move speed, so the chase always dominates.
- It must never create a hard minimum distance, a rigid formation, a circular barrier around the player, or collision-like behaviour.
- It is specific to the Chaser behaviour. Other enemy behaviours are not assumed to use separation.
- It must remain lightweight and allocation-conscious: simple distance checks against the `EnemySystem` registry during the enemy's tick.

Current accepted Chaser values, for reference:

| Setting | Current value |
|---|---:|
| Chaser speed (world units per second) | 2.7 |
| Player stopping distance (world units) | 1.0 |
| Separation Distance (world units) | 0.52 |
| Separation Strength | 2.6 |
| Max Separation Speed Fraction | 0.13 |
| Crowd Stop Variation (world units) | 0.35 |

Crowd Stop Variation lets some Chasers in an overlapping group stop up to this much farther from the player, so the edge of the crowd is less uniform. A lone Chaser always stops at the stopping distance.

These are configurable prototype tuning values, not fixed global balance rules. The speed is set on the Chaser's enemy definition and the other values on its behaviour asset. They may be adjusted when final sprites or gameplay balancing justify it.

- **Phase 4b (implemented):**
  - `EnemyTickContext` carries the camera's visible area and the `EnemyProjectileSystem`. `IsOnScreen(p)` is true inside the visible area shrunk by 0.5 units (and always true when no area is given, as in tests).
  - **Runner and Heavy** are enemy definitions on the chase behaviour; no new code.
  - **`RangedBehaviour`:** moves toward the player while farther than the hold distance (6) or off screen, stopping at most 1 unit from the player; fires every 2 s while on screen, with a first delay spread by the registry index so a group does not fire in sync. While it is off screen its next shot keeps being pushed back, so after coming into view it waits 1–2 s (still spread) before firing (final review fix). Ranged enemies closer than 0.9 units push gently apart, at most 30% of their move speed (a little more than the Chaser's 0.52 and 13%), so a group never stacks into what looks like one enemy firing a stream (user's device tests: no push stacked them, 1.5 units at full speed pushed too hard). Shot damage is 3 × the enemy's `DamageMultiplier` (the minute's strength).
  - **`ChargerBehaviour`:** a per-enemy state machine (Approach → WindUp 0.6 s → Dash → Recover 0.8 s, then a 3 s cooldown). The wind-up starts only on screen, within 6 units and with the cooldown ready; it locks the direction and shows the warning line. The dash ends by distance (12 × 0.45 = 5.4 units, each step × `MoveSpeedMultiplier`), so its length does not depend on frame timing. A stun pauses the machine: the skipped time is added to the phase end and the cooldown when the behaviour runs again.
  - **Warning line:** a disabled "Telegraph" child sprite on the shared enemy prefab. `Enemy.ShowTelegraph(direction, length)` places it from the enemy along the direction; it is hidden on `Initialize`, `ResetForPool`, death and stun.

- **Phase 4c-1 (implemented):**
  - **Role and resistances:** `EnemyDefinition` has a `Role` (ordinary, mini-boss, stage boss), a stun resistance (multiplies a stun's duration; 0 = immune) and a slow resistance (multiplies a slow's strength). `EnemySystem.ApplyStun` and `ApplySlow` apply them. Bosses use 0 and 0.5.
  - **Prefab per definition:** a definition may name its own prefab, usually a **prefab variant** of `Enemy.prefab`; without one it uses the shared prefab. `EnemySystem` keeps one pool per prefab behind the single active registry, so targeting, skills and collision see no difference. `Enemy.SpawnSerial` is unique per spawn, so a holder can tell a reused pooled instance from the enemy it knew.
  - **Direction for the art phase:** each creature becomes a variant with its own sprite, animation and size. Crowd enemies use a light sprite-flipbook script, because an `Animator` per enemy is costly in large crowds; the few bosses can use an `Animator`.
  - **`BossBehaviour` and `BossAttack`** (phase 4c-2; replaced the mini-boss's own class): every boss is one `BossBehaviour` asset with a list of `BossAttack` assets.
    - The behaviour owns what all bosses share: chasing, the gap between attacks, the order (fixed, or shuffled without repeats), recovery, a rest after a number of attacks, and a shorter gap at low health.
    - An attack begins, ticks until it is finished, and may refuse to begin. It is stateless like a behaviour; what it needs while running lives in the boss's `BossAttackState`. `NotAfter` keeps two attacks apart, and `MayStartOffScreen` lets a boss that was outrun catch up.
    - **A new boss from known attacks is assets only; a new kind of attack is one small class.** Attacks today: `StrikeAttack` (a layout of circles turned toward the player: the mini-boss's slam and the stage boss's four strikes; `m_LowHealthSize` scales the whole layout below the low-health mark), `ChargeAttack`, `MeteorAttack`, `TeleportAttack`, `FlameWaveAttack` (two volleys since phase 7a; each starts where its lanes were drawn), `LavaAttack`.
    - **Mini-boss:** slam, charge, meteors in a fixed order. **Stage boss:** teleport, four strikes, flame wave, lava, shuffled, with a rest after 5.
  - **Boss health bar:** `BossHealthBar` is a child of the mini-boss variant, so ordinary enemies carry nothing. It undoes the boss's scale and redraws only when the health changes.
- **Phase 4c-2 (implemented):**
  - **Hidden enemies:** `Enemy.IsHidden` (a teleporting boss) is not drawn, deals no contact damage, and takes no hits or new statuses; its behaviour and a running burn go on. Skills choose and hit only `IsTargetable` enemies. `JumpTo` also resets the previous position, so swept hits do not catch a boss on its way.
  - **Elites:** `EnemySystem.Spawn(…, elite: true)` applies the one `EliteSettings` asset. `Enemy` exposes its own size, contact range, resistances and rewards, and code that deals with a living enemy reads those instead of the definition. The golden ring comes from `EliteMarkerPool`, so ordinary enemies carry nothing.
  - **`ExploderBehaviour`:** starts an ownerless strike near the player and despawns when it lands. `EnemyTickBehaviour.OnKilled`, called only by the kill handler, gives a killed exploder its explosion; culled, burnt and cleared ones have none.

### 7.5 Spawning and encounters

**Status:** [Agreed]

- `SpawnDirector` reads the selected `StageDefinition`: time-based spawn entries (enemy type, time window, weight), a maximum number of enemies alive, and the boss schedule.
- The mini-boss appears around minute 5, its strengthened second appearance around minute 10, and the stage boss around minute 15. A scheduled boss spawn is never postponed because an earlier boss is still alive.
- The timer and ordinary spawning continue while bosses are alive.
- `BossTracker` tracks spawned and defeated bosses. Victory requires defeating every spawned mini-boss and the stage boss. There is no automatic victory or failure at 15:00.
- Once the stage boss has spawned, ordinary enemy kills add no Run Gold; mini-boss and stage boss rewards are unaffected. The Gold fallback is unchanged; a DevTools long-farming test during balancing checks that its slowing gain stays insignificant.
- **Distant entities** (checked in tick step 8 with squared distances and the camera's visible bounds):
  - An ordinary enemy more than `DespawnMargin` (2) outside the view is despawned through the normal deferred removal. No XP, Gold, drop, death effect, or `EnemyKilled` event is produced. `SpawnDirector` refills the freed population from the spawn entries active at the current time.
  - A mini-boss or stage boss that is off-screen and beyond the relocation distance is moved to an off-screen spawn position near the player, inside the play area. Its Enemy state (health, behaviour state) is kept.
  - The HUD's off-screen boss arrows read the living bosses from `BossTracker`.
- **Phase 4a (implemented):**
  - `StageDefinition.Spawning` (`SpawnSettings`) holds the spawn entries (enemy, time window, weight), the minute table of target living counts, the refill rate, the cap, swarm events, breather times, per-minute health and damage multiplier tables and the despawn distance.
  - `SpawnSchedule` (Core) gives the target (with breathers), the minute's strength multipliers, the due swarms (one per call, each once, also after a time skip) and the weighted pick.
  - `SpawnDirector` (Runtime) is owned by `RunSession` and ticked after the kills are resolved. It culls distant off-screen enemies without rewards, fires a due swarm in full (ignoring the cap), then refills at up to `RefillPerSecond`, banking at most one second's worth. Refill waits while the living total is at or above the target or the cap.
  - Swarm points sit just outside the view. A point outside the area or in an obstacle is mirrored across the view centre, else dropped.
  - Spawns pass the minute's health and damage multipliers to `EnemySystem.Spawn`. Enemies already alive keep their stats.
  - Kill rewards: each `EnemyDefinition` has a Gold chance and amount and a health-drop chance, rolled in `RunSession`'s kill handler.
- **Phase 4c-1 (implemented):**
  - `SpawnSettings.Bosses` lists boss arrivals (time, enemy); Stage01 has the mini-boss at 5:00 and 10:00. Each fires exactly once, one per tick, also after a time skip.
  - `SpawnDirector.SpawnBoss` spawns a boss off screen with the minute's multipliers and registers it with `SpawnDirector.Bosses` (`BossTracker`: the living bosses, and spawned and defeated counts per role). The developer tools use the same path.
  - Bosses ignore the cap, are never culled and do not count toward the refill target. One that is off screen and farther than `RelocationDistance` (22) is moved to a new off-screen point near the player, within 40° of the direction the player is running in (any direction when they stand still).
  - A spawn entry may have a `MaxShare`: the refill skips it while that share of the living target is already of its type. Stage01 limits ranged enemies to 0.2. Without it they outlived everything else and filled the screen (23–29 ranged against 1–8 Chasers in a play-mode measurement; 6–13 with it).
  - A boss kill starts a breather. Stage01 no longer has clock breathers at 5:00 and 10:00.
- **Phase 4c-2 (implemented):**
  - **`StageBossEncounter`**, owned by `RunSession`, begins when a stage boss arrives (`SpawnDirector.BossSpawned`) and ends with victory or the developer Clear. `StageDefinition.StageBoss` (`StageBossSettings`) holds the ring, the crowd and the waves. At `ShrinkAtHealth` of the boss's health the encounter calls `StageWorld.ShrinkArena` every tick until the ring has its small radius, except while the boss is gone for a teleport (phase 7a).
  - Begin: raises the arena (Section 7.10), burns the crowd, and brings other living bosses inside. While it is active the director neither refills nor sends swarms; culling, relocation and boss events go on. The encounter keeps its own crowd and waves.
  - `BossEvent.Escorts` lists the elites that arrive with a boss. Elites are relocated instead of culled and do not count toward the target.
  - `SpawnEntry.NotDuringBosses` pauses an entry while a boss lives (exploders).
  - Ordinary enemies and elites give no Gold while the encounter is active.
- **Phase 5c (implemented):**
  - **Refill around a running player** (faster than 1 unit/s): the side of the view along the stronger axis of the movement with a 70% chance, else one of the two beside it; a random point along that edge. Along the view's short axis the chance is 40%, the middle fifth of the edge ahead stays empty, and the sides are used only in their front half. The point lies at least 1.5 units from the last eight where there is room. Standing players keep the random direction.
  - **Culling** measures from the view's edge. Swarm enemies (`Enemy.AwaitsView`) keep the old limit, `DespawnDistance` (18) from the player, until they were on screen, and so does everyone during the stage boss fight.
  - **Calm before the stage boss:** `StageBossEncounter` makes the director hold a due stage boss. `TickCalm` pulls the XP, waits until it arrived and no level-up is pending, then for `StageBossSettings.CalmSeconds` (1.5), and releases the boss. The director neither refills nor sends swarms meanwhile. A boss from the developer tools skips it.
  - `SpawnSettings.CrowdDamagePerMinute` multiplies the damage of refilled and swarm enemies only, so the late minutes can be tuned without the bosses.
  - Stage01 limits chargers to 0.06 of the target.
- **[Open]** Spawn rates, the enemy population cap, boss stats, and the despawn and relocation distances (set during balancing).

### 7.6 Skills, passives, and evolution

**Status:** [Agreed] unless marked

- `SkillDefinition` holds the ID, element (Fire, Ice, Wind, Earth/Stone, or none), text keys, icon, per-level data for five levels, the designated passive, the evolved form, and its behaviour.
- `SkillInstance` (runtime) holds the definition, current level, and per-skill behaviour state, and raises an `Activated` event for views.
- Skill behaviours follow the enemy behaviour pattern: a stateless `SkillBehaviour` ScriptableObject (Core) creates a per-skill state object, and a `SkillTickBehaviour` (Runtime) ticks it. Behaviours hold only private serialized configuration, enforced by the same EditMode rule test as enemy behaviours. `SkillSystem`, owned by `RunSession`, ticks the run's skill instances in tick step 4 and starts with the character's basic attack.
- All damage to enemies goes through `EnemySystem.ApplyDamage`, which also starts the hit flash. The one exception is burn ticks, which `Enemy` deals to itself during its own tick without the flash (phase 3b-1).
- **Damage per skill (phase 7a):** every `SkillInstance` has a `SkillRecord` with the health its hits took (overkill does not count) and the seconds it was ticked. Behaviours pass it to `ApplyDamage`, projectiles carry it as `ProjectileSpec.Source`, and a burning enemy remembers it. An evolution goes on with the record. `SkillSystem.DamageTable` turns the records into shares and damage per second for the `StatisticsPanel` of the Results screen. `EnemyDefinition.GivesLevel` (mini-bosses) gives the XP of exactly one level at the kill.
- The prototype basic attack, `MeleeArcBehaviour`, swings on its cooldown toward the facing direction (locked at swing start). The arc stays active for a short window that matches its visual (0.25 s) and follows the player's position; every living enemy inside it during the window is hit once per swing, tracked by a reused per-swing hit set (Section 9.1). It swings even when no enemy is inside.
- Each skill's behaviour is a **hand-written class** with a small lifecycle (tick, level changed) using shared helpers for targeting, projectile spawning, and area damage. Shared code is extracted when a second or third skill needs it. There is no generic skill-composition system.
- The built-in basic attack uses the same skill rules as acquired skills.
- `PassiveDefinition` holds the ID, text keys, icon, and per-level effects that feed the player stats (Section 7.2).
- Evolution replaces the skill instance in the same slot with the evolved form. Its name, icon, visual effect, and attack behaviour change.
- **Phase 3b-1 (implemented):**
  - **Projectile skills:** Fireball, Icicle Shard and Gale Blade derive from `ProjectileSkillBehaviour`. On its cooldown a skill tries to fire, and the cooldown starts only when it fired, so a skill with no target fires as soon as one appears. Targets come from `SkillTargeting` (nearest, or every living enemy in range).
  - **`ProjectileSpec`:** each shot carries the projectile's speed, radius, growth over its range (Gale Blade and Tempest, 0.5; a returning blade narrows again on its way), damage, range, `MaxHits` (the total enemies it can hit) and its on-hit payload (burn chance, rate and duration; slow; explosion radius). Damage and burn rate already include the Might multiplier.
  - **Statuses** are per-enemy state in `Enemy`, applied through `EnemySystem.ApplyBurn`, `ApplySlow` and `ApplyStun`:
    - Burn ticks every 0.5 s without the hit flash; re-burning replaces the rate and end time but keeps the schedule.
    - A stronger slow replaces the active one; an equal one only extends it.
    - A stun skips the behaviour and contact damage.
    - Stuns and slows are scaled by the enemy's resistances (Section 7.4).
    - `Enemy.MoveSpeedMultiplier` feeds the movement behaviours.
    - Tint priority: hit flash > stun > slow > burn > the definition's tint.
  - **Skill pool:** `ContentCatalog.Skills` holds the acquirable skills offered as `NewSkill` choices.
- **Phase 3b-2 (implemented):**
  - **Tremor** pulses on its cooldown even with no enemies, and its wave runs outward for 0.4 s, following the player. It damages and stuns each living enemy once, when it reaches them (phase 7a; before, all were hit in the first frame and the pulse seemed to miss). `TremorBehaviour.WaveShare` says how far it is, for the hits and for the ring (`PulseRingView`, phase 5d).
  - **Orbiting Blades** keep per-instance state: angle, phase, and a dictionary of per-enemy next-hit times bounded by the enemy pool. The active and inactive phases follow the level table; a level change applies at once except the phase durations, which change at the next switch. `Snapshot` exposes the blade positions to the view.
  - **Skill views:** `SkillSystem.Added` fires once when a skill joins the run. `StageRoot` instantiates the definition's optional `ViewPrefab` under the player and initializes its `ISkillView`. The basic attack keeps its scene view until it evolves, when `StageRoot` deactivates it on `Replaced`.
  - **Icons:** `SkillDefinition.Icon` and `PassiveDefinition.Icon`, shown by `LevelUpCard` and `SlotRowsView`; a missing icon falls back to a coloured square.
  - **Tank spawns:** `EnemySystem.Spawn` takes a health multiplier; the developer overlay's "Spawn Tank" uses 10.
- **Phase 3c (implemented):**
  - `SkillDefinition` holds the evolution passive and the evolved form, itself an ordinary `SkillDefinition` whose behaviour asset has a one-level table.
  - The evolved forms reuse their base behaviours through optional configuration: `MeleeArcBehaviour`'s alternating direction (Twin Slash), `GaleBladeBehaviour`'s `Directions` (1, 2 or 4), and `OrbitingBladesBehaviour`'s outer ring (sharing the per-enemy hit interval; the inner ring is checked first), and `IcicleShardBehaviour`'s pit radius (Frost Storm; only the first shard of a volley carries it).
  - `SkillSystem.Replace` swaps an instance in place and raises `Replaced`. `StageRoot` destroys the old view (or deactivates the scene's basic-attack arc) and creates the new one.
  - `LevelUpFlow.PrepareEvolution` (developer tools) raises a skill to level 5 and adds its passive through the normal apply path.
- **Phase 5d (implemented):** the fifth levels of the skill upgrades.
  - **Full circle:** `MeleeArcBehaviour` counts its swings; `MeleeArcView` reuses its arrays when the angle changes. The **aftershock** is a timer in Tremor's state; the **thrown blades** (they replaced a burst of the orbit in phase 7a) are ordinary projectiles that leave from the outermost ring, every 3 s before Haste and only while the blades spin.
  - **Boomerang:** `ProjectileSpec.Returns` turns a projectile at the end of its range. It follows the player until it arrives (3 s at most), 1.6 times as fast and with half the damage, without a hit limit; the same enemy can be hit again every 0.4 s.
  - **Tremor's ring:** `PulseRingView` draws a thick, opaque ring that runs outward in 0.4 s, because at full strength a filled disc covered the screen more than once a second. It stays below the enemies (user decision). Explosions are drawn at 28% opacity for the same reason as the ring.
  - **Ice pits and explosions:** `SkillEffectSystem` pools `SkillEffect` sprites under the enemies. It is ticked centrally after the projectiles and uses no physics. Pits slow through `EnemySystem.ApplySlow`, every tick for 0.2 s, so an enemy that leaves is soon free again; an equal slow never shortens a longer one.
- **[Open]** Every skill, status and evolved-form value.

### 7.7 Level-up

**Status:** [Agreed] unless marked

`LevelUpService` is pure logic in `Game.Core` and covered by EditMode tests. Given the loadout, the definitions, and a random source, it generates choices according to the design documents:

- up to three valid normal choices (new skill, new passive, upgrade, eligible evolution);
- unowned skills or passives are not offered once their slots are full;
- maxed items are not offered, except a skill eligible to evolve, which appears as its evolved form;
- when no normal choices remain, exactly two fallback choices: Heal and Gold;
- one free reroll per run, unavailable while the fallback is shown.

`LevelUpScreen` presents the choices. The selection is mandatory and the queue presents multiple level-ups in sequence.

**Phase 3a (implemented):**
- `LevelUpService.Generate` picks up to three distinct candidates uniformly at random, or exactly Heal and Gold.
- `Loadout` holds the slots and levels.
- `LevelUpFlow` (Runtime) opens after the frame's run checks with the `LevelUp` pause reason, applies the choice, and offers the next pending level-up or closes. Nothing opens after the run ends.
- **Reroll:** it redraws with repeats allowed, and is unavailable with three or fewer candidates or during the fallback.
- Heal (20%) and Gold (25) live in `EconomyConfig`.
- **Card stat lines:** they come from `SkillBehaviour.DescribeLevel` and `StatLines`.

**Phase 3c (implemented):** `Evolve` is a candidate for a level-5 skill with an evolved form whose evolution passive is owned, at the same chance as any other card. `Loadout.ReplaceSkill` keeps the slot, marks the evolved skill level 6 (`EvolvedLevel`) and remembers the base skill, which is never offered or granted again.

**[Open]** The Heal and Gold amounts (starting values above).

### 7.8 XP, pickups, and projectiles

**Status:** [Agreed] unless marked

- `PickupSystem` owns pooled XP pickups. The magnet radius comes from the player stats. There are no physical Gold pickups.
- **XP pickup cap and merging:**
  - The number of active XP pickups has a soft cap.
  - While the cap is exceeded, `PickupSystem` performs a small, fixed number of merges per frame, so merging never causes a spike.
  - A candidate is a pickup that is off-screen, beyond the merge distance from the player, and not being pulled by the magnet. It merges into another candidate within the merge radius, which keeps its position and receives the combined XP. The visual tier follows the XP value.
  - XP is never deleted. If no merge is possible, the cap is exceeded.
  - **[Open]** Cap (set from device profiling), merge distance, and merge radius. Starting values: cap 300, merge distance 10 units, merge radius 1.5 units, at most 4 merges and 16 examined pickups per frame.
- **Implemented behaviour (phase 2):** each enemy killed in step 7 drops one pickup worth its definition's XP reward (Chaser 1; 0 drops nothing) and raises `RunEvents.EnemyKilled`. A pickup inside the pickup radius flies to the player, accelerating from the player's speed to a maximum above it, and keeps flying once pulled. All XP goes through `RunSession.AddXp`, which raises `RunEvents.LevelGained` once per level gained. Starting values, **[Open]**: pickup radius 1.5, collect radius 0.3, pull speed 5 → 12 units/s at 20 units/s². The pickup radius is a `StageRoot` setting until StatBlock exists. The pull's maximum speed (12) stays above the player's speed: player speed bonuses are planned at no more than +20–40% (about 6–7 units/s; user, 2026-12-09).
- `RunState` (Core) holds the level, XP within the level, and pending level-ups; until the phase 3 level-up interface exists, gained levels only accumulate there. The run lifecycle enum is `RunPhase` (Playing, Ended) on `RunController`.
- The XP curve is evaluated from configuration in `EconomyConfig`. **[Open]** XP curve and values; current curve: `5 + 3 × (level − 1) + 0.25 × (level − 1)²` XP per level, rounded. Level expectations from the design documents (approximately Level 40 at baseline, approximately Level 45 with bonuses, no cap) are balancing targets, not code limits.
- **Health pickups (phase 4a):** `PickupSystem` has a pickup kind. Health pickups are pulled like XP but never merge and give no XP; each one collected heals `EconomyConfig.HealthPickupFraction` (15%) of maximum health, wasted at full health.
- **Phase 5c:** `PickupSystem.PullAllXp` sends every XP pickup on the ground to the player: the remaining way in the remaining time, 2 s at most, so it also reaches a running player. Later drops stay. It is the base for the deferred magnet item. An ordinary enemy drops no health pickup for `EconomyConfig.HealthPickupInterval` (30 s) after the last one.
- `ProjectileSystem` owns pooled projectiles, their movement, range, piercing state, hit detection (Section 9.2) and the burn rolls (its own `System.Random`; each hit and each explosion victim rolls independently). It is ticked in step 5. Projectiles ignore obstacles.

### 7.9 Run Gold and HUD

**Status:** [Agreed]

- `RunState` holds Run Gold. Sources during a run: enemy kills and the Gold fallback choice. The victory reward is added at settlement.
- The HUD shows a compact Run Gold counter at the top, updated immediately when Run Gold changes. No floating text, coin objects, or reward animations.
- HUD contents (from the design documents): the health bar, level and XP bar, Run Gold counter, run timer, the icons of owned skills and passives with level pips (1–5) and an evolved-form marker, the pause button, a health bar above each living boss, and off-screen boss direction indicators.
- **Placement:** the player's health bar is a world-space bar above the character, drawn above enemies; the XP bar spans the top of the safe area with the level text at its right end. The development overlay sits below the XP bar.
- **Off-screen boss arrows** (`OffscreenBossArrows`, phase 4c-1): a fixed set of three arrows under the safe-area root, behind the other HUD elements and below the XP bar. Each living boss with no part of its body on screen gets one at the rect's edge (`ScreenEdgeRules`), turned toward it, with a colour and size per role.
- **Evolved-form marker:** an evolved skill's five slot pips turn gold (phase 3c placeholder; refined with the visual design).
- **Layout:** the top row holds the pause button (left), the run timer (centred) and Run Gold (right). The XP bar sits below it, and under the bar's left end are the active and passive slot rows (`SlotRowsView`, updated on loadout changes).
- **Run timer:** it counts down from `StageDefinition.BossTime` to 00:00, rounded up to the whole second; at the boss time it turns red and stays at 00:00.
- **Pause screen:** a full-screen dim overlay with Resume, Settings and Abandon Run. Abandon Run opens a confirmation; Keep Playing sits where Abandon Run was, so a double tap does not abandon. Any pause change, such as leaving the app, closes Settings and the confirmation.
- **Results screen:** fades in over 0.5 s of unscaled time; Continue and the back action are ignored until then. One centred column fits both orientations.
- HUD elements update when their values change (events or dirty flags), not every frame. The timer text updates once per second. Numeric text uses allocation-free TextMeshPro `SetText` overloads. Frequently changing HUD elements use a separate canvas from static UI.
- **Damage feedback:**
  - A short tint on the player sprite, started from `PlayerDamaged` and rate-limited to at most one every 0.3 seconds. This keeps it within the WCAG 2.3.1 limit of three flashes per second ([reference](https://www.w3.org/WAI/WCAG22/Understanding/three-flashes-or-below-threshold.html)).
  - No screen shake for ordinary hits.
  - Low health (below about 30%) shows a static screen-edge tint that changes only when it crosses the threshold, so it costs nothing per frame.

### 7.10 Play area and obstacles

**Status:** [Agreed] unless marked

- `StageDefinition` defines the play-area bounds. The player's position is clamped inside them.
- Obstacles are static. No Physics2D is used: obstacle collision is resolved with simple geometry after movement.
  - The player and every enemy push out of an overlapping obstacle along the contact normal. Only the part of the movement that points into the obstacle is removed, so movement slides around it.
  - There is no pathfinding. **[Deferred]** Boss pathfinding (for example grid A* for the few bosses) only if a stage's obstacles trap a boss in practice.
- Projectiles ignore obstacles.
- Spawn positions inside an obstacle are rejected and replaced. `StageWorld.FindSpawnPoint` tries several directions just outside the camera's view and returns the first point inside the area and clear of obstacles. If none qualifies, it resolves the candidates into the area and prefers one that is still off-screen.
- Obstacles are circles (agreed 2026-12-10). A static uniform grid of 4-unit cells, built once at run start (`ObstacleField`), keeps each entity's checks to the obstacles near it. Up to four push-out passes settle a circle that touches several obstacles. Other shapes are added only when a stage design needs them.
- The collision push-out and slide are pure functions in `Game.Core` (`CollisionRules`, `ObstacleField`, `StageWorld`) and covered by EditMode tests. The player (radius 0.5) resolves right after moving. Each enemy (radius from `EnemyDefinition`, Chaser 0.4) resolves after its behaviour and before its contact check.
- **Arena (phase 4c-2):** `StageWorld.RaiseArena` sets a circle around the player, shifted so that it fits the area but never so far that the player ends up outside (in a corner it reaches a little past the area), and removes the obstacles it touches for the rest of the run. `Resolve` and `FindSpawnPoint` keep *confined* circles inside it: the player and bosses, not other enemies. `ArenaRingView` draws it and hides the burnt obstacles. `ShrinkArena` tightens it around its centre and never widens it (phase 7a).
- **Layout (agreed 2026-12-10):** each stage has one fixed obstacle layout, the same every run.
  - The layout is generated in the Editor: the stage asset's Inspector has Generate and Clear buttons, a "placed N of M" status and a preview map. The result is saved in `StageDefinition` as plain `ObstacleData` (position, radius), editable by hand and unaffected by later generator changes.
  - The generator uses rejection sampling with a seeded `System.Random`.
  - Prototype stage: a 300 × 300 play area centred on the origin, about 60 s to cross.
  - Generation settings, all **[Open]** starting values: seed 1, 400 obstacles, radius 0.6–1.6, minimum edge gap 3, start clear radius 10, edge margin 2.
- **Edge placeholder:** the camera keeps the player centred; outside the area the ground is dark and a light line marks the border. **[Open]** The final edge visuals and camera behaviour, decided with the art style.

## 8. Data and content

**Status:** [Agreed] unless marked

### Definitions versus runtime state

- `StageDefinition` exists from phase 2 with `BossTime` (seconds until the stage boss; prototype 900); phase 4 adds the spawn schedule, bosses and play-area size.
- Authored content is defined in ScriptableObject assets: `SkillDefinition`, `PassiveDefinition`, `EnemyDefinition`, enemy behaviour assets, `StageDefinition`, `UpgradeDefinition`, `EconomyConfig` (initial Gold, fallback amounts, XP curve parameters), and `SoundDefinition`.
- Definition fields are private and serialized, exposed through read-only accessors.
- **ScriptableObject assets are never modified at runtime.** In the Editor, changes made to an asset during Play mode are written to the asset file; in a build they are lost. Runtime state lives in components and plain C# objects.
- Mutable state examples: `SkillInstance`, the Enemy component, `RunState`, the player profile (wallet and upgrade levels), settings values.

### Catalog and IDs

- A `ContentCatalog` ScriptableObject asset references all definitions. It is provided through a serialized reference on the `AppRoot` prefab and passed through the composition roots (Section 4); it is not a separate service and is not modified at runtime.
- Where lookup by stable string ID is needed (for example matching saved upgrade IDs to their definitions), the consuming service builds its own read-only lookup from the catalog during initialization. No cache is stored in the asset.
- Save data refers to content only by stable ID, so renaming assets does not break saves.
- EditMode tests verify that IDs are unique and that every text key referenced by definitions exists in the text table.
- No custom editor tooling is required; the default Inspector is sufficient.

## 9. Collision and spatial queries

### 9.1 Settled approaches

**Status:** [Agreed]

| Use case | Approach |
|---|---|
| Nearest-enemy targeting | Distance check (squared distance) against the `EnemySystem` registry, limited to the skill's targeting range |
| Area damage | Distance check against the `EnemySystem` registry, to the enemy's edge (its collision radius is added to the skill's radius) |
| Melee arc | Squared-distance check for reach plus a dot-product check of the direction to the enemy centre against the cosine of the arc's half-angle (`ArcRules`); an enemy whose circle touches the arc counts, also across its sides; boundaries inclusive; no trigonometry per enemy |
| Player contact | Each enemy performs its contact-distance check during its tick, invoked centrally by `EnemySystem`, after its movement. Enemy components have no individual Unity `Update()` methods |
| XP pickup magnet | Distance check against the `PickupSystem` registry |
| Enemy–enemy | **No physical collision.** Enemies may overlap. Only Chasers apply a subtle soft separation, using distance checks against the `EnemySystem` registry (Section 7.4) |
| Player/enemy–obstacle | Geometric push-out and slide against static obstacles found through a static grid (Section 7.10). Projectiles ignore obstacles |
| Distant entities | Squared distance to the player plus the camera's visible bounds (Section 7.5) |

Different use cases may use different approaches; there is no universal collision system.

### 9.2 Projectile hit detection

**Status:** [Agreed] — implemented in phase 3b-1 (relative swept test below); revisited only if profiling or play shows a problem

**Implemented (phase 3b-1):**
- Each frame, each projectile's path from its previous to its new position is tested against every living enemy, **relative to the enemy's own movement that frame**: from `start − enemy.PreviousPosition` to `end − enemy.Position`.
- A hit means the closest point of that relative segment is within the projectile radius plus the enemy's collision radius. This covers fast projectiles and crossings with oncoming enemies.
- Hits are sorted along the path (insertion into a reused list) and applied in order until `MaxHits` is spent.
- The step is clipped at the projectile's range, so nothing beyond the range is hit. A projectile with a blast radius explodes there, and the blast does reach past it (phase 7a).
- A per-projectile hit set prevents double hits; pooled projectiles reset their hit set, hit count and travelled distance.
- The tick allocates nothing once warm (EditMode test).

Requirements that any future change must keep:

- **Fast projectiles** must not pass through enemies between frames.
- **Moving enemies:** moving-projectile versus moving-enemy cases stay covered by tests (the relative swept test handles them).
- **Piercing projectiles** hit each enemy at most once.
- **Pooled projectiles** reset their hit set, hit count and travelled distance when reused.
- Hit detection allocates nothing per frame (Section 13).

**Enemy shots (phase 4b):** `EnemyProjectileSystem` is a separate pooled system rather than a mode of `ProjectileSystem`, so the player's per-frame loop stays unbranched. Each shot's step, clipped at its 12-unit range, is tested against the player with the same relative sweep: from `start − playerPrevious` to `end − playerCurrent`, against the shot radius 0.25 plus the player's collision radius. A hit applies `PlayerHealth.TakeDamage` once and despawns the shot; the range despawns it. Shots ignore obstacles. The tick allocates nothing once warm (EditMode test). This settles the "revisit with the ranged enemy" item of Section 17.

**Waves (phase 4c-2):** a wave is a wide enemy shot: a straight front across its flight direction that grows with the distance travelled. It hits once, when the player's circle touches the area the front swept this frame relative to the player (`CollisionRules.CircleTouchesSweep`), so it does not tunnel. It is drawn as wide as it hits and vanishes with its owner.

Alternatives, considered only if profiling or play shows a real problem: a simple spatial grid built from the registry, Physics2D overlap or cast queries, or trigger callbacks.

### 9.3 If Physics2D is selected later

**Status:** [Open] — applies only if Physics2D is selected

- Bodies with colliders are moved through their Rigidbody2D, not their Transform ([Rigidbody2D.MovePosition](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/moveposition)). `MovePosition` takes effect at the next simulation step.
- The simulation must run before any query that needs current positions. The choice of `SimulationMode2D` ([reference](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/simulationmode2d)) is made at that time; no custom simulation or fixed-step architecture is committed now.
- Avoid relying on `Physics2D.SyncTransforms()`; it should be unnecessary when physics objects are never moved through their Transforms.
- Use the `List<Collider2D>` overloads of overlap and cast queries: they resize instead of truncating results ([OverlapCircle](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/physics2d/overlapcircle)). Do not use the older `NonAlloc` methods or the allocating `...All` methods.
  - Initial capacity: the stage's maximum number of enemies alive plus bosses, set at run start, so normal gameplay cannot grow the list.
  - Clear the list before each query.
  - Development builds log a warning if a query grows a list (this indicates an incorrect filter or cap).
  - Capacity is changed only at run start, never during a frame.
- Filter queries with a `ContactFilter2D` layer mask built once per run.
- Trigger callbacks between two kinematic bodies require `useFullKinematicContacts` ([reference](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/usefullkinematiccontacts)); callback timing and continuous detection behaviour are verified on device before relying on them.

### 9.4 Ground hazards

**Status:** [Agreed] — implemented in phase 4c-1

`EnemyHazardSystem` owns pooled hazards that lie on the ground, detached from whoever started them. It is ticked with the enemy shots, before the death check, and allocates nothing once warm.

- **Strike:** a circle with a delay. At the end of the delay it hits the player once if their centre is within the radius plus their own radius.
- **Meteor:** a strike with a rock that falls onto the marker while it counts down; the hit rule is the same.
- **Pool (phase 4c-2):** a strike's warning, then a burning area for a duration. It burns at a fixed interval while the player's *centre* is inside, the first time at once. Walking past its edge is safe.
- **Lane (phase 4c-2):** a warning only, widening from its start to its end like the wave it announces (Section 17).
- **Owner:** optional. A hazard whose owner died, despawned or was reused (spawn serial) disappears without hitting. A hazard without an owner lives on, for example an exploder's blast.
- The outline is a world-space `LineRenderer`, so its width does not depend on the radius.

## 10. Local persistence

**Status:** [Agreed] unless marked

- `profile.json` is implemented in phase 5a, `settings.json` in phase 6a. Each is a `SaveFile` of the `SaveService`, with the same safe writing and recovery.
- Persistence is local only. No backend, remote database, accounts, cloud saves, or online services. Builds from different clones use independent local saves.
- Two JSON files in `Application.persistentDataPath`, each containing a schema version:
  - `profile.json` — Gold balance and the best result per stage ID (phase 5a); purchased upgrade levels by stable ID (phase 5b; a level above the upgrade's maximum counts as the maximum). Fields added later read as their defaults, so they need no new version.
  - `settings.json` — the chosen language (empty until the player chooses) and the three volumes. A file without volumes gets the start values.
- Serialization uses `JsonUtility` with plain classes and lists (it does not support dictionaries or top-level collections) ([JSON serialization](https://docs.unity3d.com/6000.0/Documentation/Manual/json-serialization.html)).
- **Writing:** write `profile.json.tmp` and flush it to the disk, delete the old `profile.json.bak`, rename the main file to it, then rename the temporary file to the main one. At every moment the main file or the backup is whole.
- **Loading:** read and parse the main file, migrate older schema versions, then validate (clamp negative Gold, drop empty and duplicate IDs). Unknown IDs are kept, so a build without that stage does not delete its result. There is nothing to migrate yet: version 1 is the first.
- **Recovery:** if the main file is missing or broken, use the backup. A broken main file is deleted, and one that could not be read is set aside as `profile.json.unreadable`, so the next save cannot turn either into the backup. If both fail, create a fresh profile with the initial starting Gold (or default settings, which follow the device's language). No recovery UI in the prototype. While the main file is missing, a whole temporary file counts first: it is the newest save after a crash between the two renames. A backup that could not be read is set aside as `profile.json.bak.unreadable` before the next save.
- **A save that fails** (for example a full phone) does not stop the game: the changes stay in memory, `ProgressionService.HasUnsavedChanges` shows a text on Results and Stage Selection, and the save is tried again when Stage Selection opens, at the next change, and when the application goes to the background or returns.
- **Fresh profile:** created when no profile exists; it receives the player-facing initial wallet balance from `EconomyConfig`.
- **When to save:** the profile immediately after a purchase or settlement; settings at once when the player chooses; any unsaved data when the application enters the background.
- **Developer save reset** (development tools only): starts over with a fresh profile and opens the Main Menu. The settings start over too.
- No active run state is saved. If the application is terminated during a run, that run's Run Gold is lost; settlement already completed before Results is unaffected.
- No anti-tamper protection (offline, single-player).

## 11. Front end and navigation

**Status:** [Agreed] unless marked

- **Menu scene:** `MenuRoot` and a stack-based `ScreenNavigator` with Main Menu (Play, Settings, optional title/logo), Stage Selection (a `StageCard` per stage in the `ContentCatalog`, Play, the wallet, access to Upgrades, back to the Main Menu), Upgrades, and Settings. Buttons for screens that do not exist yet are disabled and say "Soon".
- **Stage scene:** HUD, LevelUpScreen, PauseScreen (Resume, Settings, Abandon Run with confirmation), SettingsScreen, and ResultsScreen.
- Navigation and back-action behaviour follow `PROTOTYPE_SCOPE.md`:
  - Main Menu → the application goes to the background (`moveTaskToBack`); Stage Selection → Main Menu; Upgrades → Stage Selection; Settings → the screen it was opened from; pause menu → resume; level-up → no effect.
  - Active gameplay without the pause menu → opens the pause menu.
  - Results → Continue → Stage Selection.
  - Abandon Run confirmation (and any future confirmation dialog) → cancel.
- **Settings screen** (phase 6a): one prefab, `SettingsScreen`, in both scenes. In a run `PauseScreen` owns it: it covers the pause menu, and any pause change closes it like the abandon question.
- Abandon Run, once confirmed, calls `RunSession.Abandon`.
- **Back action routing:** `MenuRoot` asks the navigator; `StageRoot` asks Results, then the pause screen (Settings, then the abandon confirmation), then the pause menu. A separate router class was planned and is not needed.
- **Upgrades screen** (phase 5b): `UpgradesScreen` shows a tab per `UpgradeGroup`, an `UpgradeCard` per upgrade and the selected upgrade's levels (`UpgradeText`: one text key per effect). Landscape puts the details beside the cards, portrait below them; both shrink to fit small safe areas such as a 4:3 tablet. Buying is locked for 0.3 s after opening, against double taps. The cards' area takes the height of the open tab's rows (six cards in Skills). Menu screens listen to the progression only while open.
- **Hard stage** (phase 5d): `StageDefinition.IsHard` shows the red layer of the `StageCard`. Its strength is the stage's own `HealthPerMinute` and `DamagePerMinute` tables: the defaults in `SpawnSettings` times one factor each, pinned by a test.
- Only screens with meaningful logic (Upgrades, LevelUp) separate logic from presentation; purchase logic lives in `ProgressionService`.
- The Android back action reaches the Input System as Escape on the test device (Android 11). **[Open]** Predictive back on Android 13 and later; `androidPredictiveBackSupport` is off.

## 12. Localization, audio, and settings

### Localization

**Status:** [Agreed] unless marked

- A single tab-separated text table with columns: key, English, Turkish, at `Assets/_Project/Localization/strings.txt` (a `.txt` extension, because Unity does not import `.tsv` as a text asset). `AppRoot` loads it, and `App.Services.Localization` reaches roots only.
- `LocalizationService` loads the table at startup and exposes `Get(key)` and `Format(key, args)`.
- **No static facade.** Scene roots pass the service to screens. Screens initialize their `LocalizedText` child components (TextMeshPro text plus a key), which refresh when the language changes and unsubscribe when disabled. Other texts are set when their screen opens or refreshes; the language can only change on the Settings screen.
- Gameplay systems use text keys only; they never need the service.
- Text keys are used from the first player-facing screens. A test requires both languages with the same placeholders for every key.
- **Turkish casing:** store text already cased in the table. Do not upper-case localized text in code and do not apply TextMeshPro's UpperCase style to localized text. Any unavoidable code-based casing uses Turkish culture rules when Turkish is active.
- **Values:** skills and upgrades describe their numbers in English form (`30% (2/s, 3 s)`); `LocalizationService.Value` rewrites them where they are shown (`TurkishValues`: `%30 (2/sn, 3 sn)`).
- **Font:** `Fonts/Game Font SDF`, a static atlas (point size 86, padding 9, 1024 × 1024) made from `Fonts/Aileron-Regular.otf`, with ASCII, the Turkish letters and the symbols in use. Aileron is CC0, so neither the repository nor the game has to show a licence for it. A test fails when a text needs a character that the atlas lacks, and when any other font or TextMesh Pro's sample emojis are in the project: files in a `Resources` folder ship with every build. Aileron has no arrow; `»` shows a change.
- **Long texts** shrink to fit (TextMeshPro auto size); `TextFitTests` checks the fixed texts, the Upgrades screen, the stage cards and the level-up cards in both languages.
- **Until the player chooses:** `Application.systemLanguage` Turkish → Turkish; any other language → English, at every start.
- Missing keys display a visible placeholder in development builds and log a warning.

### Audio

**Status:** [Agreed] unless marked

- An Audio Mixer with Master, Music, and Effects groups and exposed volume parameters.
- Settings store linear 0–1 values; `AudioService` converts them to decibels for the mixer.
- `AudioService` owns 16 voices for effects and two music sources, so that music fades from one piece to the next. `AppRoot` ticks it with unscaled time.
- **`RunAudio`** (one per run) turns the run's events into sounds: `RunEvents`, player health, `SkillInstance.Activated` for skills with a `SkillDefinition.Sound`, `SkillEffectSystem.Exploded`, `SpawnDirector.BossSpawned` and the level-up flow. A pause holds the sounds that play; sounds started during the pause are heard. The pause menu halves the music.
- `SoundCatalog` names the sound of every event. A sound is exchanged by exchanging the clips of its `SoundDefinition` in `Content/Audio`.
- `ButtonSounds` gives every button of a scene its click, after the screens created their cards.
- A `SoundDefinition` per sound specifies its clips, volume, pitch variation, maximum simultaneous instances and minimum interval; `SoundLimiter` applies them. What comes too soon is left out, not delayed.
- Sounds are not automatically attached to every attack, hit, or combat event.
- `Audio/SOURCES.md` lists the origin and licence of every file. The raw song and the candidates are outside the repository.
- **[Open]** The full game's sounds and music.

### Settings

**Status:** [Agreed]

- `SettingsService` holds the chosen language, applies it to localization and saves it. It also holds the three volumes and raises `VolumesChanged`; `AppRoot` passes them to the mixer. A slider changes the volume at every step and saves when released or when the screen closes.
- Settings is reachable from the Main Menu and the pause menu and returns to the screen it was opened from.
- No settings beyond the agreed basic set are required.

## 13. Performance approach

**Status:** [Agreed]

Performance is a priority. **Target (user, 2026-12-16):** 60 fps on the Redmi Note 8 Pro in landscape, never below 50 in the densest moments, with up to 150 ordinary enemies alive. 60 is also the most that phone's display can show. No advanced measurement system is built.

**Measured in phase 7c** (Dev build, landscape, a Stage 2 session of 20 minutes played by the user with every permanent upgrade, not charging): 59.8 to 60.0 fps in every full minute and at most 0.2% late frames. The case reached 42.5 °C at most, the phone reported no thermal throttling, and the battery fell from 48% to 43%. Nothing needed optimizing.

**Portrait** stuttered at 53 to 58 fps in play, with a late frame almost every second. The CPU worked only 5 to 8 ms per frame and waited the rest of the time for the display. Measured on the phone with an automatic run, one setting at a time:

| Portrait | Frames shown per second | Late frames |
|---|---|---|
| Optimized Frame Pacing on, HDR on (before) | 57.7 | 4.0% |
| Optimized Frame Pacing on, HDR off | 58.6 | 2.3% |
| **Both off (now)** | **60.0** | **0%** |

So **Optimized Frame Pacing is off**; landscape holds 60 without it too. **HDR is off** because nothing uses it without post-processing, and it costs an intermediate target and a copy per frame: the wait for the display fell from about 4.5 ms to 0.3 ms or less.

**How to measure again:** on this phone `adb logcat` shows the game's frame rate every second (`BufferQueueProducer … queueBuffer: fps=`), and `dumpsys SurfaceFlinger --latency <layer>` gives the time of every frame. A shell script started with `setsid nohup` keeps recording on the phone without the cable.

Practices applied from the start:

- Object pooling for enemies, projectiles, pickups, and effects.
- Centralized system updates instead of per-object `Update()` methods.
- Avoid unnecessary allocations in frequently executed gameplay paths, and use the Unity Profiler to identify whether allocations have a meaningful impact. Zero allocations is a guideline for hot paths, not a blanket architectural requirement.
- Event-driven HUD updates.
- Unlit sprites. Sprite atlases come with the full game's art.

Workflow:

1. Build the gameplay systems first.
2. Run the game on an actual Android device.
3. Use the regular Unity Profiler and basic frame-rate observation to find obvious bottlenecks.
4. Test demanding gameplay situations, paying attention to sustained performance and device heating.
5. Optimize the problems actually observed.

More specialized tools or detailed frame-time analysis are introduced only if the normal profiling workflow reveals a problem that needs them.

## 14. Testing

**Status:** [Agreed]

**EditMode tests** (rules in `Game.Core`, the systems and screens of `Game.Runtime`, and the shipped content):

- level-up choice generation, slot rules, evolution eligibility, fallback activation, reroll rules;
- Gold settlement, including victory, defeat, abandonment, and the exactly-once guard;
- save loading, validation, and recovery;
- defence damage reduction;
- obstacle push-out and slide geometry;
- XP pickup merging preserves the total XP;
- definition ID uniqueness and text-key coverage;
- the stateless behaviour rule (Section 7.4).

**Manual device checklist:**

- touch movement and joystick feel;
- back action on every screen;
- background and resume, including during the level-up interface;
- persistence of Gold, upgrades, and settings across restarts;
- both languages and both orientations on every screen (Device Simulator in the Editor, then the device);
- HUD and touch controls inside the safe area across several Device Simulator profiles;
- joystick touches near the screen edges do not conflict with the system back gesture;
- demanding gameplay over a full stage run, observing frame rate and device heating.

## 15. Developer tools and build profiles

**Status:** [Agreed]

- All developer tools live in `Game.DevTools`, which compiles only when `GAME_DEVTOOLS` is defined. Runtime code never references developer tools.
- Planned tools: frame-rate and entity-count overlay, skip to a stage minute, spawn a boss, grant XP or levels, +100 Gold, max upgrades and save reset (General tab, phases 5a and 5b), orientation switch. Tools are added when needed, not all at once.
- Two Android Build Profiles:

| Profile | Development Build | `GAME_DEVTOOLS` | Use |
|---|---|---|---|
| Android – Dev | On | Defined | Local development and device testing |
| Android – Tester | Off | Not defined | The APK under GitHub Releases |

- Build profile scripting defines are additive to project defines and apply to Editor and player code while the profile is active ([Build Profiles reference](https://docs.unity3d.com/6000.3/Documentation/Manual/build-profiles-reference.html)). Local Editor work uses the Dev profile. Switching profiles triggers a recompile.
- **`GAME_DEVTOOLS` must not be defined in project-wide scripting symbols** (Player Settings scripting define symbols or a `csc.rsp` file). It exists **only** in the Android – Dev profile. Because profile defines are additive, a project-wide definition would leak developer tools into the Tester profile.
- Verification (phase 0, after any change to scripting symbols or profiles, and before finishing every slice, because the Editor and its tests run with the Dev profile and cannot see code that needs `GAME_DEVTOOLS`): with Android – Tester active, the project compiles without the `Game.DevTools` assembly, and the resulting build contains no developer tools.
- Release step for tester builds: activate Android – Tester, build, and confirm that no developer tool is reachable.
- The development-only Gold override is not a player-facing Gold source and is not part of the eventual commercial build.
- **Developer Spawn tab (phase 4a):** a readout (time, target and cap, active count, next swarm, threshold), "+1 min" (`RunSession.SkipTime`; due swarms then fire one per tick) and a spawning on/off toggle. While spawning is off there is no refill, no swarm and no cull, so hand-spawned test enemies survive.

## 16. Implementation phases

**Status:** [Agreed]

| # | Phase | Requires | Produces | Validation |
|---|---|---|---|---|
| 0 | **Foundation:** project on 6000.3.11f1, URP 2D, Input System only, IL2CPP/ARM64, explicit frame-rate setting, assemblies, AppRoot bootstrap, Menu and Stage scenes, both Build Profiles, DevTools overlay, repository with ignore rules | — | An empty build running on the device | APK installs and runs; developer tools present in Dev and absent in Tester builds |
| 1 | **Movement, camera, orientation:** On-Screen Stick test, player movement, camera sizing, orientation switch, safe-area HUD root | 0 | Joystick decision | Touch feel on the device in both orientations |
| 2 | **Combat core:** `EnemySystem` with chasing enemies, pooling, basic attack (warrior melee arc) with the minimal skill structure, health, defence, contact range and cooldown, damage feedback, XP pickups, magnet and pickup cap merging, `PauseController`, run timer, `RunEvents` | 1 | A short playable loop | Plays on the device; pause and resume; early profiling of a crowded scene |
| 2b | **Play area and obstacles:** play-area bounds in `StageDefinition`, player clamping, static circle obstacles with push-out and slide, spawn-position validation | 2 | A bounded stage with obstacles | EditMode geometry tests; enemies slide around obstacles in a crowded scene without visible sticking |
| 3 | **In-run progression:** skills and passives with placeholder effects, `ProjectileSystem` with the starting hit-detection approach when the first projectile skill arrives (otherwise with the ranged enemy in phase 4), `LevelUpService` and tests, mandatory level-up interface with queue, reroll, three evolutions, Heal/Gold fallback, Run Gold counter, skill and passive HUD icons, `LocalizationService` with English and text keys | 2b | Complete in-run build progression | EditMode tests pass; play until the fallback appears; back action ignored during level-up |
| 4 | **Encounters and run end:** remaining enemy behaviours, `SpawnDirector` and stage schedule, distant-enemy removal and boss relocation, mini-boss appearances, stage boss, boss health bar and off-screen indicators, victory and defeat, enemy Gold (none from ordinary enemies after the stage boss spawns) and victory reward, Results with the settled Gold, pause menu with Abandon Run | 3 | A complete 15-minute run — gate: is the core loop enjoyable? | Full run on the device; settlement tests |
| 5 | **Front end and upgrades:** 5a `SaveService` and `ProgressionService` with the wallet and stage results, Main Menu, Stage Selection, navigation, Results → Stage Selection; 5b Upgrades screen with the general and warrior groups, applied at run start; 5c pacing; 5d skill upgrades and the hard Stage 2 | 4 | The complete player flow | Back action screen by screen; persistence across restarts |
| 6 | **Settings, audio, Turkish:** 6a Settings from both entry points, Turkish text, font with Turkish letters, language choice; 6b Audio Mixer and `AudioService`, sounds, saved volume settings | 5 | All supporting systems | Every screen in both languages and both orientations |
| 7 | **Feel and performance:** 7a balancing from statistics; 7b art deferred to the full game (`PROTOTYPE_SCOPE.md`, decision 71); 7c demanding-gameplay profiling and heating observation, background and resume, orientation evaluation documented | 6 | Prototype quality bar | `PROTOTYPE_SCOPE.md` completion criteria |
| 8 | **Portfolio packaging:** README (including the AI-assisted workflow statement), setup instructions, screenshots or capture, repository audit, tester APK | 7 | Shareable repository and test build | A fresh clone builds; no builds or secrets in the repository |

Phases 5 and 6 may overlap with phase 4 where convenient. Orientation support and text keys are maintained from phases 1 and 3 respectively, so they do not require rework later.

## 17. Open decisions and implementation-stage experiments

### Technical items to resolve during implementation

| Item | When | Notes |
|---|---|---|
| Predictive back on Android 13+ | When a phone with Android 13 or later is available | Off in the project settings; the ordinary back action works |
| Physics2D details (Section 9.3) | Only if selected | Not needed otherwise |
| Git LFS | When real assets arrive | Not needed for placeholders |

### Follow-ups from implemented slices

Decisions taken during implementation on the user's behalf, and review findings deliberately deferred. Each one names when it must be checked, so none of them surfaces unexpectedly. "Art pass", "visual design pass" and "phase 7 (art)" mean the full game's art since 7b was deferred (2026-12-16).

| Item | Origin | Check when | Notes |
|---|---|---|---|
| Swing visual inherits the player's scale | Basic attack (ruling) | When the player is scaled or flipped | Uniform scale 1 today. A non-uniform scale would make the fan stop matching the hit area; a negative-scale flip is harmless (the fan is symmetric) |
| Lingering arc instead of a swept blade | Basic attack (ruling, delegated by the user) | When the warrior swing animation is made | The hit area is the whole arc for its 0.25 s window, the genre's usual slash model; an animation is layered on top without changing the hit rule. Revisit only if the animation makes hits look early or late |
| Hit set and pooled enemies | Basic attack (ruling) | If active windows grow long | An enemy instance that dies and respawns from the pool within one active window is not hit again by that swing. Harmless at 0.25 s |
| No catch-up swings after a long frame | Basic attack (ruling) | Attack-speed passives | At most one swing per tick, the next scheduled from that tick. Fine at current cooldowns; revisit if very short cooldowns are ever reached |
| Near-zero joystick input gives a zero facing | Basic attack (ruling) | If a custom stick or deadzone change is made | `PlayerMovement` keeps the last facing only for exactly zero input; the stick's deadzone prevents tiny non-zero input today |
| Enemies hit just before defeat stay white | Basic attack (deferred minor); narrowed in the XP slice | When real enemy sprites and animations arrive | The death frame now stops after step 3, so it adds no white enemy; enemies hit in the last frames before death can still stay white behind the defeat overlay. The user judged this not a concern for now |
| Collected pickups removed immediately | XP pickups (ruling) | If another system iterates pickups during their tick | `PickupSystem` swap-removes while iterating backwards instead of deferring despawns; add deferral if a second iterator appears |
| Pickup cap and merge values | XP pickups (design) | If a phone misses the target of Section 13 | Starting values in Section 7.8 held 60 fps in 7c |
| XP can be added after the run ends | XP pickups (deferred minor) | If a non-developer caller of `RunSession.AddXp` appears | `AddXp` does not check the run phase. Only the developer "+XP" button can call it after defeat; the user judged that not a concern |
| Merged pickups vary in value within a tier | User feedback after the device test | Full-run playtest (phase 4) | Two pickups that look the same can give different XP after merging (genre-typical). Noticeable with "Spawn 50 pickups"; judge it in normal play, then consider more tiers if it matters |
| Merge partner search is linear | XP pickups (deferred minor; user: evaluate in performance testing) | If a phone misses the target of Section 13 | 16 donors × a full scan per frame; fine at the 300 cap |
| Developer overlay works while paused | Pause slice (design review) | If the overlay grows tools that should respect pause | IMGUI is not blocked by the pause screen; actions take effect on the first tick after Resume. Accepted for Dev builds |
| `RunTimer` exposes `SetBossTime` and `Refresh` publicly | Pause slice (ruling) | If the Runtime assembly gains `InternalsVisibleTo` for tests | Narrow them to internal then |
| HUD touch targets sized for the test device | Pause slice (review fix) | Tablets or very different densities | Buttons are 144 canvas units (≈ 52 dp at 440 dpi, canvas scale 1); a dp-based runtime size would adapt per device |
| HUD visual polish | User feedback after the pause device test | When real UI art arrives (phase 7) | The pause button (top-left corner), the XP bar below it (5% narrower) and the timer below that are placed and approved; their styling waits for art |
| Level-up choices are not reproducible from a seed | Level-up slice (ruling) | If replays or seeded runs are wanted | `LevelUpFlow` seeds from `Environment.TickCount`, so choices differ every run |
| Developer overlay measures widths every repaint | Level-up slice (ruling) | If the overlay shows up in profiling | `CalcSize` runs at draw time instead of cached widths; Dev builds only |
| Level-up can open over the pause menu | Level-up slice (deferred minor) | If a non-developer XP source can fire while paused | Only the developer "+XP" or "+1 Level" buttons can do it. Open only when `PauseMenu` is not active |
| Three music changes within a second | Audio 6b (review, deferred minor) | If a cut is heard | There are two music sources, so the oldest piece stops at once, for example when Continue is tapped right after a run ended |
| Developer Clear during the final boss keeps the boss music | Audio 6b (review, deferred minor) | If players can ever clear a boss | Developer tools only |
| Boss music, the calm, skills and buttons have no automated audio test | Audio 6b (review, deferred minor) | Next edit of `RunAudio` | Checked once in play mode in both orientations |
| Balance of the sounds | Audio 6b (user's test) | Full game | Accepted for the prototype after the music went down a little and the heartbeat up. Change the `SoundDefinition` assets; the mixer is only for the sliders |
| The sounds are for the prototype | Audio 6b (user decision) | Full game | The user chooses the effects and makes the music. Weakest now: hurt, boss death, defeat, explosion |
| The user's song in a public repository | Audio 6b (user decision) | Before a store release | `SOURCES.md`, `Fight - rights.txt` and the README reserve its rights. Check the store's disclosure rules for every asset |
| Sound delay on the phone | Audio 6b (ruling) | User's test | The DSP buffer keeps Unity's default (1024). If buttons or hits sound late, choose "Best latency" in the Audio settings |
| Level-up cards do not follow a language change while open | Settings 6a (ruling) | If the cards and the pause menu can ever be open together | Only the developer XP buttons can do that; the next choices are in the new language |
| `LocalizedText` on opening, closing and destruction is not tested | Settings 6a (ruling) | If a text stays in the old language or an error follows a scene change | EditMode tests send no OnEnable or OnDisable. Checked in play mode: changing the language in a run and after one raised no error |
| Developer taps pass through to the cards beneath | Level-up slice (deferred minor) | Next edit of the developer overlay | IMGUI taps also reach uGUI, so a tap on the expanded panel over the third card can pick it. Dev builds only |
| Level-up tests: fresh choices and an unspent reroll through the flow | Level-up slice (deferred minor) | Next edit of `LevelUpFlowTests` | Assert `ChoicesChanged` on the second set, and that `Reroll` with three candidates leaves the reroll unused |
| Small cleanups | Level-up slice (deferred minor) | Next edit of each file | Move `PlayerMovement.m_CurrentMoveSpeed` to the fields; the overlay keeps the old loadout subscription after leaving the Stage |
| Obstacle density | Play-area slice (design) | User's Editor and device test | 400 obstacles on 300 × 300 is about one per screen, and some screens show none. Raise the count in the stage asset and regenerate if the stage feels empty |
| Tightly hand-placed obstacles | Play-area slice (ruling) | When layouts are hand-edited | Two obstacles closer than an entity's diameter can hold it for a few frames while the push-out passes settle. An obstacle closer to the area edge than an entity's diameter makes the push-out and the edge clamp undo each other, so the entity keeps overlapping. The generator's 3-unit gap and 2-unit edge margin prevent both |
| Long frames can pass through small obstacles | Play-area slice (deferred minor) | If frame hitches are seen on device, or movement speed rises | At the 0.333 s maximum delta time the player moves 1.67 units, enough to cross the smallest obstacle. Clamp delta time or sub-step |
| Enemies write their transform twice per frame | Play-area slice (deferred minor) | If a phone misses the target of Section 13 | `Enemy` sets `Position` after the behaviour and again after `Resolve`, even when nothing changed |
| Stage Inspector warning wording and `Handles.color` | Play-area slice (deferred minor) | Next edit of `StageDefinitionEditor` | "Placed N of M" blames the area when obstacles were deleted by hand; the preview leaves `Handles.color` changed (use `Handles.DrawingScope`) |
| A throwing `RunEvents` listener could leave a dead enemy registered | XP pickups (review, declined) | When `RunEvents` gains listeners outside tests | Listeners must not throw; consider guarding step 7 if third-party listeners appear |
| Developer attack row may clip | Basic attack (deferred minor) | When values with decimals or reach ≥ 10 are used | The width sample assumes integer damage and single-digit reach |
| Enemy health not shown in the Inspector | Basic attack (deferred minor) | When debugging enemy health | `Health` is not serialized; add a debug mirror if needed |
| Spec Tick signature wording | Basic attack (deferred minor) | Phase 3 skills | The implementation passes the state separately, like `EnemyTickBehaviour`; the spec text omits it |
| Burn rolled per hit by `ProjectileSystem` | Skills slice 3b-1 (user decision, 2026-12-10) | When a skill needs a burn roll outside projectiles (Tremor stuns only) | The impact and each explosion victim roll on their own; the system owns its own `System.Random`, separate from the skills' random source in `RunSession` |
| Projectile hit set and pooled enemies | Skills slice 3b-1 (ruling) | If projectiles get long lifetimes | A pooled enemy that dies and respawns while a projectile flies is not hit by it again; the same accepted limit as the melee swing |
| Projectile skills need a `ProjectileSystem` | Skills slice 3b-1 (ruling) | If a projectile skill is ticked in a run built without one | `SkillTickContext.Projectiles` is null in tests that build `RunSession` without projectiles; projectile skills do not guard against it. The Stage always passes one |
| `Projectile.Spec` is public | Skills slice 3b-1 (ruling) | If the Runtime assembly gains `InternalsVisibleTo` for tests | Read-only, so tests can inspect fired shots; narrow it to internal then |
| Icicle Shard shares one static target list | Skills slice 3b-1 (ruling) | If skills ever tick off the main thread | Skills tick one at a time, so one scratch list serves every Icicle Shard instance without allocating |
| Placeholder projectile looks | Skills slice 3b-1 (design) | Phase 7 (art) | Tinted, stretched circles: orange fireball, pale-blue shard, white crescent-like blade |
| Hits ordered by closest approach | Skills slice 3b-1 (review, deferred minor) | If frame hitches are seen, or projectiles get much faster | Two enemies in one frame step are ordered by closest approach, not first contact, and the explosion point sits at closest approach. About 0.15 units per frame at 60 fps |
| Random sources likely share a seed | Skills slice 3b-1 (review, deferred minor) | If seeded or reproducible runs are wanted | The skills', projectiles' and level-up random sources are created within one millisecond; take one seed in `StageRoot` and derive the others |
| Hit-set lookup before the distance test | Skills slice 3b-1 (review, deferred minor) | If a phone misses the target of Section 13 | `CollectHits` checks the hit set for every enemy; test distance first |
| Orbiting Blades orbit and blade size | Skills slice 3b-2 (ruling, confirmed by the user 2026-12-11), revised after the 3c test | Balancing | Orbits 1.2, 1.3, 1.4, 1.5, 1.6 and hit radii 0.5, 0.5, 0.6, 0.7, 0.8 (7a); Blade Halo's inner ring as level 5; outer ring 2.8 and 0.6. Keep orbit minus hit radius at about 1 or less, so the blades reach enemies against the player even at Expanse level 5 (tested). With the permanent Area upgrade too (×1.61) Runners and Chasers are still reached (tested, 5b). The sprites are fixed-size spinning shurikens (0.6 across); at level 5 the hit radius reaches a little past them, which the user accepted |
| Evolution visuals revised after the user's test | Evolutions slice 3c (user feedback) | Visual design pass (phase 7) | The large elliptic blades were replaced by small spinning shurikens and the Blade Wave by Twin Slash; the gold card and pips are placeholders for the art pass |
| Evolution swap order | Evolutions slice 3c (review, deferred minor) | If a `Replaced` listener needs the level | `Replaced` fires before the new instance is set to level 6. The loadout changes only after a successful swap (7a) |
| Evolution edge cases in tools and data | Evolutions slice 3c (review, deferred minor) | Next edit of `GaleBladeBehaviour` or the developer overlay | `Directions` accepts 3 (fires as 2, shows "3"); the Skills tab shows an evolved base skill as "Lv 0" and refusing buttons give no feedback; `PrepareEvolution`'s `IsEvolved` check is unreachable |
| Evolution test gaps | Evolutions slice 3c (review, deferred minor) | Next edit of the level-up tests | No test for `PrepareEvolution` refusing when the skill slots are full and the skill is not owned, and no content test pinning the shipped pairs |
| Evolution rulings | Evolutions slice 3c (rulings) | Next evolution change | `PrepareEvolution` refuses while the level-up screen is open; evolved icons carry a gold rim; the Blade Halo tests use test-only ring placements so each pins one rule |
| Evolution card shows the evolved form's full stat lines | Evolutions slice 3c (ruling) | If players need the difference spelled out | Like a new skill, the card lists every line of the evolved form instead of "a → b" against level 5 |
| About 180 enemies at worst | Spawning slice 4a (user decision) | Device performance test | Swarms ignore the 150 cap, so a stampede at the cap briefly gives about 180 living enemies; lower the cap if the device struggles |
| Breather after a swarm is weak | Spawning slice 4a (builder check) | Playtest | A swarm already lifts the count above the target, so the halved target matters only when the player clears the swarm fast; the breather after a boss kill acts as a 12 s refill pause |
| Refill banks one second | Spawning slice 4a (ruling; review corrected the wording) | If pop-in or frame spikes are noticed | The bank fills whenever the count sits at the target, so any burst of kills (Tremor, an explosion) is answered by up to 10 off-screen spawns in the next frame; cap the bank at one frame's worth if it shows |
| Refill point fallback can land on screen | Spawning slice 4a (review, deferred minor) | Denser stages | When all of `FindSpawnPoint`'s candidates fail, its last fallback ignores the view; swarms drop such points but refill uses it. Unreachable on Stage01's sparse layout |
| Spawning allocates per spawn | Spawning slice 4a (review, deferred minor) | If a phone misses the target of Section 13 | Each spawn creates a behaviour state object, and a cold pool instantiates; the no-allocation test covers only the idle tick. About ten small objects per second |
| No enemy pool prewarm | Spawning slice 4a (review, deferred minor) | Device test: the frames of the 2:00 ring and the 4:00 stampede | The first swarms mostly instantiate in one frame; prewarm to `MaxAlive` plus the largest swarm at stage start if it hitches |
| Developer spawn readout formats often | Spawning slice 4a (review, deferred minor) | If it shows in Dev-build profiling | It rebuilds its text on every kill or spawn, also while the tab is hidden; update only while the Spawn tab is open |
| Re-enabling spawning fires missed swarms | Spawning slice 4a (review, deferred minor) | Next edit of `SpawnDirector` | Swarms that came due while spawning was off fire back to back when it is turned on again (developer toggle only); skip them while off |
| Schedule arrays must be sorted | Spawning slice 4a (review, deferred minor) | When stages are authored by hand | `Swarms` and `Tiers` are assumed sorted by time and a new `SpawnEntry` defaults to `ToSeconds` 0; add an `OnValidate` check |
| Enemy sizes | Enemy variety 4b (ruling) | Balancing or the art pass | The spec left sizes open: Runner scale 0.65 (collision 0.35), Heavy 1.3 (collision 0.65, contact range 1.35), Ranged 0.8 (0.4), Charger 0.85 (0.45). A 1.6 Heavy read as a mini-boss next to the 0.8 Chaser |
| Ranged enemy off screen | Enemy variety 4b (ruling) | Playtest | Off screen it keeps closing in, stopping at most 1 unit from the player, until it is on screen; it never fires from off screen |
| Charger dash and stun timing | Enemy variety 4b (rulings) | Next edit of `ChargerBehaviour` | The dash ends by distance, so a slowed dash lasts longer over the same 5.4 units; a stun pauses every phase timer and the cooldown. The tests check phase boundaries at mid-step times so float accumulation cannot flip them |
| Enemy shot look and order | Enemy variety 4b (ruling; revised after the user's device test) | Art pass | The first green orb looked like an XP gem, so players ran into shots; it is now a red ring with a white core (scale 0.5), a shape no pickup uses, at sorting order 2, above enemies and the player's projectiles (1). `EnemyShot` exposes its velocity and damage read-only for tests |
| Warning line look | Enemy variety 4b (user feedback after the test) | Art pass | The line is 0.5 units wide (thinner than the charger, which reads like a laser sight) at alpha 0.35, at sorting order −2 under enemy bodies; the user found it fine that crowds can cover it |
| Chargers do not separate | Enemy variety 4b (review, deferred minor; ranged part fixed after the user's device test) | Playtest | Ranged enemies now push gently apart (0.9 units, 30% of speed); chargers still have no separation and can overlap while chasing |
| Hiding the warning every frame | Enemy variety 4b (review, deferred minor) | If a phone misses the target of Section 13 | `HideTelegraph` sets `SpriteRenderer.enabled` every frame for each stunned or dead enemy; guard it with `IsTelegraphing` |
| Enemy variety test and comment gaps | Enemy variety 4b (review, deferred minor) | Next edit of the enemy tests or `RunSession` | No test that the warning hides on death (the code does); ranged and charger asset values are not pinned like Runner and Heavy; a whitespace-only line before the new `RunSessionTests` test |
| Edge reach and Expanse | Mini-boss 4c-1 (ruling) | Balancing | The 0.4 shortening keeps today's reach against Chasers exactly, but only without Expanse: at Expanse level 5 (×1.4) the basic attack reaches 2.64 from a Chaser's centre instead of 2.8, because the multiplier scales the skill, not the enemy's body |
| Mini-boss health | Mini-boss 4c-1 (ruling, measured) | Balancing | Base 1200 instead of the design's 2000. A play-mode bot that stands still facing the boss, in the full crowd with sensible upgrades, needed 74–116 s with 2000; with 1200 it needs 50–83 s at 5:00 and 49–74 s at 10:00. The user's own fight took about 50 s and felt right. With two elites at 10:00 a bot that avoids markers needs 59–79 s |
| Meteors while running | Mini-boss 4c-1 (ruling, accepted in the user's device test) | Balancing | The scattered markers follow the player's position of the moment, so a runner sees new ones appear ahead; each still gives 1 s of warning |
| Charge lane length | Mini-boss 4c-1 (ruling) | Next edit of `ChargeAttack` | The lane is drawn 8 units plus the boss's radius, so it covers the whole body at the end of the dash |
| Boss bar and hazard looks | Mini-boss 4c-1 (rulings) | Art pass | The bar's fill is amber, because red looked like the player's own bar when they overlap; a strike's disc grows from its centre to show the countdown; meteors are a plain falling disc. The user found all of them readable on the device |
| Charge can slide off its lane | Mini-boss 4c-1 (review, deferred minor; not noticed in the user's tests) | Denser stages | An off-centre hit on an obstacle pushes the boss sideways around it, up to about 2.5 units, so it can touch the player outside the drawn lane; end the dash when the obstacle moves it off its line if this feels unfair |
| Moving arrows may re-batch the HUD | Mini-boss 4c-1 (review, deferred minor) | If a phone misses the target of Section 13 | The arrows share the HUD canvas, so a moving one can rebuild its batches every frame while a boss is off screen; give them a nested `Canvas` if it costs |
| Mini-boss test and comment gaps | Mini-boss 4c-1 (review, deferred minor) | Next edit of `ArcRules` tests or `MeleeArcBehaviour` | The edge tests cover only a 60° half-angle (checked beyond that in review, no mismatch) |
| Crescent's tips are drawn behind the front that hits | Stage boss 4c-2 (review, deferred minor) | Art pass | The warning lane is right since 7c: never narrower than the wave, and up to 0.4 per side wider at its far end |
| Stage boss fight length | Stage boss 4c-2 (measured) | User's test, balancing | With 1500 base health a play-mode bot at levels 33–35 that stays in melee reach and walks out of markers, lava and waves needed 47–83 s (average 69) over 9 runs, and 64–76 s over 4 runs after the waves became more frequent. It lost 13–20 health per second; the same bot loses 27–35 at the 5:00 mini-boss, which the user found right |
| XP curve | Stage boss 4c-2 (user's test; measured) | User's test, balancing | A farming bot took every upgrade at 5:20 with the linear curve and at about 11:30 with the new one; the user, who took them all by 8–9 minutes, collects roughly half as much XP, which gives about level 20 at 5:00, 30 at 10:00 and 38 at 15:00. An estimate from one report. With every permanent upgrade, the user's two complete Stage 2 runs of 2026-12-16 ended at levels 43 and 44, against the expected 45 |
| Ring size, crowd and half-health tempo | Stage boss 4c-2, changed in 7a | User's test of 7a | Diameter 40, 28 below half health; 25 enemies plus a wave every 20 s; six waves and a 1.1 s gap below half health |
| Landing strike plus contact | Stage boss 4c-2 (ruling, accepted in the user's test) | Balancing | Staying on the teleport marker costs the strike and the boss's touch in the same moment |
| Lava around a player who stands still | Stage boss 4c-2 (ruling) | User's test | About five pools fit near one spot, so nine are reached only when the player moves (accepted in the user's test). Lava refuses to start when there is no room |
| Primed exploder under a stun | Stage boss 4c-2 (ruling) | If it is noticed | A stunned exploder stays visible until the stun ends, up to 0.8 s after its blast |
| No test covers the hand-over of the upgrades in `StageRoot` | Upgrades 5b (review, deferred minor) | Next edit of `StageRoot.Awake` | `ApplyStats()` at the start, `Run.Upgrades`, the strong-enemy multiplier, `SkillSystem.UpgradesFor` and the stage's victory reward (5d) are tested in their own classes and were checked in play mode; `StageRoot` itself needs the application context and a wired scene |
| Full runs by the user | User's device test of 5b | Pacing and difficulty, phase 5 | Won both. **Without upgrades:** 16:34, 7,138 enemies, 1,081 run Gold; three skills evolved and five items at level 5 at about 13:00, without Magnet. **With every upgrade:** 15:40, 7,706 enemies, 1,456 run Gold; the same build at about 10:00; the first 2–3 minutes are far too easy. The Gold is close to the farming bot's, not half of it as the 5b design assumed, so all seven upgrades take about 6 runs, not 10 |
| Pacing after 5c | Pacing 5c (measured) | User's test; difficulty in 5d | A play-mode bot that plays about like the user, four runs without upgrades: health lost per second rises evenly from 4 at 5:00 over 13 at 10:00 to 19 at 15:00; at most 6 chargers (23 before); level 41 at 15:00 with about 1,100 XP on the ground, so the calm completes the build; 1,010 Gold. Running in one direction shows 18–29 enemies (10–16 before). Enemies that touch a runner less than 0.8 s after they came into view: 17–26 per minute along the long axis, 12–16 along the short one (97 before the correction from the user's test). Without upgrades the user died at about 13:00 and finds the difficulty, the health pickups and the calm right |
| Running along the short axis may now be too safe | Pacing 5c (measured) | User's test with the 5d build | A bot that reacts at once and steers around what is ahead loses 0.5 health per second there against 4–7 along the long axis. If it becomes the best way to flee, raise `k_AheadShareShortAxis` (0.4) in `SpawnDirector` |
| Look of the skill effects at full strength | Skill upgrades 5d (user decision) | Art pass (phase 7) | Accepted for now: Tremor's opaque ring below the enemies, opaque returning blades and outer ring, fainter explosions. With every upgrade the screen is calmer than before but still busy; the rest belongs to the visual design |
| First skill balancing | Balancing 7a (user decision) | User's test of part 2 | Damage per skill as in the Game Design Overview; the goal is that every skill, not only Orbiting Blades, carries the early game. The values live in the assets; the code defaults of the behaviours only serve tests |
| Runs that end soon after the 5:00 mini-boss say nothing about difficulty | Balancing 7a (user) | Reading the user's statistics | The user finds the first mini-boss hard but beatable and then dies on purpose, because a full run takes too long for every test. Only a run announced as a full one shows where a build fails |
| Frost Storm's second set of values is untested | Balancing 7a (user decision) | User's next runs | With every permanent upgrade it dealt 175 damage per second in Stage 2 (Blade Halo 202, Fireball 156), and a pit per hit kept 12 pits open, almost half the screen. Now one hit per shard, 8 shards and one pit per volley; 120 to 160 is expected, and 13 damage instead of 15 is the next step if it is still too much. The slow stays at 50%, 60% with the upgrade (user). The thrown blades are right |
| Blade Halo leads the skills | Balancing 7a | User's next runs | 81 damage per second and 71% in one run, against Icicle Shard 64, Tremor 53, Tempest 51 and Fireball 37 in the others. The user finds the blades right |
| Stage 2 and the final boss's strength there | Balancing 7a (user decision) | After the user judged the new skills | Left alone: enemy damage, and the boss's +50% health and +20% damage that were agreed as a start. Both stages share the boss assets, so that needs a setting per stage |
| Harder final boss | Balancing 7a | User's test of part 2 | The shrinking ring, the second flame volley and a crowd of 25 were chosen; three teleports in a row were left out for now. The user beat it in Stage 1 (2026-12-16) and found it good; the wave then became twice as fast (14) and the four strikes 30% bigger below half health. Nine lava pools cover about 40% of the small ring instead of 20%; lower `m_MaxPools` if it feels full. Pools left outside the shrunk ring count toward the nine until they burn out, up to 25 s |
| Test gaps of 7a | Balancing 7a (review, deferred minor) | Next edit of these tests | Not covered, correct by reading: the ring shrinking on after the stage boss died while a mini-boss lives, Clear or victory while it shrinks, a refused evolution swap, two level-giving kills in one frame |
| DevTools world guard | Play-area slice (deferred minor) | Next edit of the developer overlay | DevTools spawning assumes `run.World` is set (always true in the Stage scene) |
| Stage 2's strength | Skill upgrades 5d (user's test) | Balancing; the user wants it left alone for now | Health ×2.75 and damage ×3. The user won with every upgrade at 16:03 (5,810 enemies, 1,166 Gold): a little too easy, the last boss far too easy. Without upgrades a fight ends after 15–20 s |
| Play-mode bots overrate the player | Skill upgrades 5d (finding) | Before the next tuning with a bot | The bots of 5c and 5d turned the sword to the nearest enemy and healed at once; a player swings where they walk and dies. Their numbers compare builds, but say little about how hard a stage feels. A bot that walks and dies like a player lasted about as long in 5b, 5c and 5d (median 2:30 to 4:00), so 5d did not make Stage 1 harder |
| Stage 1's first minutes | Skill upgrades 5d (user's test) | User's test | Without upgrades the user died at 3:25 at best in 6–7 runs and needs Orbiting Blades early; an earlier good run probably had them. Enemy damage starts at ×0.7 and meets the old table at 8:00; the user finds that right. If it feels too hard later, weaken the dependence on Orbiting Blades (the Sword Swing at levels 1–3) before lowering more |
| Tremor's uptime with everything | Skill upgrades 5d (measured) | Balancing | With every upgrade, 10–25% of the enemies within 4 units are stunned at a time (average over a run, level-5 Tremor, also together with Blade Halo); without upgrades 3–13%. The player still loses health at the rate of the other builds, so Tremor does not make them untouchable |
| Blue frame on the selected stage card | Skill upgrades 5d (ruling) | Art pass | The former 35% blue tint turned the red card purple; the selection is now a frame with a 5% tint |
| Strength with every upgrade | Upgrades 5b (measured) | Difficulty and prices, 5c | The 15:00 boss at level 38, play-mode bot, four fights each. Without upgrades: 50–64 s (average 55), 15 health lost per second. With all seven at level 5: 27–60 s (average 42), 9 per second. The designed length is 60–90 s |
| A profile from a newer build | Menus 5a (review, deferred minor) | When the save version changes, and before a public release | An older build reads it, drops what it does not know and saves it as its own version. Only developers install older builds over newer ones; a released game would need a rule |
| Results screen does not yet ask for another run | Run end 4d (user's test) | Art pass (phase 7), and when the upgrades give Gold a use (phase 5b) | The contents are accepted; the user finds that the plain screen hardly makes them want another run and will judge it again after the visual design |
| Elite values | Stage boss 4c-2 (ruling) | Balancing | Size, rewards and the 10:00 escorts are starting values; the marker has a dark gap so that it shows on the yellow Charger |
| More bosses | Stage boss 4c-2 (user plan: about 20 mini-bosses and 10 stage bosses after the prototype) | When a boss needs a second health threshold, conditions or attack combos | `BossBehaviour` deliberately has one threshold and no editor; extend it when a real boss needs it |
| Tremor and Orbiting Blades together must not make the player untouchable | User request after the 3b-2 test | Balancing pass, after the Orbiting Blades evolution exists | Repeated stuns plus always-on blades can lock every enemy near the player. Check the combination's uptime and damage and tune stun length, Tremor cooldown or blade damage if needed |
| Guard tests that cannot fail first | Skills slice 3b-2 (ruling) | Next edit of the skill tests | `DescribeLevelIgnoresTheMultipliers` and the Tremor and blade dead-enemy tests also pass through `EnemySystem`'s own guards, so they pin the behaviour but would not catch a skill losing its own `IsDead` check |
| Six-passive full-slot test not added | Skills slice 3b-2 (ruling) | Next edit of `LevelUpServiceTests` | `NoNewPassiveWhenPassiveSlotsAreFull` already covers the rule with a five-passive pool |
| Blade hit loop checks the dictionary first | Skills slice 3b-2 (review, deferred minor) | If a phone misses the target of Section 13 | Same pattern as the projectile hit-set row: add a cheap annulus test before the dictionary lookup |
| Small cleanups | Skills slice 3b-2 (review, deferred minor) | Next edit of each file | whitespace-only lines before new tests in five test files; icons are documented in Section 7.6 rather than 7.9 |
| Placeholder icons drawn by code | Skills slice 3b-2 (design) | Phase 7 (art) | Skills on a disc, passives on a rounded square; the generator was a one-off Editor script, so redraws mean editing the PNGs or writing a new script |
| Skill views live under the player | Skills slice 3b-2 (ruling) | If a skill view must not follow the player | `StageRoot` parents every view prefab to the player transform, like the basic attack's arc |
| Shots at off-screen enemies | User's device test of 3b-1 | Balancing, or if players find it confusing | Fireball and Icicle Shard target up to 9 units away, which is off-screen in portrait. The user finds it slightly odd but possibly good for the player; kept for now |
| Optimized Frame Pacing and HDR stay off | Performance 7c (measured) | When Unity is updated, or post-processing is added | `RenderSettingsTests` keeps both off; the reasons and numbers are in Section 13. Cause inside Unity's frame pacing (Swappy) not examined; UUM-68029 is a related report. At times MIUI also turned its own full-screen layer (`MiuiPaperContrastOverlay`) by 90°, which made portrait worse (45 fps) until the phone was restarted; whether the fix helps in that state is not measured |
| Warrior swing animation | User feedback after the first playtest | Phase 7 (feel) or when the warrior sprite arrives | Pair the fan with a simple sword-swing animation on the warrior sprite; the fan alone is visible enough for now |

### Design-dependent items

| Item | Notes |
|---|---|
| StatBlock model | After stats, passives, and permanent upgrades are listed (Section 7.2) |
| Skill, status and evolved-form values | Design documents mark these [Open] |
| Balance values (XP curve, Gold amounts, defence values, enemy and boss stats, spawn rates, population cap, despawn and relocation distances, XP pickup cap and merge radius, stage sizes) | Set during gameplay testing |
| Play-area edge visuals, camera behaviour near the edge, HUD layout per orientation | With the art style and HUD implementation |
| Art style and asset approach | Before the full game's art (affects camera, sprite import, and pixel density settings) |
| Final orientation | For the full game; the prototype is designed for landscape and supports portrait (`PROTOTYPE_SCOPE.md`, decision 72) |

---

## References

- [Introduction to assemblies](https://docs.unity.com/en-us/engine/6000.0/manual/scripting/compilation-and-code-reload/script-compilation/assembly-definition-files/assembly-definitions-intro)
- [Configuring how Unity enters Play mode (6000.3)](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/code-reload-serialization/code-reloading-editor/configurable-enter-play-mode)
- [Application.targetFrameRate (6000.3)](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/application/targetframerate)
- [Pooling and reusing objects](https://docs.unity3d.com/6000.5/Documentation/Manual/performance-reusable-code.html)
- [Using a custom update manager](https://docs.unity.com/en-us/engine/6000.5/manual/scripting/managing-update-order/events-per-frame-optimization.md)
- [JSON serialization](https://docs.unity3d.com/6000.0/Documentation/Manual/json-serialization.html)
- [Build Profiles reference (6000.3)](https://docs.unity3d.com/6000.3/Documentation/Manual/build-profiles-reference.html)
- [Physics2D.OverlapCircle (6000.3)](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/physics2d/overlapcircle)
- [SimulationMode2D (6000.3)](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/simulationmode2d)
- [Rigidbody2D.MovePosition (6000.3)](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/moveposition)
- [Rigidbody2D.useFullKinematicContacts (6000.3)](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/usefullkinematiccontacts)
- [Level up your code with design patterns and SOLID (Unity e-book)](https://unity.com/resources/design-patterns-solid-ebook)
- [Separate game data and logic with ScriptableObjects](https://unity.com/how-to/separate-game-data-logic-scriptable-objects)

---

## Change-control reminder

This document is a technical design record only. It does not authorize creating the Unity project, writing code, publishing builds, or performing Git operations. Any implementation plan and any commit, push, PR merge, or production change must follow the user's explicit approval process.
