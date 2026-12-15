# Audio — Design (Phase 6b)

**Status:** Approved (2026-12-15), implemented
**Date:** 2026-12-15
**Branch:** `feature/audio`
**Phase:** Phase 6, second and last slice. Next: phase 7 (feel, performance, balancing, art pass).

**Rules this builds on:** `PROTOTYPE_SCOPE.md`, Section 5.11 and criteria 19 to 24; `TECHNICAL_DESIGN.md`, Sections 4, 5 and 12.

## 1. Intent

The game gets music and a small set of sounds that tell the player what matters, without tiring the ear when 100 enemies are alive. These are prototype sounds: for the full game the user chooses and makes their own.

## 2. Decisions made with the user (2026-12-15)

- Sounds come from CC0 sources. The fight music is the user's own song, "Echoes Of The Deep Roads".
- The sounds below were chosen by the user by listening. Several are only good enough for the prototype (marked *).
- XP pickup stays silent.
- The hurt sound must not pile up when many enemies hit: at most one per 0.5 s, quiet, slightly varied.

| Event | Sound | Limit |
|---|---|---|
| Menu music | Dark Intro | loops |
| Fight music | The user's song, 0:45–4:36, tuned for phone speakers | loops |
| Final boss music | Determined Pursuit | loops |
| Player hurt * | Hit on armor, three variants | one per 0.5 s |
| Health low | Heartbeat | once when health falls below 30%; again only after it rose above 50% |
| Health pickup | glass_001 | one per 0.2 s |
| Level up | Rise01 | with the cards |
| Card chosen | confirmation_002 | |
| Evolution chosen | Rise06, instead of the card sound | |
| Boss arrives | Thunder with a monster's roar | mini-bosses and final boss |
| Boss dies * | Monster wail | |
| Victory | First 5 s of Victory Fanfare | |
| Defeat * | First 7 s of Lament for a Warrior's Soul | also after giving up |
| Menu button | tick_002 | |
| Upgrade bought | handleCoins | instead of the button sound |
| Sword swing | blade_03, quiet | each swing |
| Fireball explosion * | Bass with debris, quiet | five per second |
| Tremor * | slam_06, quiet | one per 0.5 s |
| Enemy dies | plop_02, very quiet | six per second |

## 3. Approaches

1. **Chosen: one `AudioService` with a small pool, and a data asset per sound** holding its clips, volume, pitch range and limits. Already agreed in the technical design. Sounds can be exchanged without code, which matters because the user will replace them.
2. An audio source on every object. Simple, but nothing limits the number of sounds at once.
3. Middleware such as FMOD. Powerful, but too much for 19 sounds and a licence to look after.

## 4. How it works

**Settings screen:** three sliders under the language: Master, Music, Effects (`Ana Ses`, `Müzik`, `Efektler`).
- They change the volume while being dragged and are saved when released. Releasing Effects or Master plays a short sample.
- Start values: Master 100%, Music 60%, Effects 80%. At 0 the group is silent.

**Music:**
- Menu music in all menus, fight music from the start of a run. Changes fade over about 1 s.
- In the calm before the final boss the fight music fades out; the boss music starts with the boss. Mini-bosses do not change the music.
- At the end of a run the music fades and the victory or defeat sound plays. Menu music follows in the menu.
- While the pause menu is open the music plays at half volume. Effects of the fight stop with the game; buttons stay audible.

**In the background** the game is silent. Music of another app keeps playing beside the game's.

**Files:** compressed Ogg files in `Assets/_Project/Audio`, about 10 MB together. The long music is streamed. `Audio/SOURCES.md` lists every file with its author, page, licence and what was changed. The user's song is not CC0: the list says that it belongs to the user and is there for this project only.

## 5. Calls I made (please check)

1. **The low-health heartbeat plays once, not all the time.** The red screen edge already shows the state.
2. **Music starts at 60%,** so that the effects come through. The user's test decides every volume.
3. **Giving up plays the defeat sound too.**
4. **Only the sword, the fireball's explosion and Tremor sound.** The other skills stay silent, as agreed.
5. **Reset save** of the developer tools also resets the volumes.

## 6. Non-goals

More sounds or another selection round, sounds in 3D space, separate sounds per enemy type, music that follows the danger, vibration, and a Credits screen. The font's licence and the sound list reach the APK in phase 8.

## 7. Left to the builder

Class names, the number of audio sources, slider look and positions in both orientations, exact volumes, and where the events are listened to.

## 8. Verification

- **EditMode tests:** limits and variation of a sound; low-health rule; volumes to decibels, saved and restored; every event has a sound with clips; which music plays in which state; sliders fit both orientations and languages; old settings files without volumes get the start values.
- **Editor:** one short play-mode check that every event plays and the Console is clean. I cannot judge how it sounds.
- **Device (the user):** balance between music and effects, hurt sound in a crowd, sliders, background, frame rate.
- The Tester profile compiles.

## 9. Documents to update with the implementation

`TECHNICAL_DESIGN.md`: Sections 4, 5, 10, 12, 16 and 17. `GAME_DESIGN_OVERVIEW.md` and `PROTOTYPE_SCOPE.md`: the event table and the sources.
