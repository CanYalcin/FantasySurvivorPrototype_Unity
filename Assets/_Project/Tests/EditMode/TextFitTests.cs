using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Every text in both languages: the font has its letters and it fits its place (TECHNICAL_DESIGN.md, Section 12).</summary>
    public sealed class TextFitTests
    {
        private const string k_Font = "Assets/_Project/Fonts/Game Font SDF.asset";
        private static readonly string[] s_Scenes = { "Assets/_Project/Scenes/Menu.unity", "Assets/_Project/Scenes/Stage.unity" };

        private LocalizationService m_Localization;
        private ContentCatalog m_Catalog;
        private EconomyConfig m_Economy;
        private UnityEngine.SceneManagement.Scene m_Scene;

        [SetUp]
        public void SetUp()
        {
            m_Localization = new LocalizationService(LocalizationTable.Parse(Table));
            m_Catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>("Assets/_Project/Content/ContentCatalog.asset");
            m_Economy = AssetDatabase.LoadAssetAtPath<EconomyConfig>("Assets/_Project/Content/EconomyConfig.asset");
        }

        [TearDown]
        public void TearDown()
        {
            if (m_Scene.IsValid())
                EditorSceneManager.CloseScene(m_Scene, true);
        }

        private static string Table => AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Localization/strings.txt").text;

        private T[] Open<T>(string scene) where T : Component
        {
            m_Scene = EditorSceneManager.OpenScene(scene, OpenSceneMode.Additive);
            return m_Scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
        }

        // Anything else would be added to a fallback font while the game runs.
        [Test]
        public void TheFontHasEveryCharacter()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(k_Font);
            Assert.That(font.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Static));

            string needed = Table + new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray()) + "×°»–%‘’“”…";
            string missing = string.Concat(needed.Distinct().Where(c => !char.IsControl(c) && !font.HasCharacter(c, false, false)));
            Assert.That(missing, Is.Empty);
        }

        /// <summary>Aileron is CC0, so the game needs no licence page. A font in a Resources folder would ship with every build.</summary>
        [Test]
        public void OnlyAileronShips()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(k_Font).faceInfo.familyName, Is.EqualTo("Aileron"));
            Assert.That(AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath), Is.EqualTo(new[] { k_Font }));
            Assert.That(AssetDatabase.FindAssets("t:TMP_SpriteAsset", new[] { "Assets" }), Is.Empty); // TextMesh Pro's sample emojis have their own terms
        }

        [TestCaseSource(nameof(s_Scenes))]
        public void EveryTextUsesTheGameFont(string scene)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(k_Font);
            foreach (TMP_Text text in Open<TMP_Text>(scene))
                Assert.That(text.font, Is.SameAs(font), text.name);
        }

        [Test]
        public void FixedTextsFit([ValueSource(nameof(s_Scenes))] string scene, [Values] Language language)
        {
            m_Localization.SetLanguage(language);
            foreach (LocalizedText text in Open<LocalizedText>(scene))
            {
                text.Initialize(m_Localization);
                AssertFits(text.GetComponent<TMP_Text>());
            }
        }

        [Test]
        public void StageCardsFit([Values] Language language)
        {
            m_Localization.SetLanguage(language);
            StageCard card = Open<StageCard>(s_Scenes[0]).Single();
            card.Initialize(m_Catalog.Stages[0], m_Localization, _ => { });
            var result = new StageResult { StageId = "stage01", BestSeconds = 968, FastestVictorySeconds = 968 };

            card.ShowResult(result);

            foreach (TMP_Text text in card.GetComponentsInChildren<TMP_Text>(true))
                AssertFits(text);
        }

        [Test]
        public void UpgradeTextsFit([Values] Language language)
        {
            m_Localization.SetLanguage(language);
            UpgradesScreen screen = Open<UpgradesScreen>(s_Scenes[0]).Single();
            TMP_Text Part(string name) => screen.GetComponentsInChildren<TMP_Text>(true).First(t => t.name == name);
            foreach (UpgradeDefinition upgrade in m_Catalog.Upgrades)
            {
                Show(Part("DetailName"), m_Localization.Get(upgrade.NameKey));
                Show(Part("CardTitle"), m_Localization.Get(upgrade.NameKey));
                Show(Part("DetailLevel"), m_Localization.Format("upgrades.level", 5, 5));
                for (int i = 0; i < upgrade.Levels.Count; i++)
                    Show(Part("Level " + (i + 1)), "> " + (i + 1) + "   " + m_Localization.Format(UpgradeText.Key(upgrade.Levels[i].Effect), m_Localization.Value(UpgradeText.Amount(upgrade.Levels[i]))));
            }
        }

        // Landscape, where the cards are narrow.
        [Test]
        public void LevelUpCardsFit([Values] Language language)
        {
            m_Localization.SetLanguage(language);
            LevelUpCard card = Open<LevelUpCard>(s_Scenes[1]).First();
            ((RectTransform)card.transform).sizeDelta = new Vector2(440f, 560f);
            var choices = new List<LevelUpChoice>();
            foreach (SkillDefinition skill in m_Catalog.Skills.Prepend(AssetDatabase.LoadAssetAtPath<SkillDefinition>(BasicAttack)))
            {
                choices.Add(new LevelUpChoice(LevelUpChoiceKind.NewSkill, skill, 0, 1));
                for (int level = 1; level < 5; level++)
                    choices.Add(new LevelUpChoice(LevelUpChoiceKind.UpgradeSkill, skill, level, level + 1));
                if (skill.EvolvedForm != null)
                    choices.Add(new LevelUpChoice(LevelUpChoiceKind.Evolve, skill, 5, 6));
            }

            choices.Add(new LevelUpChoice(LevelUpChoiceKind.Heal, null, 0, 0));
            choices.Add(new LevelUpChoice(LevelUpChoiceKind.Gold, null, 0, 0));
            foreach (PassiveDefinition passive in m_Catalog.Passives)
                choices.Add(new LevelUpChoice(LevelUpChoiceKind.UpgradePassive, passive, 4, 5));

            foreach (LevelUpChoice choice in choices)
            {
                card.Show(choice, m_Localization, m_Economy);
                foreach (TMP_Text text in card.GetComponentsInChildren<TMP_Text>(true))
                    AssertFits(text);
            }
        }

        private static string BasicAttack => AssetDatabase.FindAssets("t:SkillDefinition", new[] { "Assets/_Project/Content" }).Select(AssetDatabase.GUIDToAssetPath)
            .Single(path => AssetDatabase.LoadAssetAtPath<SkillDefinition>(path).Id == "basic_attack");

        private static void Show(TMP_Text text, string content)
        {
            text.text = content;
            AssertFits(text);
        }

        // At the smallest size the text may shrink to.
        private static void AssertFits(TMP_Text text)
        {
            float before = text.fontSize;
            bool auto = text.enableAutoSizing;
            float smallest = auto ? text.fontSizeMin : before;
            text.enableAutoSizing = false;
            text.fontSize = smallest;
            Vector2 margin = new Vector2(text.margin.x + text.margin.z, text.margin.y + text.margin.w);
            Rect place = new Rect(Vector2.zero, text.rectTransform.rect.size - margin);
            bool wraps = text.textWrappingMode == TextWrappingModes.Normal;
            Vector2 size = text.GetPreferredValues(text.text, wraps ? place.width : float.PositiveInfinity, float.PositiveInfinity) - margin;
            text.enableAutoSizing = auto;
            if (!auto)
                text.fontSize = before;

            string what = $"{text.transform.parent.name}/{text.name} '{text.text}' {size} in {place.size}";
            Assert.That(size.x, Is.LessThanOrEqualTo(place.width + 0.5f), what);
            Assert.That(size.y, Is.LessThanOrEqualTo(place.height * 1.3f), what); // line height, not ink
        }
    }
}
