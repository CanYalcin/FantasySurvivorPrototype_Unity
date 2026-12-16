using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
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
            "levelup.level_change\tLv {0} » {1}\t\n";

        private static readonly string[] s_RequiredKeys =
        {
            "pause.title", "pause.resume", "pause.abandon", "pause.abandon_question", "pause.abandon_confirm",
            "pause.keep_playing", "menu.title", "menu.play",
            "menu.settings", "settings.language", "menu.upgrades", "upgrades.general", "upgrades.warrior",
            "upgrades.skills", "upgrades.buy", "upgrades.max", "upgrades.level", "menu.shop_soon", "stage.best", "stage.cleared", "defeat.title", "victory.title", "results.time", "results.enemies",
            "results.gold", "results.continue", "results.new_best", "save.failed", "levelup.title", "levelup.new", "levelup.level_change",
            "levelup.reroll", "levelup.heal", "levelup.gold", "results.statistics", "stat.damage", "stat.cooldown", "stat.reach",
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
            Assert.That(english, Is.EqualTo("Lv {0} » {1}"));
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

            Assert.That(service.Format("levelup.level_change", 2, 3), Is.EqualTo("Lv 2 » 3"));
        }

        [Test]
        public void MissingKeyShowsAVisiblePlaceholder()
        {
            var service = new LocalizationService(LocalizationTable.Parse(k_Table));
            LogAssert.Expect(LogType.Warning, "[Localization] Missing key 'no.such.key'.");

            Assert.That(service.Get("no.such.key"), Is.EqualTo("#no.such.key#"));
        }

        [Test]
        public void TheLanguageChangesTheTextAndIsAnnounced()
        {
            var service = new LocalizationService(LocalizationTable.Parse(k_Table));
            int changes = 0;
            service.LanguageChanged += () => changes++;

            service.SetLanguage(Language.Turkish);
            service.SetLanguage(Language.Turkish);

            Assert.That(service.Get("pause.title"), Is.EqualTo("Duraklatıldı"));
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void AMissingTurkishTextShowsTheEnglishOne()
        {
            var service = new LocalizationService(LocalizationTable.Parse(k_Table));
            service.SetLanguage(Language.Turkish);
            LogAssert.Expect(LogType.Warning, "[Localization] No Turkish text for 'levelup.level_change'.");

            Assert.That(service.Format("levelup.level_change", 1, 2), Is.EqualTo("Lv 1 » 2"));
        }

        [Test]
        public void AnOpenTextFollowsTheLanguage()
        {
            var service = new LocalizationService(LocalizationTable.Parse(k_Table));
            var label = new GameObject("Text").AddComponent<TMPro.TextMeshProUGUI>();
            try
            {
                var text = label.gameObject.AddComponent<LocalizedText>();
                TestAttack.Set(text, ("m_Key", "pause.title"));
                text.Initialize(service);
                Assert.That(label.text, Is.EqualTo("Paused"));

                service.SetLanguage(Language.Turkish);
                Assert.That(label.text, Is.EqualTo("Duraklatıldı"));
            }
            finally
            {
                Object.DestroyImmediate(label.gameObject);
            }
        }

        [TestCase("+10%", "+%10")]
        [TestCase("-12.5%", "-%12,5")]
        [TestCase("1.2 s", "1,2 sn")]
        [TestCase("30% (2/s, 3 s)", "%30 (2/sn, 3 sn)")]
        [TestCase("30% (2.5/s, 3 s) » 40% (3/s, 3 s)", "%30 (2,5/sn, 3 sn) » %40 (3/sn, 3 sn)")]
        [TestCase("4 × 12.5", "4 × 12,5")]
        [TestCase("120° » 140°", "120° » 140°")]
        [TestCase("", "")]
        public void ValuesFollowTheLanguage(string english, string turkish)
        {
            var service = new LocalizationService(LocalizationTable.Parse(k_Table));
            Assert.That(service.Value(english), Is.EqualTo(english));

            service.SetLanguage(Language.Turkish);

            Assert.That(service.Value(english), Is.EqualTo(turkish));
        }

        // No English form is left in any value a skill describes itself with.
        [Test]
        public void EverySkillValueHasATurkishForm()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>("Assets/_Project/Content/ContentCatalog.asset");
            var lines = new List<StatLine>();
            var english = new Regex(@"\d%|\d\.\d|[ /]s\b");
            var basic = AssetDatabase.LoadAssetAtPath<SkillDefinition>(AssetDatabase.FindAssets("t:SkillDefinition").Select(AssetDatabase.GUIDToAssetPath)
                .Single(path => AssetDatabase.LoadAssetAtPath<SkillDefinition>(path).Id == "basic_attack"));
            foreach (SkillDefinition skill in catalog.Skills.Prepend(basic).SelectMany(s => new[] { s, s.EvolvedForm }).Where(s => s != null))
            {
                for (int level = 1; level <= 5; level++)
                {
                    skill.Behaviour.DescribeLevel(level, lines);
                    foreach (StatLine line in lines)
                        Assert.That(english.IsMatch(TurkishValues.From(line.Value)), Is.False, skill.Id + " " + line);
                }
            }
        }

        [Test]
        public void EveryShippedTextHasBothLanguagesWithTheSameNumbers()
        {
            string[] rows = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Localization/strings.txt").text.Replace("\r\n", "\n").Split('\n');
            foreach (string row in rows.Skip(1).Where(r => r.Length > 0 && r[0] != '#'))
            {
                string[] cells = row.Split('\t');
                Assert.That(cells.Length, Is.EqualTo(3), row);
                Assert.That(cells[1].Length > 0 && cells[2].Length > 0, Is.True, row);
                string[] Placeholders(string text) => Regex.Matches(text, @"\{\d\}").Cast<Match>().Select(m => m.Value).OrderBy(v => v).ToArray();
                Assert.That(Placeholders(cells[2]), Is.EqualTo(Placeholders(cells[1])), row);
            }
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
