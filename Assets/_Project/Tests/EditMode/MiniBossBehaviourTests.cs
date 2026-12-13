using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The mini-boss: its slam, charge and meteor cycle (TECHNICAL_DESIGN.md, Section 7.4; phase 4c-1 design, Section 7.7).</summary>
    public sealed class MiniBossBehaviourTests
    {
        private const float k_Step = 0.05f;

        // With the player at the origin and the boss on screen from 0:00 (checks sit between the exact boundaries).
        private const float k_InSlamWindUp = 2.7f;
        private const float k_InChargeWindUp = 7.8f;
        private const float k_AfterDash = 9.3f;
        private const float k_InMeteorCast = 12.8f;

        private GameObject m_Root;
        private EnemySystem m_Enemies;
        private EnemyHazardSystem m_Hazards;
        private PlayerHealth m_Player;
        private MiniBossBehaviour m_MiniBoss;
        private EnemyDefinition m_Definition;
        private Vector2 m_PlayerPosition;
        private float m_Time;

        [SetUp]
        public void SetUp()
        {
            m_Root = new GameObject("Test Root");
            var prefab = new GameObject("Enemy Prefab").AddComponent<Enemy>();
            prefab.transform.SetParent(m_Root.transform, false);
            m_Enemies = new EnemySystem(prefab, m_Root.transform);
            var hazardPrefab = new GameObject("Hazard Prefab").AddComponent<EnemyHazard>();
            hazardPrefab.transform.SetParent(m_Root.transform, false);
            m_Hazards = new EnemyHazardSystem(hazardPrefab, m_Root.transform);
            m_Player = new GameObject("Player").AddComponent<PlayerHealth>();
            m_Player.transform.SetParent(m_Root.transform, false);
            m_MiniBoss = ScriptableObject.CreateInstance<MiniBossBehaviour>();
            m_Definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(m_Definition);
            serialized.FindProperty("m_MaxHealth").floatValue = 2000f;
            serialized.FindProperty("m_MoveSpeed").floatValue = 1.8f;
            serialized.FindProperty("m_StunResistance").floatValue = 0f;
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_MiniBoss;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            m_PlayerPosition = Vector2.zero;
            m_Time = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Definition);
            Object.DestroyImmediate(m_MiniBoss);
        }

        private Enemy Spawn(float x = 5f, float y = 0f) => m_Enemies.Spawn(m_Definition, new Vector2(x, y), 1f, 1.2f);

        // Ticks until the run time reaches the given value (exclusive).
        private void TickUntil(float time)
        {
            while (m_Time < time - 1e-4f)
            {
                m_Enemies.Tick(new EnemyTickContext(m_PlayerPosition, m_Enemies.ActiveEnemies, m_Player, m_Time, null,
                    new Rect(-10f, -5f, 20f, 10f), null, m_Hazards), k_Step);
                m_Time += k_Step;
            }
        }

        [Test]
        public void CyclesSlamChargeMeteorsInOrder()
        {
            Enemy boss = Spawn();
            var expected = new (float time, MiniBossPhase phase)[]
            {
                (2.4f, MiniBossPhase.Approach), (k_InSlamWindUp, MiniBossPhase.SlamWindUp), (3.4f, MiniBossPhase.SlamWindUp),
                (4.1f, MiniBossPhase.SlamRecover), (5f, MiniBossPhase.SlamRecover), (5.3f, MiniBossPhase.Approach),
                (7.5f, MiniBossPhase.Approach), (k_InChargeWindUp, MiniBossPhase.ChargeWindUp), (8.4f, MiniBossPhase.ChargeWindUp),
                (8.7f, MiniBossPhase.ChargeDash), (k_AfterDash, MiniBossPhase.ChargeRecover), (9.9f, MiniBossPhase.ChargeRecover),
                (10.3f, MiniBossPhase.Approach), (12.4f, MiniBossPhase.Approach), (k_InMeteorCast, MiniBossPhase.MeteorCast),
                (13.7f, MiniBossPhase.MeteorCast), (14.1f, MiniBossPhase.MeteorRecover), (14.5f, MiniBossPhase.MeteorRecover),
                (15f, MiniBossPhase.Approach), (17.5f, MiniBossPhase.SlamWindUp),
            };

            foreach ((float time, MiniBossPhase phase) in expected)
            {
                TickUntil(time);
                Assert.That(m_MiniBoss.Phase(boss), Is.EqualTo(phase), $"at {time}");
            }
        }

        [Test]
        public void NoAttackStartsOffScreen()
        {
            Enemy boss = Spawn(0f, 5.5f);
            for (float time = 1f; time <= 10f; time += 1f)
            {
                boss.Position = new Vector2(0f, 5.5f); // held outside the view, close to the player
                TickUntil(time - 0.5f);
                boss.Position = new Vector2(0f, 5.5f);
                TickUntil(time);
                Assert.That(m_MiniBoss.Phase(boss), Is.EqualTo(MiniBossPhase.Approach), $"at {time}");
            }

            Assert.That(m_Hazards.ActiveCount, Is.Zero);
        }

        [Test]
        public void SlamPlacesAStrikeAtItsPosition()
        {
            Enemy boss = Spawn();
            TickUntil(k_InSlamWindUp);

            Assert.That(m_Hazards.ActiveCount, Is.EqualTo(1));
            EnemyHazard slam = m_Hazards.ActiveHazards[0];
            Assert.That(slam.Kind, Is.EqualTo(EnemyHazardKind.Strike));
            Assert.That(slam.Centre, Is.EqualTo(boss.Position));
            Assert.That(slam.Radius, Is.EqualTo(4f));
            Assert.That(slam.Damage, Is.EqualTo(18f).Within(1e-4f)); // 15 × the minute's 1.2
        }

        [Test]
        public void ChargeLocksItsDirectionAndCovers8Units()
        {
            Enemy boss = Spawn();
            TickUntil(k_InChargeWindUp);
            Vector2 start = boss.Position;
            Assert.That(boss.IsTelegraphing, Is.True);
            m_PlayerPosition = new Vector2(0f, 4f);

            TickUntil(k_AfterDash);
            Assert.That(boss.IsTelegraphing, Is.False);
            Assert.That(boss.Position.y, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(start.x - boss.Position.x, Is.EqualTo(8f).Within(1e-3f));
        }

        [Test]
        public void MeteorsFallOneByOneAroundAndOnThePlayer()
        {
            Spawn();
            TickUntil(12.4f);
            m_Hazards.DespawnAll(); // the slam, which this test never ticks away
            TickUntil(12.8f);
            Assert.That(m_Hazards.ActiveCount, Is.InRange(1, 4)); // spread over the cast, not all at once

            TickUntil(14.1f);
            Assert.That(m_Hazards.ActiveCount, Is.EqualTo(12));
            int onThePlayer = 0;
            foreach (EnemyHazard meteor in m_Hazards.ActiveHazards)
            {
                Assert.That(meteor.Kind, Is.EqualTo(EnemyHazardKind.Meteor));
                Assert.That(meteor.Radius, Is.EqualTo(1.1f));
                Assert.That(meteor.Damage, Is.EqualTo(12f).Within(1e-4f)); // 10 × 1.2
                Assert.That((meteor.Centre - m_PlayerPosition).magnitude, Is.LessThanOrEqualTo(6f));
                if (meteor.Centre == m_PlayerPosition)
                    onThePlayer++;
            }

            Assert.That(onThePlayer, Is.EqualTo(4));
        }

        [Test]
        public void ScatteredMeteorsLeaveRoomBetweenThem()
        {
            Spawn();
            TickUntil(12.4f);
            m_Hazards.DespawnAll();
            TickUntil(14.1f);

            var hazards = m_Hazards.ActiveHazards;
            for (int i = 0; i < hazards.Count; i++)
                for (int j = i + 1; j < hazards.Count; j++)
                    if (hazards[i].Centre != m_PlayerPosition && hazards[j].Centre != m_PlayerPosition)
                        Assert.That(Vector2.Distance(hazards[i].Centre, hazards[j].Centre), Is.GreaterThan(2.2f));
        }

        [Test]
        public void MeteorsFollowARunningPlayer()
        {
            Spawn();
            TickUntil(12.4f);
            m_Hazards.DespawnAll();
            TickUntil(13.3f);
            m_PlayerPosition = new Vector2(0f, 4f);
            TickUntil(14.1f);

            bool aimedAtTheNewPosition = false;
            foreach (EnemyHazard meteor in m_Hazards.ActiveHazards)
                aimedAtTheNewPosition |= meteor.Centre == m_PlayerPosition;
            Assert.That(aimedAtTheNewPosition, Is.True);
        }

        [TestCase(k_InSlamWindUp, 5f)]
        [TestCase(k_InChargeWindUp, 8.4f)]
        [TestCase(k_AfterDash, 9.9f)]
        [TestCase(k_InMeteorCast, 14.5f)]
        public void StandsStillDuringWindUpsAndRecoveries(float from, float to)
        {
            Enemy boss = Spawn();
            TickUntil(from);
            Vector2 position = boss.Position;
            m_PlayerPosition = new Vector2(-9f, 4f);

            TickUntil(to);
            Assert.That(boss.Position, Is.EqualTo(position));
        }

        [Test]
        public void ApproachStopsAtTheStoppingDistance()
        {
            Enemy boss = Spawn(3f);
            TickUntil(2.4f);

            Assert.That(boss.Position.x, Is.EqualTo(m_MiniBoss.StoppingDistance).Within(1e-3f));
        }

        [Test]
        public void StunDoesNotStopIt()
        {
            Enemy boss = Spawn();
            TickUntil(k_InSlamWindUp);
            m_Enemies.ApplyStun(boss, 5f, m_Time);

            TickUntil(4.1f);
            Assert.That(m_MiniBoss.Phase(boss), Is.EqualTo(MiniBossPhase.SlamRecover));
        }

        [Test]
        public void SlowedChargeCoversTheSameDistance()
        {
            Enemy boss = Spawn();
            TickUntil(k_InChargeWindUp);
            Vector2 start = boss.Position;
            m_Enemies.ApplySlow(boss, 0.5f, 10f, m_Time);

            TickUntil(k_AfterDash);
            Assert.That(m_MiniBoss.Phase(boss), Is.EqualTo(MiniBossPhase.ChargeDash));
            TickUntil(10f);
            Assert.That(start.x - boss.Position.x, Is.EqualTo(8f).Within(1e-3f));
        }
    }
}
