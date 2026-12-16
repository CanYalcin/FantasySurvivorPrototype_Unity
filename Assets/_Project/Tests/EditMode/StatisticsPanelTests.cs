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
    /// <summary>The shipped statistics panel with shipped skills (Docs/Specs/2026-12-15-balancing-design.md).</summary>
    public sealed class StatisticsPanelTests
    {
        private Scene m_Scene;
        private StatisticsPanel m_Panel;

        [SetUp]
        public void SetUp()
        {
            m_Scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Stage.unity", OpenSceneMode.Additive);
            m_Panel = m_Scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<StatisticsPanel>(true)).Single();
        }

        [TearDown]
        public void TearDown() => EditorSceneManager.CloseScene(m_Scene, true);

        private TMP_Text Text(int row, string name) => m_Panel.transform.Find("Row " + row).GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == name);

        private static SkillDefinition Skill(string name) => AssetDatabase.LoadAssetAtPath<SkillDefinition>($"Assets/_Project/Content/Skills/{name}.asset");

        [Test]
        public void ShowsARowPerSkillAndMarksTheBestValues()
        {
            var localization = new LocalizationService(LocalizationTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Localization/strings.txt").text));
            localization.SetLanguage(Language.Turkish);

            m_Panel.Fill(new[] { new SkillDamage(Skill("BasicAttack"), 0.604f, 320.4f), new SkillDamage(Skill("OrbitingBlades"), 0.396f, 1410f) }, localization);

            Assert.That((Text(0, "Name").text, Text(0, "Share").text, Text(0, "PerSecond").text), Is.EqualTo(("Kılıç Savuruşu", "%60", "320")));
            Assert.That((Text(1, "Name").text, Text(1, "Share").text, Text(1, "PerSecond").text), Is.EqualTo(("Dönen Bıçaklar", "%40", "1410")));
            Assert.That(Text(0, "Share").color, Is.EqualTo(Text(1, "PerSecond").color)); // gold
            Assert.That(Text(1, "Share").color, Is.EqualTo(Text(0, "PerSecond").color)); // white
            Assert.That(Text(0, "Share").color, Is.Not.EqualTo(Text(1, "Share").color));
            Assert.That(m_Panel.transform.Find("Row 2").gameObject.activeSelf, Is.False);
        }

        [Test]
        public void ThereIsARowForEverySkillSlot()
        {
            Assert.That(Enumerable.Range(0, 5).Count(i => m_Panel.transform.Find("Row " + i) != null), Is.EqualTo(Loadout.SkillSlots));
        }
    }
}
