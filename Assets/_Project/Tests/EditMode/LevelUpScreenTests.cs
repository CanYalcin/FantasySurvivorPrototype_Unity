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
        private LevelUpScreen m_Screen;

        [SetUp]
        public void SetUp()
        {
            m_Scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Stage.unity", OpenSceneMode.Additive);
            m_Catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>("Assets/_Project/Content/ContentCatalog.asset");
            m_Economy = AssetDatabase.LoadAssetAtPath<EconomyConfig>("Assets/_Project/Content/EconomyConfig.asset");
            m_Localization = new LocalizationService(LocalizationTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Localization/strings.txt").text));
            m_Screen = All<LevelUpScreen>().Single();
        }

        [TearDown]
        public void TearDown() => EditorSceneManager.CloseScene(m_Scene, true);

        private T[] All<T>() where T : Component => m_Scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        private static T Prefab<T>(Component parent) where T : Component
        {
            var prefab = new GameObject(typeof(T).Name).AddComponent<T>();
            prefab.transform.SetParent(parent.transform, false);
            return prefab;
        }

        // Settings can be opened from the pause menu while the cards wait behind it.
        [Test]
        public void WaitingCardsFollowTheLanguage()
        {
            var health = All<PlayerHealth>().Single();
            var run = new RunSession(All<PlayerMovement>().Single(), health, new EnemySystem(Prefab<Enemy>(health), health.transform),
                new SkillSystem(), new PickupSystem(Prefab<Pickup>(health), health.transform, PickupSettings.Default), new RunState(m_Economy), new RunEvents());
            var flow = new LevelUpFlow(run, new PauseController(), new Loadout(), new PlayerStats(100f, 5f, 1.5f), new SkillDefinition[0],
                m_Catalog.Passives, m_Economy, 1);
            m_Screen.Initialize(flow, m_Localization, m_Economy);
            run.AddXp(run.Progress.XpToNextLevel);
            flow.Tick();
            Assert.That(flow.IsOpen, Is.True);
            string Level() => m_Screen.GetComponentsInChildren<LevelUpCard>().First().GetComponentsInChildren<TMP_Text>().Single(t => t.name == "Level").text;
            Assert.That(Level(), Is.EqualTo("New"));

            m_Localization.SetLanguage(Language.Turkish);

            Assert.That(Level(), Is.EqualTo("Yeni"));
            flow.Choose(0);
            Assert.That(flow.IsOpen, Is.False);
            m_Localization.SetLanguage(Language.English); // a closed screen stays closed
            Assert.That(m_Screen.enabled, Is.False);
        }

        [Test]
        public void ACardIsTurkishInTurkish()
        {
            m_Localization.SetLanguage(Language.Turkish);
            LevelUpCard card = All<LevelUpCard>().First();

            card.Show(new LevelUpChoice(LevelUpChoiceKind.UpgradePassive, m_Catalog.Passives.Single(p => p.Id == "might"), 1, 2), m_Localization, m_Economy);

            Assert.That(card.LinesText, Is.EqualTo("Hasar  +%10 → +%20"));
            card.Show(new LevelUpChoice(LevelUpChoiceKind.Heal, null, 0, 0), m_Localization, m_Economy);
            Assert.That(card.LinesText, Is.EqualTo("Can yeniler  +%20"));
        }
    }
}
