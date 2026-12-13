using Game.Core;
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
            var wavePrefab = new GameObject("Wave Prefab").AddComponent<EnemyShot>();
            wavePrefab.transform.SetParent(m_Root.transform, false);
            m_Shots = new EnemyProjectileSystem(prefab, m_Root.transform, wavePrefab);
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
            Wave();
            Tick(Vector2.zero, Vector2.zero, 3);

            Assert.That(() => Tick(Vector2.zero, Vector2.zero), Is.Not.AllocatingGCMemory());
        }

        // Starts 10 units to the left, flies right at 7 units per second and grows from 1 by 0.15 per unit up to 3.
        private EnemyShot Wave(float speed = 7f, Enemy owner = null) =>
            m_Shots.FireWave(new Vector2(-10f, 0f), new Vector2(speed, 0f), 15f, 30f, 1f, 0.15f, 3f, owner);

        [Test]
        public void WaveGrowsWithDistance()
        {
            EnemyShot wave = Wave();
            var away = new Vector2(0f, 50f);

            Tick(away, away, 60); // 7 units
            Assert.That(wave.HalfWidth, Is.EqualTo(2.05f).Within(0.02f));
            Tick(away, away, 120);
            Assert.That(wave.HalfWidth, Is.EqualTo(3f).Within(1e-4f));
        }

        [TestCase(2.8f, true)]
        [TestCase(3.2f, false)]
        public void WaveHitsAcrossItsWidth(float beside, bool hit)
        {
            Wave(); // half-width 2.5 at the player, plus the player's 0.5
            var player = new Vector2(0f, beside);

            for (int i = 0; i < 88; i++) // until the front is just past the player, before it widens further
                Tick(player, player);
            Assert.That(m_Player.Current, Is.EqualTo(hit ? 85f : 100f).Within(1e-4f));
        }

        [Test]
        public void FastWaveDoesNotTunnel()
        {
            Wave(speed: 1000f); // 16.7 units in one frame

            Tick(Vector2.zero, Vector2.zero);
            Assert.That(m_Player.Current, Is.EqualTo(85f).Within(1e-4f));
        }

        [Test]
        public void WaveHitsOnceAndFliesOn()
        {
            Wave();

            Tick(Vector2.zero, Vector2.zero, 120);
            Assert.That(m_Player.Current, Is.EqualTo(85f).Within(1e-4f));
            Assert.That(m_Shots.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void PlayerRunningIntoTheWaveIsHit()
        {
            Wave(speed: 0.001f);

            Tick(new Vector2(-8f, 0f), new Vector2(-12f, 0f));
            Assert.That(m_Player.Current, Is.EqualTo(85f).Within(1e-4f));
        }

        [Test]
        public void ReusedWaveComesBackClean()
        {
            EnemyShot first = Wave();
            Tick(Vector2.zero, Vector2.zero, 120);
            m_Shots.DespawnAll();

            EnemyShot second = Wave();
            Assert.That(second, Is.SameAs(first));
            Assert.That(second.HalfWidth, Is.EqualTo(1f));
            Tick(Vector2.zero, Vector2.zero, 120);
            Assert.That(m_Player.Current, Is.EqualTo(70f).Within(1e-4f));
        }

        [Test]
        public void WaveVanishesWithItsOwner()
        {
            var enemyPrefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            enemyPrefab.transform.SetParent(m_Root.transform, false);
            var enemies = new EnemySystem(enemyPrefab, m_Root.transform);
            var behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            TestAttack.Set(definition, ("m_Behaviour", behaviour));
            try
            {
                Enemy owner = enemies.Spawn(definition, Vector2.zero);
                Wave(owner: owner);
                enemies.ApplyDamage(owner, 1000f, 0f);

                Tick(Vector2.zero, Vector2.zero, 120);
                Assert.That(m_Player.Current, Is.EqualTo(100f));
                Assert.That(m_Shots.ActiveCount, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(definition);
                Object.DestroyImmediate(behaviour);
            }
        }
    }
}
