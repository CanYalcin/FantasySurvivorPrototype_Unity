using System.Collections.Generic;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Elites: stronger individuals of a known enemy type (TECHNICAL_DESIGN.md, Section 7.4; phase 4c-2 design, Section 7.5).</summary>
    public sealed class EliteTests
    {
        private GameObject m_Root;
        private EnemySystem m_Enemies;
        private PlayerHealth m_Player;
        private TestStillBehaviour m_Behaviour;
        private EnemyDefinition m_Heavy;
        private EnemyDefinition m_Boss;
        private EliteSettings m_Elites;
        private StageWorld m_World;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            m_Elites = ScriptableObject.CreateInstance<EliteSettings>(); // the shipped defaults
            var marker = new GameObject("Marker");
            marker.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(Prefab<Enemy>(), m_Root.transform, m_Elites, new EliteMarkerPool(marker.transform, m_Root.transform));
            m_Player = Prefab<PlayerHealth>();
            m_Behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_Heavy = ScriptableObject.CreateInstance<EnemyDefinition>();
            TestAttack.Set(m_Heavy, ("m_MaxHealth", 60f), ("m_Behaviour", m_Behaviour), ("m_ContactDamage", 4f), ("m_ContactRange", 1f),
                ("m_CollisionRadius", 0.5f), ("m_Scale", 2f), ("m_XpReward", 4), ("m_GoldChance", 0.3f), ("m_GoldAmount", 2), ("m_HealthDropChance", 0.01f));
            m_Boss = Object.Instantiate(m_Heavy);
            TestAttack.Set(m_Boss, ("m_Role", (int)EnemyRole.MiniBoss));
            m_World = new StageWorld(new Vector2(300f, 300f), new ObstacleData[0]);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Heavy);
            Object.DestroyImmediate(m_Boss);
            Object.DestroyImmediate(m_Behaviour);
            Object.DestroyImmediate(m_Elites);
        }

        private T Prefab<T>() where T : Component
        {
            var component = new GameObject(typeof(T).Name).AddComponent<T>();
            component.transform.SetParent(m_Root.transform, false);
            return component;
        }

        private Enemy SpawnElite(Vector2 position = default) => m_Enemies.Spawn(m_Heavy, position, 2f, 1.5f, elite: true);

        private void Tick(Vector2 player, float runTime) =>
            m_Enemies.Tick(new EnemyTickContext(player, m_Enemies.ActiveEnemies, m_Player, runTime), 0.1f);

        [Test]
        public void EliteMultipliersApply()
        {
            Enemy elite = SpawnElite();

            Assert.That(elite.IsElite, Is.True);
            Assert.That(elite.CurrentHealth, Is.EqualTo(480f).Within(1e-3f)); // 60 × the minute's 2 × 4
            Assert.That(elite.DamageMultiplier, Is.EqualTo(2.25f).Within(1e-4f)); // the minute's 1.5 × 1.5
            Assert.That(elite.CollisionRadius, Is.EqualTo(0.65f).Within(1e-4f));
            Assert.That(elite.Scale, Is.EqualTo(2.6f).Within(1e-4f));
            Assert.That(elite.transform.localScale.x, Is.EqualTo(2.6f).Within(1e-4f));

            Tick(new Vector2(1.25f, 0f), 0f); // beyond the ordinary contact range of 1
            Assert.That(m_Player.Current, Is.EqualTo(91f).Within(1e-3f)); // 4 × 2.25
        }

        [Test]
        public void EliteRewards()
        {
            Enemy elite = SpawnElite();
            Enemy ordinary = m_Enemies.Spawn(m_Heavy, Vector2.zero);

            Assert.That((elite.XpReward, elite.GoldChance, elite.GoldAmount, elite.HealthDropChance), Is.EqualTo((20, 1f, 10, 0.25f)));
            Assert.That((ordinary.XpReward, ordinary.GoldChance, ordinary.GoldAmount, ordinary.HealthDropChance), Is.EqualTo((4, 0.3f, 2, 0.01f)));
        }

        [Test]
        public void EliteStunLastsHalfAsLong()
        {
            Enemy elite = SpawnElite();
            m_Enemies.ApplyStun(elite, 1f, 0f);

            Tick(new Vector2(50f, 0f), 0.45f);
            Assert.That(elite.IsStunned, Is.True);
            Tick(new Vector2(50f, 0f), 0.55f);
            Assert.That(elite.IsStunned, Is.False);
        }

        [Test]
        public void EliteCarriesAMarkerAndReturnsIt()
        {
            Enemy elite = SpawnElite();
            Transform marker = elite.transform.GetChild(0);
            Assert.That(marker.gameObject.activeSelf, Is.True);
            Assert.That(m_Enemies.EliteCount, Is.EqualTo(1));

            m_Enemies.DespawnAll();
            Assert.That(elite.transform.childCount, Is.Zero);
            Assert.That(marker.gameObject.activeSelf, Is.False);
            Assert.That(m_Enemies.EliteCount, Is.Zero);
            Assert.That(SpawnElite().transform.GetChild(0), Is.SameAs(marker));
        }

        [Test]
        public void ReusedEliteIsOrdinaryAgain()
        {
            Enemy elite = SpawnElite();
            m_Enemies.DespawnAll();

            Enemy ordinary = m_Enemies.Spawn(m_Heavy, Vector2.zero);
            Assert.That(ordinary, Is.SameAs(elite));
            Assert.That(ordinary.IsElite, Is.False);
            Assert.That(ordinary.CurrentHealth, Is.EqualTo(60f));
            Assert.That(ordinary.CollisionRadius, Is.EqualTo(0.5f));
            Assert.That(ordinary.transform.localScale.x, Is.EqualTo(2f));
            Assert.That(ordinary.transform.childCount, Is.Zero);
        }

        private SpawnDirector Director(int target, params BossEvent[] bosses)
        {
            SpawnSettings settings = SpawnSettings.Default;
            settings.Entries[0].Enemy = m_Heavy;
            settings.TargetAlivePerMinute = new[] { target };
            settings.Swarms = new SwarmEvent[0];
            settings.Bosses = bosses;
            return new SpawnDirector(settings, m_Enemies, m_World, new System.Random(1));
        }

        private static readonly Rect s_View = new Rect(-10f, -5f, 20f, 10f);

        [Test]
        public void ElitesAreNotCulledButRelocated()
        {
            SpawnDirector director = Director(0);
            Enemy near = SpawnElite(new Vector2(20f, 0f)); // beyond the despawn distance of 18
            Enemy far = SpawnElite(new Vector2(30f, 0f));

            director.Tick(1f, 0.1f, Vector2.zero, s_View);
            Assert.That(near.Position, Is.EqualTo(new Vector2(20f, 0f)));
            Assert.That(far.IsActive, Is.True);
            Assert.That(far.Position.magnitude, Is.LessThan(14f));
            Assert.That(s_View.Contains(far.Position), Is.False);
        }

        [Test]
        public void ElitesDoNotCountTowardTheTarget()
        {
            SpawnDirector director = Director(3);
            SpawnElite(new Vector2(5f, 0f));

            for (int i = 1; i <= 20; i++)
                director.Tick(i * 0.1f, 0.1f, Vector2.zero, s_View);
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(4));
        }

        [Test]
        public void EscortsArriveWithTheirBoss()
        {
            SpawnDirector director = Director(0,
                new BossEvent { TimeSeconds = 300f, Enemy = m_Boss },
                new BossEvent { TimeSeconds = 600f, Enemy = m_Boss, Escorts = new[] { new Escort { Enemy = m_Heavy, Count = 2 } } });
            var arrivals = new List<Enemy>();
            director.BossSpawned += arrivals.Add;

            director.Tick(300f, 0.1f, Vector2.zero, s_View);
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(1));
            director.Tick(600f, 0.1f, Vector2.zero, s_View);
            Assert.That(m_Enemies.ActiveCount, Is.EqualTo(4));
            Assert.That(m_Enemies.EliteCount, Is.EqualTo(2));
            Assert.That(arrivals, Is.EqualTo(director.Bosses.Living));
            foreach (Enemy enemy in m_Enemies.ActiveEnemies)
                Assert.That(s_View.Contains(enemy.Position), Is.False);
        }
    }
}
