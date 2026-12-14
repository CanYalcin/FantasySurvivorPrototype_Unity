using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>The localization table and service (TECHNICAL_DESIGN.md, Section 12).</summary>
    public sealed class LocalizationTests
    {
        private const string k_Table =
            "key\tEnglish\tTurkish\n" +
            "# a comment line\n" +
            "pause.title\tPaused\tDuraklatıldı\n" +
            "levelup.level_change\tLv {0} → {1}\t\n";

        private static readonly string[] s_RequiredKeys =
        {
            "pause.title", "pause.resume", "pause.abandon", "pause.abandon_question", "pause.abandon_confirm",
            "pause.keep_playing", "menu.title", "menu.play",
            "menu.settings_soon", "menu.upgrades", "upgrades.general", "upgrades.warrior",
            "upgrades.skills_soon", "upgrades.buy", "upgrades.max", "upgrades.level", "menu.shop_soon", "stage.best", "stage.cleared", "defeat.title", "victory.title", "results.time", "results.enemies",
            "results.gold", "results.continue", "results.new_best", "save.failed", "levelup.title", "levelup.new", "levelup.level_change",
            "levelup.reroll", "levelup.heal", "levelup.gold", "hud.gold", "stat.damage", "stat.cooldown", "stat.reach",
            "stat.angle", "stat.max_health", "stat.move_speed", "stat.might", "stat.pickup_radius", "stat.heal",
            "stat.gold", "skill.basic_attack", "passive.vitality", "passive.swiftness", "passive.might", "passive.magnet",
        };

        [Test]
        public void ParsesKeysAndEnglish()
        {
            LocalizationTable table = LocalizationTable.Parse(k_Table);

            Assert.That(table.TryGetEnglish("pause.title", out string english), Is.True);
            Assert.That(english, Is.EqualTo("Paused"));
        }

        [Test]
        public void HandlesEmptyTurkishCellsAndCommentLines()
        {
            LocalizationTable table = LocalizationTable.Parse(k_Table);

            Assert.That(table.Count, Is.EqualTo(2));
            Assert.That(table.TryGetEnglish("levelup.level_change", out string english), Is.True);
            Assert.That(english, Is.EqualTo("Lv {0} → {1}"));
        }

        [Test]
        public void GetReturnsEnglish()
        {
            var service = new LocalizationService(LocalizationTable.Parse(k_Table));

            Assert.That(service.Get("pause.title"), Is.EqualTo("Paused"));
        }

        [Test]
        public void FormatFillsArguments()
        {
            var service = new LocalizationService(LocalizationTable.Parse(k_Table));

            Assert.That(service.Format("levelup.level_change", 2, 3), Is.EqualTo("Lv 2 → 3"));
        }

        [Test]
        public void MissingKeyShowsAVisiblePlaceholder()
        {
            var service = new LocalizationService(LocalizationTable.Parse(k_Table));
            LogAssert.Expect(LogType.Warning, "[Localization] Missing key 'no.such.key'.");

            Assert.That(service.Get("no.such.key"), Is.EqualTo("#no.such.key#"));
        }

        [Test]
        public void ShippedTableHasEveryRequiredKey()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Localization/strings.txt");
            Assert.That(asset, Is.Not.Null);
            LocalizationTable table = LocalizationTable.Parse(asset.text);

            foreach (string key in s_RequiredKeys)
                Assert.That(table.TryGetEnglish(key, out string english) && english.Length > 0, Is.True, key);
        }
    }
}
