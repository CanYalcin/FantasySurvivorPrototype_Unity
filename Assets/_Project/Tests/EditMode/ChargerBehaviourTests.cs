using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The charger: approach, warning, locked dash, recovery and cooldown (TECHNICAL_DESIGN.md, Section 7.4).</summary>
    public sealed class ChargerBehaviourTests
    {
        private const float k_Step = 0.05f;
        private static readonly Rect s_View = new Rect(-10f, -5f, 20f, 10f);

        private GameObject m_Root;
        private EnemySystem m_Enemies;
        private PlayerHealth m_Player;
        private ChargerBehaviour m_Charger;
        private EnemyDefinition m_Definition;
        private Vector2 m_PlayerPosition;
        private Rect m_View;
        private float m_Time;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var prefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(prefab, m_Root.transform);
            m_Player = new GameObject("Player").AddComponent<PlayerHealth>();
            m_Player.transform.SetParent(m_Root.transform, false);
            m_Charger = ScriptableObject.CreateInstance<ChargerBehaviour>();
            m_Definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(m_Definition);
            serialized.FindProperty("m_MaxHealth").floatValue = 25f;
            serialized.FindProperty("m_MoveSpeed").floatValue = 2f;
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_Charger;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            m_PlayerPosition = Vector2.zero;
            m_View = s_View;
            m_Time = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Definition);
            Object.DestroyImmediate(m_Charger);
        }

        private void Tick()
        {
            m_Enemies.Tick(new EnemyTickContext(m_PlayerPosition, m_Enemies.ActiveEnemies, m_Player, m_Time, null, m_View), k_Step);
            m_Time += k_Step;
        }

        // Ticks until the run time reaches the given value (exclusive).
        private void TickUntil(float time)
        {
            while (m_Time < time - 1e-4f)
                Tick();
        }

        private ChargerPhase PhaseOf(Enemy enemy) => m_Charger.Phase(enemy);

        [Test]
        public void PhasesFollowTheirTimings()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(5f, 0f));

            Tick();
            Assert.That(PhaseOf(enemy), Is.EqualTo(ChargerPhase.WindUp));
            TickUntil(0.55f);
            Assert.That(PhaseOf(enemy), Is.EqualTo(ChargerPhase.WindUp));
            TickUntil(0.7f);
            Assert.That(PhaseOf(enemy), Is.EqualTo(ChargerPhase.Dash));
            TickUntil(1.15f);
            Assert.That(PhaseOf(enemy), Is.EqualTo(ChargerPhase.Recover));
            TickUntil(1.95f);
            Assert.That(PhaseOf(enemy), Is.EqualTo(ChargerPhase.Approach));

            enemy.Position = new Vector2(5f, 0f);
            TickUntil(4.8f);
            Assert.That(PhaseOf(enemy), Is.EqualTo(ChargerPhase.Approach), "cooldown of 3 s after the recovery");
            TickUntil(5f);
            Assert.That(PhaseOf(enemy), Is.EqualTo(ChargerPhase.WindUp));
        }

        [Test]
        public void DashDirectionIsLockedAtWindUp()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(5f, 0f));
            Tick();
            m_PlayerPosition = new Vector2(0f, 4f);
            TickUntil(1.2f);

            Assert.That(enemy.Position.y, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(enemy.Position.x, Is.LessThan(0f));
        }

        [Test]
        public void DashCoversAboutFiveUnits()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(5f, 0f));
            Tick();
            TickUntil(1.2f);

            Assert.That(5f - enemy.Position.x, Is.EqualTo(5.4f).Within(0.05f));
        }

        [Test]
        public void WindUpStartsOnlyOnScreen()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(0f, 5.5f)); // within 6, above the view

            Tick();
            Assert.That(PhaseOf(enemy), Is.EqualTo(ChargerPhase.Approach));
            Assert.That(enemy.IsTelegraphing, Is.False);
        }

        [Test]
        public void WindUpContinuesOffScreen()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(5f, 0f));
            Tick();
            m_View = new Rect(30f, 30f, 20f, 10f); // the player walked away
            TickUntil(0.7f);

            Assert.That(PhaseOf(enemy), Is.EqualTo(ChargerPhase.Dash));
        }

        [Test]
        public void WarningShowsOnlyDuringWindUp()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(5f, 0f));
            Assert.That(enemy.IsTelegraphing, Is.False);

            Tick();
            Assert.That(enemy.IsTelegraphing, Is.True);
            TickUntil(0.7f);
            Assert.That(enemy.IsTelegraphing, Is.False);
        }

        [Test]
        public void StunDuringWindUpHidesTheWarningAndKeepsTheDirection()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(5f, 0f));
            Tick();
            TickUntil(0.3f);
            m_Enemies.ApplyStun(enemy, 0.5f, m_Time);
            Tick();
            Assert.That(enemy.IsTelegraphing, Is.False);

            m_PlayerPosition = new Vector2(0f, 4f);
            TickUntil(0.85f); // stunned until 0.8
            Assert.That(PhaseOf(enemy), Is.EqualTo(ChargerPhase.WindUp), "the stun paused the wind-up");
            Assert.That(enemy.IsTelegraphing, Is.True);

            TickUntil(2f);
            Assert.That(enemy.Position.y, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(enemy.Position.x, Is.LessThan(1f));
        }

        [Test]
        public void RespawnedChargerStartsCleanWithoutWarning()
        {
            Enemy enemy = m_Enemies.Spawn(m_Definition, new Vector2(5f, 0f));
            Tick();
            m_Enemies.Despawn(enemy);

            Enemy again = m_Enemies.Spawn(m_Definition, new Vector2(20f, 0f));
            Assert.That(again, Is.SameAs(enemy));
            Assert.That(again.IsTelegraphing, Is.False);
            Assert.That(PhaseOf(again), Is.EqualTo(ChargerPhase.Approach));
        }
    }
}
