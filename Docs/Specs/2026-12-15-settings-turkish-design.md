# Settings and Turkish — Design (Phase 6a)

**Status:** Approved (2026-12-15), implemented
**Date:** 2026-12-15
**Branch:** `feature/settings-turkish`
**Phase:** Phase 6, first of two slices. Next: 6b audio, which adds the three volume controls to the Settings screen.

**Rules this builds on:**
- `PROTOTYPE_SCOPE.md`, Sections 5.11 (settings, localization), 5.12 (back action) and 5.14 (persistence).
- `TECHNICAL_DESIGN.md`, Sections 10, 11 and 12, and the font entries in Section 17.

## 1. Intent

The game can be played completely in Turkish or English, and the player chooses the language in a Settings screen. The prototype is shown to Turkish testers and to English-speaking employers, so both must read like a finished game.

## 2. Decisions made with the user (2026-12-15)

- Phase 6 is split: 6a language and Settings, 6b audio. No volume controls before there is sound.
- Settings opens from the Main Menu and from the pause menu and returns there.
- A tap on a language changes all texts at once, also during a run.
- First start: Turkish if the phone is Turkish, otherwise English.
- Turkish number rules: `+%10 hasar`, `0,5 sn`.
- Skill and passive names are translated (Section 5).
- The look of the font stays; a new font belongs to the art pass.

## 3. Approaches

1. **Chosen: values are translated where they are shown.** The skills keep describing themselves in English form (`30% (2/s, 3 s)`); one small, tested function turns that into the Turkish form (`%30 (2/sn, 3 sn)`).
2. Every skill builds its values with the active language. Cleaner in theory, but it changes all seven describing classes and brings the language into Core for the same result.
3. Unity's Localization package. Rejected before (Section 12 of the technical design): too much for two languages and 110 texts.

## 4. How it works

**Settings screen**

```
 <            Ayarlar

   Dil      [ Türkçe ]   [ English ]
```

- One prefab, used in both scenes. The active language is marked. The two buttons always show their own language's name.
- Back button and back action return to the Main Menu or the pause menu. In a run the game stays paused.
- Leaving the app while Settings is open in a run leads back to the plain pause menu, as with the abandon question.
- The buttons do not lie under the button that opened the screen, so a double tap changes nothing.

**Language**

- `LocalizationService` gets the active language and an event when it changes. Everything that shows text refreshes: fixed texts at once, stage and upgrade cards when their screen opens. Level-up cards are built anew each time; they are never open together with the pause menu.
- A Turkish text that is missing shows the English one and logs a warning in developer builds; a test requires every key in both languages.

**Saving**

- `settings.json` next to the profile, written the same safe way (temporary file, backup). It is saved at once when the player picks a language.
- Until the player picks one, the game follows the phone's language at every start.
- A missing or broken file means: follow the phone. A failed save is tried again when the app goes to the background.

**Font**

- The current font's fixed character set gets ğ, Ğ, ş, Ş, ı, İ and →. Its source file has them all. Today they are added while the game runs, which also keeps changing a font file in the repository.

## 5. All texts

English stays as it is. "{0}" is a number.

| Where | English | Turkish |
|---|---|---|
| **Pause** | Paused / Resume | Duraklatıldı / Devam Et |
| | Abandon Run / Abandon this run? | Pes Et / Pes etmek istiyor musun? |
| | Abandon / Keep Playing | Pes Et / Oynamaya Devam Et |
| **Run end** | Defeated / Victory | Yenildin / Zafer |
| | Time / Enemies defeated / Gold | Süre / Yenilen düşman / Altın |
| | Back to Stages / New best! | Bölümlere Dön / Yeni rekor! |
| | Progress could not be saved. Your phone's storage may be full. | İlerleme kaydedilemedi. Telefonunun depolama alanı dolu olabilir. |
| **Menu** | Fantasy Survivor | Fantasy Survivor (a name) |
| | Play / Settings / Language | Oyna / Ayarlar / Dil |
| | Upgrades / Shop – Soon | Geliştirmeler / Mağaza – Yakında |
| **Stages** | Stage 1 / Stage 2 / Hard | Bölüm 1 / Bölüm 2 / Zor |
| | Best: {0} / Cleared – {0} | En iyi: {0} / Tamamlandı – {0} |
| **Upgrades screen** | General / Warrior / Skills | Genel / Savaşçı / Yetenekler |
| | Upgrade / Max level / Lv {0} / {1} | Geliştir / En üst seviye / Sv. {0} / {1} |
| **Upgrade names** | Max Health / Health Regen / Armor | Maksimum Can / Can Yenilenmesi / Zırh |
| | Pickup Range / Damage / Area / Attack Speed | Toplama Menzili / Hasar / Alan / Saldırı Hızı |
| **Level-up** | Level Up! / New / Evolution | Seviye Atladın! / Yeni / Evrim |
| | Lv {0} → {1} / Reroll ({0}) | Sv. {0} → {1} / Yenile ({0}) |
| | Heal / Restores health / Gold / Run Gold | İyileş / Can yeniler / Altın / Altın |

| Skill | Turkish | Passive | Turkish |
|---|---|---|---|
| Sword Swing | Kılıç Savuruşu | Vitality | Dirilik |
| Fireball | Ateş Topu | Swiftness | Çeviklik |
| Icicle Shard | Buz Kıymığı | Might | Kudret |
| Gale Blade | Rüzgâr Bıçağı | Magnet | Mıknatıs |
| Tremor | Sarsıntı | Haste | Tezlik |
| Orbiting Blades | Dönen Bıçaklar | Expanse | Genişlik |
| Twin Slash | Çifte Kesik | | |
| Tempest | Kasırga | | |
| Blade Halo | Bıçak Halesi | | |

| Values on cards | Turkish | Values on cards | Turkish |
|---|---|---|---|
| Damage | Hasar | Slow | Yavaşlatma |
| Cooldown | Bekleme süresi | Pierce | Delme |
| Reach | Erişim | Range | Menzil |
| Angle | Açı | Explosion | Patlama |
| Max health | Maksimum can | Area | Alan |
| Move speed | Hareket hızı | Radius | Yarıçap |
| Pickup radius | Toplama menzili | Stun | Sersemletme |
| Projectiles | Mermi | Blades | Bıçak |
| Burn | Yakma | Active / Always active | Aktif / Sürekli aktif |
| | | Outer ring | Dış halka |

| Upgrade level | Turkish |
|---|---|
| +{0} max health | +{0} maksimum can |
| Health pickups restore +{0} of max health | Can paketleri maksimum canın {0} kadarını daha yeniler |
| +{0} health per second | Saniyede +{0} can |
| +{0} health regen | +{0} can yenilenmesi |
| +{0} regen below 30% health | Can %30'un altındayken +{0} yenilenme |
| +{0} armor | +{0} zırh |
| +{0} pickup range / +{0} XP | +{0} toplama menzili / +{0} XP |
| +{0} damage / +{0} area / +{0} range | +{0} hasar / +{0} alan / +{0} menzil |
| +{0} damage to bosses and elites | Boss ve elitlere +{0} hasar |
| -{0} cooldowns / -{0} cooldown | -{0} bekleme süresi |
| +{0}° swing angle | +{0}° savuruş açısı |
| Every {0}th swing is a full circle | Her {0}. savuruş tam daire çizer |
| +{0} burn chance / +{0} burn damage | +{0} yakma şansı / +{0} yanma hasarı |
| Always explodes, and wider at level 5 | Her seviyede patlar, 5. seviyede daha geniş |
| Slows {0} s longer / +{0} slow | {0} sn daha uzun yavaşlatır / +{0} yavaşlatma |
| Hits leave ice that slows enemies | İsabetler düşmanları yavaşlatan buz bırakır |
| Pierces {0} more enemies | Fazladan {0} düşmanı deler |
| The blade returns and hits again | Bıçak geri döner ve yeniden vurur |
| A second, wider pulse follows | Ardından daha geniş bir sarsıntı gelir |
| Hits the same enemy {0} sooner | Aynı düşmana {0} daha erken vurur |
| +{0} blade size | +{0} bıçak boyutu |
| Blades sweep outward every 4 s | Bıçaklar 4 saniyede bir dışa açılır |

## 6. Calls I made (please check)

1. **"Abandon Run" is "Pes Et"**, not a literal translation; "koşu" sounds translated on a button.
2. **"Stage" is "Bölüm", "Skill" is "Yetenek".** "Boss", "elit" and "XP" stay, as Turkish players use them.
3. **The game's name is not translated.** The final title is open anyway.
4. **The phone's language counts until the player chooses.** Someone who later switches the phone to Turkish gets Turkish.
5. **Reset save** of the developer tools also clears the language choice. The developer tools themselves stay English.
6. **Long Turkish texts** shrink a little to fit their button or card instead of being cut.

## 7. Non-goals

Volume controls and sound (6b), other languages, a new font, vibration or graphics options, translating the developer tools, and a Credits screen.

## 8. Left to the builder

Positions and sizes on the Settings screen in both orientations, class names, and whether the font's fixed character set is extended in place or as the project's own font file.

## 9. Verification

- **EditMode tests:** every key has both languages with the same placeholders; Turkish values for every level of every skill and passive; the language changes all open texts; first start, saved choice, broken file and failed save; back from Settings in both scenes; every text fits its place in both languages; every character used is in the font's fixed set.
- **Editor:** every screen once in both languages and both orientations.
- **Device:** switching the language in the menu and in a run, keeping it after a restart, and whether the Turkish reads naturally.
- The Tester profile compiles.

## 10. Documents to update with the implementation

`TECHNICAL_DESIGN.md`: Sections 10, 11, 12, 16 (split of phase 6) and 17 (font entries). `PROTOTYPE_SCOPE.md`: the split and the language rule of call 4.
