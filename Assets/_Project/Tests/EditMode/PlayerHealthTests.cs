using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The player health component's events (TECHNICAL_DESIGN.md, Sections 7.1 and 7.3).</summary>
    public sealed class PlayerHealthTests
    {
        private GameObject m_Player;
        private PlayerHealth m_Health;
        private int m_Died;
        private int m_Damaged;
        private int m_Changed;
        private float m_LastDamage;

        [SetUp]
        public void SetUp()
        {
            // NUnit reuses one fixture instance for every test, so the counters are reset here.
            m_Died = m_Damaged = m_Changed = 0;
            m_LastDamage = 0f;
            m_Player = new GameObject("Player");
            m_Health = m_Player.AddComponent<PlayerHealth>(); // default maximum 100, regeneration 0.5/s, defence 0
            m_Health.Died += () => m_Died++;
            m_Health.Damaged += damage => { m_Damaged++; m_LastDamage = damage; };
            m_Health.HealthChanged += (current, maximum) => m_Changed++;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Player);
        }

        [Test]
        public void DiedIsRaisedExactlyOnce()
        {
            m_Health.TakeDamage(60f);
            Assert.That(m_Died, Is.EqualTo(0));

            m_Health.TakeDamage(60f);
            m_Health.TakeDamage(60f);
            Assert.That(m_Died, Is.EqualTo(1));
        }

        [Test]
        public void DamagedReportsTheDamageTakenAfterDefence()
        {
            var serialized = new SerializedObject(m_Health);
            serialized.FindProperty("m_Defence").floatValue = 100f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            m_Health.TakeDamage(10f);

            Assert.That(m_LastDamage, Is.EqualTo(5f).Within(1e-5f));
            Assert.That(m_Health.Current, Is.EqualTo(95f).Within(1e-5f));
        }

        [Test]
        public void NothingIsRaisedAfterDeath()
        {
            m_Health.TakeDamage(1000f);
            int changed = m_Changed;
            int damaged = m_Damaged;

            m_Health.TakeDamage(10f);
            m_Health.Heal(10f);
            m_Health.Tick(1f);

            Assert.That(m_Changed, Is.EqualTo(changed));
            Assert.That(m_Damaged, Is.EqualTo(damaged));
            Assert.That(m_Health.Current, Is.EqualTo(0f));
        }

        [Test]
        public void TickAtFullHealthRaisesNothing()
        {
            m_Health.Tick(1f);

            Assert.That(m_Changed, Is.EqualTo(0));
        }

        [Test]
        public void TickBelowFullHealthRegeneratesAndReportsIt()
        {
            m_Health.TakeDamage(10f);
            int changed = m_Changed;

            m_Health.Tick(2f);

            Assert.That(m_Health.Current, Is.EqualTo(91f).Within(1e-4f));
            Assert.That(m_Changed, Is.EqualTo(changed + 1));
        }

#if GAME_DEVTOOLS
        [Test]
        public void InvulnerabilityIgnoresDamageAndRaisesNothing()
        {
            m_Health.IsInvulnerable = true;

            Assert.That(m_Health.TakeDamage(50f), Is.EqualTo(0f));
            Assert.That(m_Health.Current, Is.EqualTo(100f));
            Assert.That(m_Damaged + m_Changed, Is.EqualTo(0));
        }
#endif
    }
}
