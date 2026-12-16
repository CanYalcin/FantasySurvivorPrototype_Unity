using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    /// <summary>The shipped level-up cards with the shipped skills, passives and texts (TECHNICAL_DESIGN.md, Section 7.7).</summary>
    public sealed class LevelUpScreenTests
    {
        private Scene m_Scene;
        private ContentCatalog m_Catalog;
        private EconomyConfig m_Economy;
        private LocalizationService m_Localization;

        [SetUp]
        public void SetUp()
        {
            m_Scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Stage.unity", OpenSceneMode.Additive);
            m_Catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>("Assets/_Project/Content/ContentCatalog.asset");
            m_Economy = AssetDatabase.LoadAssetAtPath<EconomyConfig>("Assets/_Project/Content/EconomyConfig.asset");
            m_Localization = new LocalizationService(LocalizationTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Localization/strings.txt").text));
        }

        [TearDown]
        public void TearDown() => EditorSceneManager.CloseScene(m_Scene, true);

        private T[] All<T>() where T : Component => m_Scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        [Test]
        public void ACardIsTurkishInTurkish()
        {
            m_Localization.SetLanguage(Language.Turkish);
            LevelUpCard card = All<LevelUpCard>().First();

            card.Show(new LevelUpChoice(LevelUpChoiceKind.UpgradePassive, m_Catalog.Passives.Single(p => p.Id == "might"), 1, 2), m_Localization, m_Economy);

            Assert.That(card.LinesText, Is.EqualTo("Hasar  +%10 » +%20"));
            card.Show(new LevelUpChoice(LevelUpChoiceKind.Heal, null, 0, 0), m_Localization, m_Economy);
            Assert.That(card.LinesText, Is.EqualTo("Can yeniler  +%20"));
        }
    }
}
