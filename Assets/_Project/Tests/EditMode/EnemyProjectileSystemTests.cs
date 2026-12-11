using Game.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Game.Tests
{
    /// <summary>Enemy shots: swept hits against the moving player, range and pooling (TECHNICAL_DESIGN.md, Section 9.2).</summary>
    public sealed class EnemyProjectileSystemTests
    {
        private const float k_Frame = 1f / 60f;
        private const float k_PlayerRadius = 0.5f;

        private GameObject m_Root;
        private PlayerHealth m_Player;
        private EnemyProjectileSystem m_Shots;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            m_Player = new GameObject("Player").AddComponent<PlayerHealth>(); // 100 health, no defence
            m_Player.transform.SetParent(m_Root.transform, false);
            var prefab = new GameObject("Shot Prefab").AddComponent<EnemyShot>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_Shots = new EnemyProjectileSystem(prefab, m_Root.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
        }

        private void Tick(Vector2 previous, Vector2 current, int frames = 1)
        {
            for (int i = 0; i < frames; i++)
                m_Shots.Tick(previous, current, k_PlayerRadius, m_Player, k_Frame);
        }

        [Test]
        public void ShotHitsAStillPlayerOnItsPath()
        {
            m_Shots.Fire(new Vector2(-3f, 0f), new Vector2(6f, 0f), 3f, 12f);

            Tick(Vector2.zero, Vector2.zero, 30);
            Assert.That(m_Player.Current, Is.EqualTo(97f).Within(1e-4f));
            Assert.That(m_Shots.ActiveCount, Is.Zero);
        }

        [Test]
        public void FastShotDoesNotTunnel()
        {
            m_Shots.Fire(new Vector2(-1.5f, 0f), new Vector2(180f, 0f), 3f, 12f); // 3 units in one frame

            Tick(Vector2.zero, Vector2.zero);
            Assert.That(m_Player.Current, Is.EqualTo(97f).Within(1e-4f));
        }

        [Test]
        public void SidestepMisses()
        {
            m_Shots.Fire(new Vector2(-3f, 0f), new Vector2(6f, 0f), 3f, 12f);
            var aside = new Vector2(0f, 2f);

            Tick(aside, aside, 150);
            Assert.That(m_Player.Current, Is.EqualTo(100f));
            Assert.That(m_Shots.ActiveCount, Is.Zero); // gone at its range
        }

        [Test]
        public void PlayerMovingIntoAShotIsHit()
        {
            m_Shots.Fire(new Vector2(0f, 1f), Vector2.zero, 3f, 12f);

            Tick(new Vector2(0f, 2.2f), new Vector2(0f, -0.2f));
            Assert.That(m_Player.Current, Is.EqualTo(97f).Within(1e-4f));
        }

        [Test]
        public void RangeDespawnsTheShot()
        {
            m_Shots.Fire(Vector2.zero + new Vector2(0f, 10f), new Vector2(6f, 0f), 3f, 12f);

            Tick(Vector2.zero, Vector2.zero, 119);
            Assert.That(m_Shots.ActiveCount, Is.EqualTo(1));
            Tick(Vector2.zero, Vector2.zero, 3);
            Assert.That(m_Shots.ActiveCount, Is.Zero);
            Assert.That(m_Shots.PooledCount, Is.EqualTo(1));
        }

        [Test]
        public void ReusedShotComesBackClean()
        {
            EnemyShot first = m_Shots.Fire(new Vector2(-1f, 0f), new Vector2(120f, 0f), 3f, 12f);
            Tick(Vector2.zero, Vector2.zero);
            Assert.That(m_Shots.ActiveCount, Is.Zero);

            EnemyShot second = m_Shots.Fire(new Vector2(0f, 10f), new Vector2(6f, 0f), 3f, 12f);
            Assert.That(second, Is.SameAs(first));
            Assert.That(second.Position, Is.EqualTo(new Vector2(0f, 10f)));
            Tick(Vector2.zero, Vector2.zero, 60);
            Assert.That(m_Shots.ActiveCount, Is.EqualTo(1)); // travelled distance restarted
        }

        [Test]
        public void ShotTickAllocatesNothingOnceWarm()
        {
            for (int i = 0; i < 10; i++)
                m_Shots.Fire(new Vector2(-6f, i + 5f), new Vector2(1f, 0f), 3f, 12f);
            Tick(Vector2.zero, Vector2.zero, 3);

            Assert.That(() => Tick(Vector2.zero, Vector2.zero), Is.Not.AllocatingGCMemory());
        }
    }
}
