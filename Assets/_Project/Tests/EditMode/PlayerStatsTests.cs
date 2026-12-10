using Game.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The minimal player stat model fed by passives (TECHNICAL_DESIGN.md, Section 7.2).</summary>
    public sealed class PlayerStatsTests
    {
        private PassiveDefinition m_Vitality;
        private PassiveDefinition m_Swiftness;
        private PassiveDefinition m_Might;
        private PassiveDefinition m_Magnet;
        private PlayerStats m_Stats;
        private int m_Changed;

        internal static PassiveDefinition CreatePassive(PassiveStat stat, float bonus)
        {
            var passive = ScriptableObject.CreateInstance<PassiveDefinition>();
            var serialized = new SerializedObject(passive);
            serialized.FindProperty("m_Id").stringValue = stat.ToString();
            serialized.FindProperty("m_Stat").enumValueIndex = (int)stat;
            serialized.FindProperty("m_BonusPerLevel").floatValue = bonus;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return passive;
        }

        [SetUp]
        public void SetUp()
        {
            m_Vitality = CreatePassive(PassiveStat.MaxHealth, 0.2f);
            m_Swiftness = CreatePassive(PassiveStat.MoveSpeed, 0.08f);
            m_Might = CreatePassive(PassiveStat.Damage, 0.1f);
            m_Magnet = CreatePassive(PassiveStat.PickupRadius, 0.1f);
            m_Stats = new PlayerStats(100f, 5f, 1.5f);
            m_Changed = 0;
            m_Stats.Changed += () => m_Changed++;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Vitality);
            Object.DestroyImmediate(m_Swiftness);
            Object.DestroyImmediate(m_Might);
            Object.DestroyImmediate(m_Magnet);
        }

        [Test]
        public void BaseValuesWithNoPassives()
        {
            Assert.That(m_Stats.MaxHealth, Is.EqualTo(100f));
            Assert.That(m_Stats.MoveSpeed, Is.EqualTo(5f));
            Assert.That(m_Stats.DamageMultiplier, Is.EqualTo(1f));
            Assert.That(m_Stats.PickupRadius, Is.EqualTo(1.5f));
        }

        [Test]
        public void EachPassiveScalesItsStat()
        {
            m_Stats.SetPassiveLevel(m_Vitality, 3);
            m_Stats.SetPassiveLevel(m_Swiftness, 5);
            m_Stats.SetPassiveLevel(m_Might, 2);
            m_Stats.SetPassiveLevel(m_Magnet, 5);

            Assert.That(m_Stats.MaxHealth, Is.EqualTo(160f).Within(1e-4f));
            Assert.That(m_Stats.MoveSpeed, Is.EqualTo(7f).Within(1e-4f));
            Assert.That(m_Stats.DamageMultiplier, Is.EqualTo(1.2f).Within(1e-4f));
            Assert.That(m_Stats.PickupRadius, Is.EqualTo(2.25f).Within(1e-4f));
        }

        [Test]
        public void ChangedIsRaisedOnALevelChange()
        {
            m_Stats.SetPassiveLevel(m_Vitality, 1);

            Assert.That(m_Changed, Is.EqualTo(1));
        }

        [Test]
        public void SettingTheSameLevelRaisesNothing()
        {
            m_Stats.SetPassiveLevel(m_Vitality, 1);
            m_Stats.SetPassiveLevel(m_Vitality, 1);

            Assert.That(m_Changed, Is.EqualTo(1));
        }
    
        [Test]
        public void HasteAndExpanseScaleTheirMultipliers()
        {
            PassiveDefinition haste = CreatePassive(PassiveStat.Cooldown, 0.06f);
            PassiveDefinition expanse = CreatePassive(PassiveStat.Area, 0.08f);
            try
            {
                Assert.That(m_Stats.CooldownMultiplier, Is.EqualTo(1f));
                Assert.That(m_Stats.AreaMultiplier, Is.EqualTo(1f));
                m_Stats.SetPassiveLevel(haste, 5);
                m_Stats.SetPassiveLevel(expanse, 5);
                Assert.That(m_Stats.CooldownMultiplier, Is.EqualTo(0.7f).Within(1e-5f));
                Assert.That(m_Stats.AreaMultiplier, Is.EqualTo(1.4f).Within(1e-5f));
            }
            finally
            {
                Object.DestroyImmediate(haste);
                Object.DestroyImmediate(expanse);
            }
        }
    }
}
