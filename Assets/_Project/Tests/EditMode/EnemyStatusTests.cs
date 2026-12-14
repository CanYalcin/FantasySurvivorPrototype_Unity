using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Game.Tests
{
    /// <summary>Burn, slow and stun on enemies (TECHNICAL_DESIGN.md, Section 7.6; phase 3b-1 design, Section 7.2).</summary>
    public sealed class EnemyStatusTests
    {
        private static readonly Color s_DefinitionTint = new Color(1f, 0f, 0f);
        private static readonly Color s_Burn = new Color(1f, 0.55f, 0.2f);
        private static readonly Color s_Slow = new Color(0.55f, 0.8f, 1f);
        private static readonly Color s_Stun = new Color(0.6f, 0.6f, 0.6f);

        private GameObject m_Root;
        private EnemySystem m_System;
        private PlayerHealth m_Player;
        private TestStillBehaviour m_Still;
        private ChaseBehaviour m_Chase;
        private EnemyDefinition m_StillDefinition;
        private EnemyDefinition m_ChaseDefinition;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var prefabObject = new GameObject("Enemy Prefab");
            prefabObject.AddComponent<SpriteRenderer>();
            var prefab = prefabObject.AddComponent<Enemy>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_System = new EnemySystem(prefab, m_Root.transform);

            m_Player = new GameObject("Player").AddComponent<PlayerHealth>();
            m_Player.transform.SetParent(m_Root.transform, false);

            m_Still = ScriptableObject.CreateInstance<TestStillBehaviour>();
            m_Chase = ScriptableObject.CreateInstance<ChaseBehaviour>();
            m_StillDefinition = CreateDefinition(m_Still, health: 100f, contactDamage: 1f);
            m_ChaseDefinition = CreateDefinition(m_Chase, health: 100f, contactDamage: 0f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_StillDefinition);
            Object.DestroyImmediate(m_ChaseDefinition);
            Object.DestroyImmediate(m_Still);
            Object.DestroyImmediate(m_Chase);
        }

        private static EnemyDefinition CreateDefinition(EnemyBehaviour behaviour, float health, float contactDamage)
        {
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("m_MaxHealth").floatValue = health;
            serialized.FindProperty("m_MoveSpeed").floatValue = 2.5f;
            serialized.FindProperty("m_Behaviour").objectReferenceValue = behaviour;
            serialized.FindProperty("m_ContactDamage").floatValue = contactDamage;
            serialized.FindProperty("m_ContactRange").floatValue = 1.1f;
            serialized.FindProperty("m_ContactCooldown").floatValue = 1f;
            serialized.FindProperty("m_Tint").colorValue = s_DefinitionTint;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        private void Tick(float runTime, float deltaTime = 0.1f)
        {
            m_System.Tick(new EnemyTickContext(Vector2.zero, m_System.ActiveEnemies, m_Player, runTime), deltaTime);
        }

        private void TickTo(float from, float to)
        {
            for (int i = Mathf.RoundToInt(from * 10f) + 1; i <= Mathf.RoundToInt(to * 10f); i++)
                Tick(i * 0.1f);
        }

        private static Color TintOf(Enemy enemy) => enemy.GetComponent<SpriteRenderer>().color;

        [Test]
        public void BurnTicksEveryHalfSecondForItsDuration()
        {
            Enemy enemy = m_System.Spawn(m_StillDefinition, new Vector2(5f, 0f));
            m_System.ApplyBurn(enemy, 2f, 3f, 0f);

            TickTo(0f, 3f);
            Assert.That(enemy.CurrentHealth, Is.EqualTo(94f).Within(1e-4f));

            TickTo(3f, 3.5f);
            Assert.That(enemy.CurrentHealth, Is.EqualTo(94f).Within(1e-4f));
            Assert.That(enemy.IsBurning, Is.False);
        }

        private Enemy SpawnWithResistances(float stun, float slow)
        {
            var serialized = new SerializedObject(m_StillDefinition);
            serialized.FindProperty("m_StunResistance").floatValue = stun;
            serialized.FindProperty("m_SlowResistance").floatValue = slow;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return m_System.Spawn(m_StillDefinition, new Vector2(5f, 0f));
        }

        [Test]
        public void StunImmuneEnemyIsNotStunned()
        {
            Enemy enemy = SpawnWithResistances(stun: 0f, slow: 1f);
            m_System.ApplyStun(enemy, 2f, 1f);

            Assert.That(enemy.IsStunned, Is.False);
            Assert.That(TintOf(enemy), Is.EqualTo(s_DefinitionTint));
        }

        [Test]
        public void SlowResistanceScalesTheSlow()
        {
            Enemy enemy = SpawnWithResistances(stun: 1f, slow: 0.5f);
            m_System.ApplySlow(enemy, 0.4f, 2f, 0f);

            Assert.That(enemy.MoveSpeedMultiplier, Is.EqualTo(0.8f).Within(1e-5f));
        }

        [Test]
        public void ReburningRefreshesWithoutStacking()
        {
            Enemy enemy = m_System.Spawn(m_StillDefinition, new Vector2(5f, 0f));
            m_System.ApplyBurn(enemy, 2f, 3f, 0f);
            TickTo(0f, 2f);
            m_System.ApplyBurn(enemy, 2f, 3f, 2f);

            TickTo(2f, 6f);
            Assert.That(enemy.CurrentHealth, Is.EqualTo(90f).Within(1e-4f));
        }

        [Test]
        public void BurnTicksDoNotFlash()
        {
            Enemy enemy = m_System.Spawn(m_StillDefinition, new Vector2(5f, 0f));
            m_System.ApplyBurn(enemy, 2f, 3f, 0f);

            TickTo(0f, 0.5f);
            Assert.That(enemy.CurrentHealth, Is.EqualTo(99f).Within(1e-4f));
            Assert.That(TintOf(enemy), Is.EqualTo(s_Burn));
        }

        [Test]
        public void BurnCanKillAndTheKillIsResolvedOnce()
        {
            EnemyDefinition fragile = CreateDefinition(m_Still, health: 1f, contactDamage: 0f);
            try
            {
                Enemy enemy = m_System.Spawn(fragile, new Vector2(5f, 0f));
                m_System.ApplyBurn(enemy, 4f, 3f, 0f);
                TickTo(0f, 0.5f);
                Assert.That(enemy.IsDead, Is.True);

                int kills = 0;
                m_System.RemoveDead(_ => kills++);
                m_System.RemoveDead(_ => kills++);
                Assert.That(kills, Is.EqualTo(1));
                Assert.That(m_System.ActiveCount, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(fragile);
            }
        }

        // A pit renews a short slow of the shard's own strength all the time.
        [Test]
        public void AnEqualSlowNeverShortensALongerOne()
        {
            Enemy enemy = m_System.Spawn(m_StillDefinition, new Vector2(5f, 0f));
            m_System.ApplySlow(enemy, 0.4f, 2f, 0f);
            m_System.ApplySlow(enemy, 0.4f, 0.2f, 0.1f);

            TickTo(0f, 1.9f);
            Assert.That(enemy.IsSlowed, Is.True);
            m_System.ApplySlow(enemy, 0.4f, 1f, 1.9f);
            TickTo(1.9f, 2.8f);
            Assert.That(enemy.IsSlowed, Is.True);
        }

        [Test]
        public void StrongestSlowWins()
        {
            Enemy enemy = m_System.Spawn(m_StillDefinition, new Vector2(5f, 0f));
            m_System.ApplySlow(enemy, 0.3f, 1.5f, 0f);
            m_System.ApplySlow(enemy, 0.2f, 5f, 0f);
            Assert.That(enemy.MoveSpeedMultiplier, Is.EqualTo(0.7f).Within(1e-5f));

            TickTo(0f, 0.5f);
            m_System.ApplySlow(enemy, 0.4f, 2f, 0.5f);
            Assert.That(enemy.MoveSpeedMultiplier, Is.EqualTo(0.6f).Within(1e-5f));

            TickTo(0.5f, 2.5f);
            Assert.That(enemy.MoveSpeedMultiplier, Is.EqualTo(1f));
            Assert.That(enemy.IsSlowed, Is.False);
        }

        [Test]
        public void StunStopsMovementAndContactDamage()
        {
            Enemy chaser = m_System.Spawn(m_ChaseDefinition, new Vector2(3f, 0f));
            Enemy biter = m_System.Spawn(m_StillDefinition, new Vector2(1.05f, 0f));
            m_System.ApplyStun(chaser, 0.5f, 0f);
            m_System.ApplyStun(biter, 0.5f, 0f);
            Assert.That(chaser.MoveSpeedMultiplier, Is.Zero);

            TickTo(0f, 0.4f);
            Assert.That(chaser.Position.x, Is.EqualTo(3f));
            Assert.That(m_Player.Current, Is.EqualTo(100f));

            TickTo(0.4f, 0.6f);
            Assert.That(chaser.Position.x, Is.LessThan(3f));
            Assert.That(m_Player.Current, Is.LessThan(100f));
        }

        [Test]
        public void ChaseSpeedFollowsTheSlow()
        {
            Enemy enemy = m_System.Spawn(m_ChaseDefinition, new Vector2(5f, 0f));
            m_System.ApplySlow(enemy, 0.5f, 5f, 0f);

            Tick(0.1f);
            Assert.That(enemy.Position.x, Is.EqualTo(5f - 2.5f * 0.1f * 0.5f).Within(1e-4f));
        }

        [Test]
        public void TintFollowsStatusPriority()
        {
            Enemy enemy = m_System.Spawn(m_StillDefinition, new Vector2(5f, 0f));
            Assert.That(TintOf(enemy), Is.EqualTo(s_DefinitionTint));

            m_System.ApplyBurn(enemy, 2f, 3f, 0f);
            Assert.That(TintOf(enemy), Is.EqualTo(s_Burn));
            m_System.ApplySlow(enemy, 0.3f, 3f, 0f);
            Assert.That(TintOf(enemy), Is.EqualTo(s_Slow));
            m_System.ApplyStun(enemy, 3f, 0f);
            Assert.That(TintOf(enemy), Is.EqualTo(s_Stun));

            m_System.ApplyDamage(enemy, 1f, 0.1f);
            Assert.That(TintOf(enemy), Is.EqualTo(Color.white));
            Tick(0.3f);
            Assert.That(TintOf(enemy), Is.EqualTo(s_Stun));

            TickTo(0.3f, 3f);
            Assert.That(TintOf(enemy), Is.EqualTo(s_DefinitionTint));
        }

        [Test]
        public void RespawnedEnemyHasNoStatus()
        {
            Enemy enemy = m_System.Spawn(m_StillDefinition, new Vector2(5f, 0f));
            m_System.ApplyBurn(enemy, 2f, 3f, 0f);
            m_System.ApplySlow(enemy, 0.3f, 3f, 0f);
            m_System.ApplyStun(enemy, 3f, 0f);
            m_System.Despawn(enemy);

            Enemy again = m_System.Spawn(m_StillDefinition, new Vector2(5f, 0f));
            Assert.That(again, Is.SameAs(enemy));
            Assert.That(again.IsBurning || again.IsSlowed || again.IsStunned, Is.False);
            Assert.That(again.MoveSpeedMultiplier, Is.EqualTo(1f));
            Assert.That(TintOf(again), Is.EqualTo(s_DefinitionTint));
        }

        [Test]
        public void StatusTickAllocatesNothingOnceWarm()
        {
            Enemy enemy = m_System.Spawn(m_ChaseDefinition, new Vector2(5f, 0f));
            m_System.ApplyBurn(enemy, 2f, 30f, 0f);
            m_System.ApplySlow(enemy, 0.3f, 30f, 0f);
            TickTo(0f, 1f);

            float runTime = 1f;
            Assert.That(() =>
            {
                runTime += 0.5f;
                Tick(runTime);
                m_System.ApplyBurn(enemy, 2f, 30f, runTime);
                m_System.ApplySlow(enemy, 0.3f, 30f, runTime);
            }, Is.Not.AllocatingGCMemory());
        }
    }
}
