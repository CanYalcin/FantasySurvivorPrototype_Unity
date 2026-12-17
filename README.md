# Fantasy Survivor Prototype

A playable 2D top-down survivor-like prototype for Android, built with Unity 6. Move, build your skill loadout, survive the run and defeat the final boss.

![Gameplay in Stage 2: a crowd with a mini-boss, then the final boss sending out its flame waves](Docs/Media/gameplay.gif)

*Stage 2 with permanent upgrades, recorded on the test phone.*

**Play it:** download the APK from [Releases](https://github.com/CanYalcin/fantasy-survivor-unity/releases) (Android 7.1 or newer, 64-bit ARM).

This is a portfolio project about **code structure and working process**, not about art. The shapes are deliberate placeholders; the art belongs to a later, full game.

**What is in it:** two stages, six enemy types, a mini-boss and a final boss, six skills, four of which can evolve, six passives, permanent upgrades, local saves, settings, music and sound, Turkish and English, landscape and portrait.

![Stage selection, level-up choices and permanent upgrades, in portrait](Docs/Media/screens.png)

## Code structure

```mermaid
flowchart LR
    Core["<b>Game.Core</b><br/>definitions, pure rules"]
    Runtime["<b>Game.Runtime</b><br/>gameplay systems, services, UI"]
    DevTools["<b>Game.DevTools</b><br/>debug overlay, Dev builds only"]
    Tests["<b>Game.Tests</b><br/>899 EditMode tests"]
    Runtime --> Core
    DevTools --> Runtime
    Tests --> Runtime
    Tests --> Core
```

- **One gameplay `Update()`.** `StageRoot` ticks the run in a fixed order: player, enemies, skills, projectiles, pickups, deaths and spawning, then victory or defeat. Enemies, projectiles and pickups have no `Update()` of their own, so nothing depends on Unity's script order.
- **Content is data.** Skills, enemies, bosses, stages and upgrades are ScriptableObjects. A new boss made of known attacks needs no code.
- **Behaviours hold no state.** Enemy and skill behaviours are shared assets; their state lives per instance. A test checks that they declare no other fields than their settings.
- **Explicit dependencies.** Composition roots pass every dependency explicitly. The service setup intentionally avoids a DI container and an event bus; the rationale is documented in the [technical design](Docs/TECHNICAL_DESIGN.md).
- **Pooled objects, quiet updates.** Tests check that the projectile, shot, hazard, status and blade updates allocate nothing once warm. Spawning an enemy still creates its small state object.

**Good places to start reading**

| File | Why |
|---|---|
| [`RunSession.cs`](Assets/_Project/Code/Runtime/RunSession.cs) | One run: the order of a frame, kills, rewards, victory |
| [`ProjectileSystem.cs`](Assets/_Project/Code/Runtime/Projectiles/ProjectileSystem.cs) | Swept hits between moving projectiles and moving enemies, without physics |
| [`LevelUpService.cs`](Assets/_Project/Code/Core/Progress/LevelUpService.cs) | The level-up choices as pure, seeded and testable rules |
| [`SaveFile.cs`](Assets/_Project/Code/Runtime/Services/SaveFile.cs) | Safe writing, backup and recovery of the save file |
| [`PauseController.cs`](Assets/_Project/Code/Runtime/Pause/PauseController.cs) | Several reasons to pause, and the way back from the background |
| [`SkillUpgradeTests.cs`](Assets/_Project/Tests/EditMode/SkillUpgradeTests.cs) | Tests against the shipped content, not against copies of its values |

The full reasoning is in [`TECHNICAL_DESIGN.md`](Docs/TECHNICAL_DESIGN.md).

## Working process

Every larger feature took the same path, one branch and one pull request each:

1. **Design** with alternatives and trade-offs, written down and approved: [`Docs/Specs`](Docs/Specs)
2. **Plan** in small steps: [`Docs/Plans`](Docs/Plans)
3. **Tests first**, then the code
4. **Review** of the whole branch, findings fixed, or recorded with the moment to look at them again
5. **Play on a real phone**, then changes from what was felt and measured

Balancing is the clearest example: eight rounds of playing, reading each skill's damage statistics and changing values, all in [one document](Docs/Specs/2026-12-15-balancing-design.md).

### Example: the stutter that only portrait had

The game held 60 fps in landscape but stuttered in portrait, even with few enemies on the screen.

1. The first suspect was a system layer that the phone draws over every app. After a restart, portrait reached 60 fps in the menu, and the case looked closed.
2. The next play test disproved it: the stutter was back while the layer was fine.
3. Profiler counters showed the CPU working 5 to 8 ms of a 16.7 ms frame and waiting for the display the rest of the time. The game was not too heavy; its frames were presented late. Reports by other developers pointed at Unity's frame pacing.
4. An automatic run on the phone compared the settings one at a time:

| Portrait, frames shown on the display | fps | Late frames |
|---|---|---|
| Before | 57.7 | 4.0% |
| HDR off | 58.6 | 2.3% |
| HDR and Unity's Optimized Frame Pacing off | **60.0** | **0%** |

Both settings are off now, and a test keeps them off.

### AI-assisted development

I built this project with Claude Code. It wrote most of the code, tests and documentation, and proposed many of the technical solutions. I owned the game design and the technical decisions, directed the development process, reviewed the changes and tested on a real device.

## Build and run

1. Install **Unity 6000.3.11f1** with Android Build Support (SDK, NDK and OpenJDK).
2. Clone the repository and open it in Unity. The first import takes a few minutes.
3. Open `Assets/_Project/Scenes/Menu.unity` and press Play. Move with WASD, the arrow keys or the mouse on the lower part of the screen.
4. For a phone, choose a profile in **File > Build Profiles**:
   - **Android – Dev** contains the developer tools: a frame rate counter that opens a panel for spawning enemies, skipping time and more.
   - **Android – Tester** is the clean game.

Tests: **Window > General > Test Runner > EditMode > Run All**.

## Known limits

- Placeholder visuals, and sounds that are good enough for a prototype.
- Measured on one phone only, a Redmi Note 8 Pro. Other devices are untested.
- Fireball and Tremor have no evolved form yet.
- The automated tests are EditMode tests; the assembled scenes are checked by playing.
- The numbers are balanced by one player's runs.

## Documents

- [`GAME_DESIGN_OVERVIEW.md`](Docs/GAME_DESIGN_OVERVIEW.md): the game as designed, including ideas for the full version
- [`PROTOTYPE_SCOPE.md`](Docs/PROTOTYPE_SCOPE.md): what the prototype must contain, and every decision
- [`TECHNICAL_DESIGN.md`](Docs/TECHNICAL_DESIGN.md): how it is built, and what was deferred

## Licence

Copyright © 2026 Muhammed Can Yalçın. All rights reserved. The source code and content are published for portfolio review only. No license is granted to use, copy, modify or distribute them.

Earlier versions, up to and including release v1.0, were published under the MIT licence, which stays valid for those versions. The fight music (`Assets/_Project/Audio/Music/Fight.ogg`) was never part of it.

Third-party files keep their own licences:

- **Audio other than the fight music, and the Aileron font:** CC0; sources in [`SOURCES.md`](Assets/_Project/Audio/SOURCES.md) and [`Aileron - CC0.txt`](<Assets/_Project/Fonts/Aileron - CC0.txt>)
- **`Assets/TextMesh Pro`:** Unity's files, under the [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license)
