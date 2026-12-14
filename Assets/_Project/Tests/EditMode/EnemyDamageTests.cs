using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Enemy health, the single damage path, the hit flash and deferred death removal (TECHNICAL_DESIGN.md,
    /// Sections 6 and 7.4).
    /// </summary>
    public sealed class EnemyDamageTests
    {
        private const float k_Frame = 1f / 60f;
        private static readonly Color s_Tint = new Color(0.8f, 0.2f, 0.2f, 1f);

        private GameObject m_Root;
        private EnemySystem m_System;
        private PlayerHealth m_Player;
        private TestStillBehaviour m_Behaviour;
        private EnemyDefinition m_Definition;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var prefabObject = new GameObject("Enemy Prefab");
            prefabObject.transform.SetParent(m_Root.transform, false);
            prefabObject.AddComponent<SpriteRenderer>();
            m_System = new EnemySystem(prefabObject.AddComponent<Enemy>(), m_Root.transform);

            m_Player = new GameObject("Player").AddComponent<PlayerHealth>();
            m_Player.transform.SetParent(m_Root.transform, false);

            m_Behaviour = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_Definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(m_Definition);
            serialized.FindProperty("m_MaxHealth").floatValue = 10f;
            serialized.FindProperty("m_MoveSpeed").floatValue = 0f;
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_Behaviour;
            serialized.FindProperty("m_ContactDamage").floatValue = 1f;
            serialized.FindProperty("m_ContactRange").floatValue = 1.1f;
            serialized.FindProperty("m_ContactCooldown").floatValue = 1f;
            serialized.FindProperty("m_Tint").colorValue = s_Tint;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Definition);
            Object.DestroyImmediate(m_Behaviour);
        }

        [TestCase(EnemyRole.Ordinary, false, 10f)]
        [TestCase(EnemyRole.Ordinary, true, 11.5f)]
        [TestCase(EnemyRole.MiniBoss, false, 11.5f)]
        [TestCase(EnemyRole.StageBoss, false, 11.5f)]
        public void TheStrongEnemyBonusReachesBossesAndElitesOnly(EnemyRole role, bool elite, float expected)
        {
            TestAttack.Set(m_Definition, ("m_Role", (int)role), ("m_MaxHealth", 1000f), ("m_ContactDamage", 0f));
            var elites = ScriptableObject.CreateInstance<EliteSettings>();
            var system = new EnemySystem(m_Root.GetComponentInChildren<Enemy>(true), m_Root.transform, elites) { StrongEnemyDamageMultiplier = 1.15f };
            Enemy enemy = system.Spawn(m_Definition, new Vector2(5f, 0f), elite: elite);
            float full = enemy.CurrentHealth;

            Assert.That(system.ApplyDamage(enemy, 10f, 0f), Is.EqualTo(expected).Within(1e-3f));

            // Burn ticks take another path: 10 per second for one second.
            system.ApplyBurn(enemy, 10f, 1f, 0f);
            for (int i = 1; i <= 80; i++)
                system.Tick(new EnemyTickContext(Vector2.zero, system.ActiveEnemies, m_Player, i * k_Frame), k_Frame);
            Assert.That(full - enemy.CurrentHealth, Is.EqualTo(2f * expected).Within(1e-2f));
            Object.DestroyImmediate(elites);
        }

        private Enemy Spawn(float x = 5f) => m_System.Spawn(m_Definition, new Vector2(x, 0f));

        private void Tick(float runTime)
        {
            m_System.Tick(new EnemyTickContext(Vector2.zero, m_System.ActiveEnemies, m_Player, runTime), k_Frame);
        }

        private static Color RendererColor(Enemy enemy) => enemy.GetComponent<SpriteRenderer>().color;

        [Test]
        public void DamageReducesEnemyHealth()
        {
            Enemy enemy = Spawn();

            Assert.That(m_System.ApplyDamage(enemy, 4f, 0f), Is.EqualTo(4f));
            Assert.That(enemy.CurrentHealth, Is.EqualTo(6f));
        }

        [Test]
        public void LethalHitMarksDeadButKeepsTheEnemyRegistered()
        {
            Enemy enemy = Spawn();

            m_System.ApplyDamage(enemy, 10f, 0f);

            Assert.That(enemy.IsDead, Is.True);
            Assert.That(enemy.IsActive, Is.True);
            Assert.That(m_System.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void DeadEnemyTakesNoFurtherDamage()
        {
            Enemy enemy = Spawn();
            m_System.ApplyDamage(enemy, 10f, 0f);

            Assert.That(m_System.ApplyDamage(enemy, 10f, 0f), Is.EqualTo(0f));
        }

        [Test]
        public void RemoveDeadRemovesEveryDeadEnemyAndKeepsTheLiving()
        {
            Enemy first = Spawn(5f);
            Enemy second = Spawn(6f);
            Enemy survivor = Spawn(7f);
            Enemy last = Spawn(8f);
            m_System.ApplyDamage(first, 10f, 0f);
            m_System.ApplyDamage(second, 10f, 0f);
            m_System.ApplyDamage(last, 10f, 0f);

            m_System.RemoveDead();

            Assert.That(m_System.ActiveCount, Is.EqualTo(1));
            Assert.That(m_System.ActiveEnemies[0], Is.SameAs(survivor));
            Assert.That(survivor.IsActive, Is.True);
            Assert.That(first.IsActive || second.IsActive || last.IsActive, Is.False);
        }

        [Test]
        public void DeadEnemyDealsNoContactDamage()
        {
            Enemy enemy = Spawn(0.5f);
            m_System.ApplyDamage(enemy, 10f, 0f);

            Tick(0f);

            Assert.That(m_Player.Current, Is.EqualTo(100f));
        }

        [Test]
        public void HitFlashesWhiteThenReturnsToTint()
        {
            Enemy enemy = Spawn();

            m_System.ApplyDamage(enemy, 1f, 5f);
            Assert.That(RendererColor(enemy), Is.EqualTo(Color.white));

            Tick(5.05f);
            Assert.That(RendererColor(enemy), Is.EqualTo(Color.white));

            Tick(5.1f);
            Assert.That(RendererColor(enemy), Is.EqualTo(s_Tint));
        }

        [Test]
        public void PooledEnemyReturnsAliveAtFullHealthWithItsTint()
        {
            Enemy enemy = Spawn();
            m_System.ApplyDamage(enemy, 10f, 0f);
            m_System.RemoveDead();

            Enemy reused = Spawn();

            Assert.That(reused, Is.SameAs(enemy));
            Assert.That(reused.IsDead, Is.False);
            Assert.That(reused.CurrentHealth, Is.EqualTo(10f));
            Assert.That(RendererColor(reused), Is.EqualTo(s_Tint));
        }
    
        [Test]
        public void HealthMultiplierScalesSpawnedHealth()
        {
            Enemy tank = m_System.Spawn(m_Definition, new Vector2(5f, 0f), 10f);

            Assert.That(tank.CurrentHealth, Is.EqualTo(100f));
        }

        [Test]
        public void PooledEnemyAfterATankHasNormalHealth()
        {
            Enemy tank = m_System.Spawn(m_Definition, new Vector2(5f, 0f), 10f);
            m_System.Despawn(tank);

            Enemy normal = Spawn();
            Assert.That(normal, Is.SameAs(tank));
            Assert.That(normal.CurrentHealth, Is.EqualTo(10f));
        }
    
        [Test]
        public void DamageMultiplierScalesContactDamage()
        {
            m_System.Spawn(m_Definition, new Vector2(1.05f, 0f), 1f, 1.5f);
            Tick(0f);

            Assert.That(m_Player.Current, Is.EqualTo(98.5f).Within(1e-4f));
        }
    }
}
