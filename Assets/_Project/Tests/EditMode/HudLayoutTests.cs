using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>The Run Gold counter and the skill and passive slot rows (TECHNICAL_DESIGN.md, Section 7.9).</summary>
    public sealed class HudLayoutTests
    {
        private GameObject m_Root;
        private EconomyConfig m_Economy;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root", typeof(RectTransform));
            m_Economy = ScriptableObject.CreateInstance<EconomyConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Economy);
        }

        private Image[] Images(string prefix, int count)
        {
            var images = new Image[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject(prefix + i, typeof(RectTransform));
                go.transform.SetParent(m_Root.transform, false);
                images[i] = go.AddComponent<Image>();
            }

            return images;
        }

        private static void Assign(SerializedObject so, string property, Image[] images)
        {
            SerializedProperty array = so.FindProperty(property);
            array.arraySize = images.Length;
            for (int i = 0; i < images.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = images[i];
        }

        private static int CountEnabled(Image[] images, int from, int count)
        {
            int enabled = 0;
            for (int i = from; i < from + count; i++)
                if (images[i].enabled)
                    enabled++;
            return enabled;
        }

        [Test]
        public void RunGoldCounterShowsTheAmount()
        {
            var text = new GameObject("Gold", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(m_Root.transform, false);
            var counter = m_Root.AddComponent<RunGoldCounter>();
            var so = new SerializedObject(counter);
            so.FindProperty("m_Text").objectReferenceValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();
            var progress = new RunState(m_Economy);

            counter.Initialize(progress);
            Assert.That(text.text, Is.EqualTo("0"));

            progress.AddRunGold(25);
            Assert.That(text.text, Is.EqualTo("25"));
        }

        [Test]
        public void SlotRowsShowOwnedItemsAndUpdateOnLoadoutChange()
        {
            Image[] activeIcons = Images("ActiveIcon", 4);
            Image[] passiveIcons = Images("PassiveIcon", 4);
            Image[] activePips = Images("ActivePip", 20);
            Image[] passivePips = Images("PassivePip", 20);
            var view = m_Root.AddComponent<SlotRowsView>();
            var so = new SerializedObject(view);
            Assign(so, "m_ActiveIcons", activeIcons);
            Assign(so, "m_PassiveIcons", passiveIcons);
            Assign(so, "m_ActivePips", activePips);
            Assign(so, "m_PassivePips", passivePips);
            so.ApplyModifiedPropertiesWithoutUndo();

            var skill = ScriptableObject.CreateInstance<SkillDefinition>();
            PassiveDefinition passive = PlayerStatsTests.CreatePassive(PassiveStat.MaxHealth, 0.2f);
            try
            {
                var loadout = new Loadout();
                loadout.AddSkill(skill);
                view.Initialize(loadout);

                Assert.That(activeIcons[0].enabled, Is.True);
                Assert.That(activeIcons[1].enabled, Is.False);
                Assert.That(CountEnabled(activePips, 0, 5), Is.EqualTo(1));
                Assert.That(passiveIcons[0].enabled, Is.False);

                for (int level = 1; level <= 3; level++)
                    LevelUpService.Apply(loadout, new LevelUpChoice(level == 1 ? LevelUpChoiceKind.NewPassive : LevelUpChoiceKind.UpgradePassive, passive, level - 1, level));

                Assert.That(passiveIcons[0].enabled, Is.True);
                Assert.That(CountEnabled(passivePips, 0, 5), Is.EqualTo(3));
            }
            finally
            {
                Object.DestroyImmediate(skill);
                Object.DestroyImmediate(passive);
            }
        }
    }
}
