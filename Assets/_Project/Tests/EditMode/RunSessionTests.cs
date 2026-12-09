using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The run tick's defeat handling (TECHNICAL_DESIGN.md, Section 6).</summary>
    public sealed class RunSessionTests
    {
        private GameObject m_Root;
        private PlayerHealth m_Health;
        private RunSession m_Session;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var player = new GameObject("Player");
            player.transform.SetParent(m_Root.transform, false);
            var movement = player.AddComponent<PlayerMovement>(); // no input action in EditMode: Tick does not move
            m_Health = player.AddComponent<PlayerHealth>();
            var prefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_Session = new RunSession(movement, m_Health, new EnemySystem(prefab, m_Root.transform));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
        }

        [Test]
        public void TickAdvancesRunTimeWhilePlaying()
        {
            m_Session.Tick(0.25f);

            Assert.That(m_Session.RunTime, Is.EqualTo(0.25f).Within(1e-6f));
            Assert.That(m_Session.Controller.State, Is.EqualTo(RunState.Playing));
        }

        [Test]
        public void DeathOutsideTheTickEndsTheRunBeforeAnythingSimulates()
        {
            m_Health.TakeDamage(1000f); // for example, from a developer tool

            m_Session.Tick(0.25f);

            Assert.That(m_Session.Controller.State, Is.EqualTo(RunState.Ended));
            Assert.That(m_Session.Controller.Outcome, Is.EqualTo(RunOutcome.Defeat));
            Assert.That(m_Session.RunTime, Is.EqualTo(0f));
        }

        [Test]
        public void NothingSimulatesAfterTheRunEnds()
        {
            m_Session.Controller.EndRun(RunOutcome.Defeat);

            m_Session.Tick(0.25f);

            Assert.That(m_Session.RunTime, Is.EqualTo(0f));
        }
    }
}
