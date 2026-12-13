using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The exploder: it runs at the player and blows up, or blows up where it is killed (TECHNICAL_DESIGN.md, Section 7.4).</summary>
    public sealed class ExploderBehaviourTests
    {
        private const float k_Step = 0.05f;

        private GameObject m_Root;
        private EconomyConfig m_Economy;
        private ExploderBehaviour m_Exploder;
        private EnemyDefinition m_Definition;
        private EnemySystem m_Enemies;
        private EnemyHazardSystem m_Hazards;
        private PlayerHealth m_Player;
        private PickupSystem m_Pickups;
        private RunSession m_Session;
        private int m_Kills;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            m_Enemies = new EnemySystem(Prefab<Enemy>(), m_Root.transform);
            m_Hazards = new EnemyHazardSystem(Prefab<EnemyHazard>(), m_Root.transform);
            m_Player = Prefab<PlayerHealth>();
            m_Economy = ScriptableObject.CreateInstance<EconomyConfig>();
            m_Pickups = new PickupSystem(Prefab<Pickup>(), m_Root.transform, PickupSettings.Default);
            m_Exploder = ScriptableObject.CreateInstance<ExploderBehaviour>();
            m_Definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            TestAttack.Set(m_Definition, ("m_MaxHealth", 15f), ("m_MoveSpeed", 3.4f), ("m_Behaviour", m_Exploder), ("m_XpReward", 2));
            var events = new RunEvents();
            m_Kills = 0;
            events.EnemyKilled += (_, _) => m_Kills++;
            m_Session = new RunSession(Prefab<PlayerMovement>(), m_Player, m_Enemies, new SkillSystem(), m_Pickups, new RunState(m_Economy), events,
                hazards: m_Hazards);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Definition);
            Object.DestroyImmediate(m_Exploder);
            Object.DestroyImmediate(m_Economy);
        }

        private T Prefab<T>() where T : Component
        {
            var component = new GameObject(typeof(T).Name).AddComponent<T>();
            component.transform.SetParent(m_Root.transform, false);
            return component;
        }

        // The player stands at the origin.
        private void Run(float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / k_Step); i > 0; i--)
                m_Session.Tick(k_Step, new Rect(-10f, -5f, 20f, 10f));
        }

        [Test]
        public void StopsAndMarksAtTheTriggerDistance()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(4f, 0f), 1f, 1.5f);

            Run(0.5f);
            Assert.That(m_Hazards.ActiveCount, Is.Zero);
            Run(0.3f);
            Assert.That(enemy.Position.x, Is.InRange(1.6f, 1.8f));
            EnemyHazard marker = m_Hazards.ActiveHazards[0];
            Assert.That(marker.Centre, Is.EqualTo(enemy.Position));
            Assert.That(marker.Radius, Is.EqualTo(2.5f));
            Assert.That(marker.Damage, Is.EqualTo(18f).Within(1e-4f)); // 12 × 1.5

            float x = enemy.Position.x;
            Run(0.5f);
            Assert.That(enemy.Position.x, Is.EqualTo(x));
            Assert.That(m_Hazards.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void ExplodesAndIsGoneWithoutRewards()
        {
            m_Enemies.Spawn(m_Definition, new Vector2(1.5f, 0f));

            Run(0.9f);
            Assert.That(m_Player.Current, Is.EqualTo(100f));
            Run(0.3f);
            Assert.That(m_Player.Current, Is.EqualTo(88f).Within(0.2f));
            Assert.That(m_Enemies.ActiveCount, Is.Zero);
            Assert.That(m_Pickups.ActiveCount, Is.Zero);
            Assert.That(m_Kills, Is.Zero);
        }

        [Test]
        public void KilledEarlyLeavesOneExplosion()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(8f, 0f));
            m_Enemies.ApplyDamage(enemy, 100f, 0f);

            Run(0.1f);
            Assert.That(m_Kills, Is.EqualTo(1));
            Assert.That(m_Enemies.ActiveCount, Is.Zero);
            Assert.That(m_Hazards.ActiveCount, Is.EqualTo(1));
            Assert.That(m_Hazards.ActiveHazards[0].Centre, Is.EqualTo(new Vector2(8f, 0f)));
            Run(0.7f);
            Assert.That(m_Hazards.ActiveCount, Is.EqualTo(1)); // it outlives the exploder
        }

        [Test]
        public void KilledWhilePrimedLeavesNoSecondExplosion()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(1.5f, 0f));
            Run(0.2f);
            m_Enemies.ApplyDamage(enemy, 100f, 0f);

            Run(0.1f);
            Assert.That(m_Kills, Is.EqualTo(1));
            Assert.That(m_Hazards.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void ClearedExploderDoesNotExplode()
        {
            m_Enemies.Spawn(m_Definition, new Vector2(8f, 0f));
            m_Enemies.DespawnAll(); // what culling and the developer Clear do

            Run(0.1f);
            Assert.That(m_Hazards.ActiveCount, Is.Zero);
        }
    }
}
