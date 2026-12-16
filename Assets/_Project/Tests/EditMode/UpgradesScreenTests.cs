using System;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>The Upgrades screen on the shipped upgrades and texts, in the shipped Menu scene's own panel (TECHNICAL_DESIGN.md, Section 11).</summary>
    public sealed class UpgradesScreenTests
    {
        private string m_Folder;
        private ProgressionService m_Progression;
        private LocalizationService m_Localization;
        private UnityEngine.SceneManagement.Scene m_Scene;
        private UpgradesScreen m_Screen;

        [SetUp]
        public void SetUp()
        {
            m_Folder = Path.Combine(Path.GetTempPath(), "save-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(m_Folder);
            var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>("Assets/_Project/Content/ContentCatalog.asset");
            m_Progression = new ProgressionService(new SaveService(m_Folder), 100, catalog.Upgrades);
            m_Localization = new LocalizationService(LocalizationTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Localization/strings.txt").text));
            m_Scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Menu.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
            m_Screen = m_Scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<UpgradesScreen>(true)).Single();
            for (Transform t = m_Screen.transform; t != null; t = t.parent)
                t.gameObject.SetActive(true);
            m_Screen.Initialize(m_Progression, m_Localization);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEditor.SceneManagement.EditorSceneManager.CloseScene(m_Scene, true);
            Directory.Delete(m_Folder, true);
        }

        private UpgradeCard[] Cards => m_Screen.GetComponentsInChildren<UpgradeCard>(false);

        private T Part<T>(string name) where T : Component => m_Screen.GetComponentsInChildren<T>(true).Single(c => c.name == name);

        private string Text(string name) => Part<TMP_Text>(name).text;

        private string[] Lines => Enumerable.Range(1, 5).Select(i => Text("Level " + i)).ToArray();

        private void Select(string upgradeId) => Cards.Single(c => c.Upgrade.Id == upgradeId).GetComponent<Button>().onClick.Invoke();

        [Test]
        public void OpensOnTheFirstGeneralUpgrade()
        {
            Assert.That(Cards.Select(c => c.Upgrade.Id), Is.EqualTo(new[] { "max_health", "health_regen", "armor", "pickup_range" }));
            Assert.That(Cards.Single(c => c.IsSelected).Upgrade.Id, Is.EqualTo("max_health"));
            Assert.That(Text("DetailName"), Is.EqualTo("Max Health"));
            Assert.That(Text("Gold"), Is.EqualTo("100"));
        }

        [Test]
        public void ATabShowsItsGroupsUpgrades()
        {
            m_Screen.ShowGroup((int)UpgradeGroup.Warrior);

            Assert.That(Cards.Select(c => c.Upgrade.Id), Is.EqualTo(new[] { "damage", "area", "attack_speed" }));
            Assert.That(Text("DetailName"), Is.EqualTo("Damage"));
        }

        [Test]
        public void TheSkillsTabShowsTheSixSkills()
        {
            m_Screen.ShowGroup((int)UpgradeGroup.Skill);

            Assert.That(Cards.Select(c => c.Upgrade.Id), Is.EqualTo(new[] { "skill_sword_swing", "skill_fireball", "skill_icicle_shard", "skill_gale_blade", "skill_tremor", "skill_orbiting_blades" }));
            Assert.That(Text("DetailName"), Is.EqualTo("Sword Swing"));
        }

        [Test]
        public void EveryNameFitsItsCard([Values] UpgradeGroup group)
        {
            m_Screen.ShowGroup((int)group);

            foreach (TMP_Text title in Cards.Select(c => c.GetComponentsInChildren<TMP_Text>().Single(t => t.name == "CardTitle")))
            {
                title.ForceMeshUpdate();
                float card = ((RectTransform)title.transform.parent).rect.width;
                Assert.That(title.rectTransform.anchoredPosition.x + title.textBounds.max.x, Is.LessThanOrEqualTo(card), title.text);
            }
        }

        [Test]
        public void TheLevelsShowBoughtNextAndLater()
        {
            Select("armor");
            Assert.That(Lines, Is.EqualTo(new[] { "> 1   +5 armor", "2   +10 armor", "3   +10 armor", "4   +15 armor", "5   +10% armor" }));

            m_Screen.Buy();

            Assert.That(Lines.Take(3), Is.EqualTo(new[] { "1   +5 armor", "> 2   +10 armor", "3   +10 armor" }));
            Color bought = Part<TMP_Text>("Level 1").color, next = Part<TMP_Text>("Level 2").color, later = Part<TMP_Text>("Level 3").color;
            Assert.That(new[] { bought, next, later }, Is.Unique);
        }

        [Test]
        public void TheScreenIsTurkishInTurkish()
        {
            m_Localization.SetLanguage(Language.Turkish);
            m_Screen.ShowGroup((int)UpgradeGroup.Warrior); // refreshes as opening does

            Assert.That(Cards[0].GetComponentsInChildren<TMP_Text>().Single(t => t.name == "CardTitle").text, Is.EqualTo("Hasar"));
            Assert.That((Text("DetailName"), Text("DetailLevel"), Text("BuyLabel")), Is.EqualTo(("Hasar", "Sv. 0 / 5", "Geliştir")));
            Assert.That(Lines[2], Is.EqualTo("3   Boss ve elitlere +%15 hasar"));
        }

        [Test]
        public void BuyingUpdatesGoldPipsAndPrice()
        {
            Select("armor");
            Assert.That(Text("Price"), Is.EqualTo("50"));

            m_Screen.Buy();

            Assert.That((Text("Gold"), Text("Price"), Text("DetailLevel")), Is.EqualTo(("50", "100", "Lv 1 / 5")));
            Assert.That(Cards.Single(c => c.Upgrade.Id == "armor").FilledPips, Is.EqualTo(1));
        }

        [Test]
        public void TheButtonIsDisabledWithoutEnoughGoldAndThePriceIsRed()
        {
            Color affordable = Part<TMP_Text>("Price").color;
            Assert.That(Part<Button>("Buy").interactable, Is.True);

            m_Screen.Buy(); // 50 Gold left, the next level costs 100

            Assert.That(Part<Button>("Buy").interactable, Is.False);
            Assert.That(Part<TMP_Text>("Price").color, Is.Not.EqualTo(affordable));
            m_Screen.Buy();
            Assert.That(m_Progression.Gold, Is.EqualTo(50));
        }

        // In portrait the button appears where Stage Selection's Upgrades button was, under the second tap of a double tap.
        [Test]
        public void APressRightAfterOpeningBuysNothing()
        {
            m_Screen.PressBuy();

            Assert.That(m_Progression.Gold, Is.EqualTo(100));
        }

        // Safe areas, in canvas units: 20:9, 16:9 and 4:3, landscape and portrait.
        [Test]
        public void CardsAndDetailsStayOnTheScreen(
            [Values(2300f, 1832f, 1352f)] float longSide, [Values] bool portrait, [Values] UpgradeGroup group)
        {
            float width = portrait ? 992f : longSide, height = portrait ? longSide : 992f;
            var root = (RectTransform)m_Screen.transform;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(width, height);

            m_Screen.ShowGroup((int)group);
            LayoutRebuilder.ForceRebuildLayoutImmediate(Part<RectTransform>("Cards"));

            Rect Area(RectTransform part)
            {
                Vector2 min = root.InverseTransformPoint(part.TransformPoint(part.rect.min));
                Vector2 max = root.InverseTransformPoint(part.TransformPoint(part.rect.max));
                return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }

            Rect screen = root.rect, cards = Area(Part<RectTransform>("Cards")), details = Area(Part<RectTransform>("Details"));
            foreach (Rect part in new[] { cards, details })
                Assert.That(part.xMin >= screen.xMin - 0.1f && part.xMax <= screen.xMax + 0.1f && part.yMin >= screen.yMin - 0.1f, Is.True, part.ToString());
            Assert.That(cards.Overlaps(details), Is.False);
            foreach (UpgradeCard card in Cards)
            {
                Rect area = Area((RectTransform)card.transform);
                Assert.That(area.yMin, Is.GreaterThanOrEqualTo(cards.yMin - 0.1f), card.Upgrade.Id);
                Assert.That(area.yMax, Is.LessThanOrEqualTo(cards.yMax + 0.1f), card.Upgrade.Id);
            }
        }

        [Test]
        public void AMaxedUpgradeSaysSo()
        {
            m_Progression.MaxUpgrades();

            Assert.That(Text("BuyLabel"), Is.EqualTo("Max level"));
            Assert.That(Part<Button>("Buy").interactable, Is.False);
            Assert.That(Part<TMP_Text>("Price").gameObject.activeInHierarchy, Is.False);
            Assert.That(Lines.Any(line => line.StartsWith(">")), Is.False);
        }

        [TestCase(UpgradeEffect.MaxHealth, 10f, "+10 max health")]
        [TestCase(UpgradeEffect.Regeneration, 0.25f, "+0.25 health per second")]
        [TestCase(UpgradeEffect.LowHealthRegenerationPercent, 1f, "+100% regen below 30% health")]
        [TestCase(UpgradeEffect.StrongEnemyDamagePercent, 0.15f, "+15% damage to bosses and elites")]
        [TestCase(UpgradeEffect.CooldownPercent, 0.02f, "-2% cooldowns")]
        [TestCase(UpgradeEffect.SwingAngle, 20f, "+20° swing angle")]
        [TestCase(UpgradeEffect.FullCircle, 4f, "Every 4th swing is a full circle")]
        [TestCase(UpgradeEffect.SlowSeconds, 0.5f, "Slows 0.5 s longer")]
        [TestCase(UpgradeEffect.Pierce, 2f, "Enemies pierced: +2")]
        [TestCase(UpgradeEffect.ExtraProjectiles, 2f, "+2 projectiles")]
        [TestCase(UpgradeEffect.Boomerang, 1f, "The blade returns and hits again")]
        public void EffectsReadAsText(UpgradeEffect effect, float amount, string expected)
        {
            var level = new UpgradeLevel { Effect = effect, Amount = amount };

            Assert.That(m_Localization.Format(UpgradeText.Key(effect), UpgradeText.Amount(level)), Is.EqualTo(expected));
        }

        [Test]
        public void EveryEffectHasAText()
        {
            foreach (UpgradeEffect effect in Enum.GetValues(typeof(UpgradeEffect)))
                Assert.That(m_Localization.Get(UpgradeText.Key(effect)), Does.Not.Contain("#"), effect.ToString());
        }
    }
}
