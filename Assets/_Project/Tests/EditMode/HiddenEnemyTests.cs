using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>An enemy that cannot be hit for a moment, such as a teleporting boss (TECHNICAL_DESIGN.md, Section 7.4).</summary>
    public sealed class HiddenEnemyTests
    {
        private GameObject m_Root;
        private EnemySystem m_Enemies;
        private EnemyHazardSystem m_Hazards;
        private PlayerHealth m_Player;
        private TestStillBehaviour m_Behaviour;
        private EnemyDefinition m_Definition;
        private TeleportAttack m_Teleport;
        private Enemy m_Hidden;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            m_Enemies = new EnemySystem(Prefab<Enemy>(), m_Root.transform);
            m_Hazards = new EnemyHazardSystem(Prefab<EnemyHazard>(), m_Root.transform);
            m_Player = Prefab<PlayerHealth>();
            m_Behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_Definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            TestAttack.Set(m_Definition, ("m_MaxHealth", 100f), ("m_Behaviour", m_Behaviour), ("m_ContactDamage", 10f), ("m_ContactRange", 1.8f));
            m_Teleport = ScriptableObject.CreateInstance<TeleportAttack>();
            m_Hidden = m_Enemies.Spawn(m_Definition, new Vector2(1f, 0f));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Definition);
            Object.DestroyImmediate(m_Behaviour);
            Object.DestroyImmediate(m_Teleport);
        }

        private T Prefab<T>() where T : Component
        {
            var component = new GameObject(typeof(T).Name).AddComponent<T>();
            component.transform.SetParent(m_Root.transform, false);
            return component;
        }

        private EnemyTickContext Context(float runTime) =>
            new EnemyTickContext(Vector2.zero, m_Enemies.ActiveEnemies, m_Player, runTime, hazards: m_Hazards);

        // The teleport is what hides an enemy.
        private void Hide() => m_Teleport.Begin(m_Hidden, new BossAttackState(), Context(0f));

        [Test]
        public void HiddenEnemyTakesNoDamageOrStatus()
        {
            Hide();

            Assert.That(m_Enemies.ApplyDamage(m_Hidden, 10f, 0f), Is.Zero);
            m_Enemies.ApplyBurn(m_Hidden, 2f, 3f, 0f);
            m_Enemies.ApplySlow(m_Hidden, 0.5f, 3f, 0f);
            m_Enemies.ApplyStun(m_Hidden, 3f, 0f);
            Assert.That(m_Hidden.CurrentHealth, Is.EqualTo(100f));
            Assert.That(m_Hidden.IsBurning || m_Hidden.IsSlowed || m_Hidden.IsStunned, Is.False);
        }

        [Test]
        public void HiddenEnemyIsNotTargetedOrHitByProjectiles()
        {
            var projectiles = new ProjectileSystem(Prefab<Projectile>(), m_Root.transform, new System.Random(1));
            Enemy behind = m_Enemies.Spawn(m_Definition, new Vector2(3f, 0f));
            Hide();

            Assert.That(SkillTargeting.Nearest(m_Enemies.ActiveEnemies, Vector2.zero, 10f), Is.SameAs(behind));
            Assert.That(SkillTargeting.InRange(m_Enemies.ActiveEnemies, Vector2.zero, 10f, new System.Collections.Generic.List<Enemy>()), Is.EqualTo(1));
            projectiles.Spawn(new ProjectileSpec { Velocity = new Vector2(300f, 0f), Radius = 0.2f, Damage = 10f, MaxHits = 1, Range = 20f, Size = Vector2.one });
            projectiles.Tick(m_Enemies, 0f, 1f / 60f, Vector2.zero);
            Assert.That(behind.CurrentHealth, Is.EqualTo(90f)); // it flew through the hidden one
        }

        [Test]
        public void HiddenEnemyDealsNoContactDamage()
        {
            Hide();

            m_Enemies.Tick(Context(0.1f), 0.1f);
            Assert.That(m_Player.Current, Is.EqualTo(100f));
        }

        [Test]
        public void BurnCanKillAHiddenBoss()
        {
            m_Enemies.ApplyBurn(m_Hidden, 1000f, 3f, 0f);
            Hide();

            m_Enemies.Tick(Context(0.6f), 0.1f);
            Assert.That(m_Hidden.IsDead, Is.True);
            m_Enemies.RemoveDead();
            Assert.That(m_Enemies.ActiveCount, Is.Zero);
            m_Hazards.Tick(new Vector2(0f, 0f), 0.5f, m_Player, 5f);
            Assert.That(m_Player.Current, Is.EqualTo(100f)); // its landing strike is gone with it
        }
    }
}
