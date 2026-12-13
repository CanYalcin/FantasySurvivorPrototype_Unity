using System.Collections.Generic;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// The modular boss behaviour (TECHNICAL_DESIGN.md, Section 7.4): the mini-boss's slam, charge and meteor cycle, then the
    /// shared rules for choosing attacks, resting and low health.
    /// </summary>
    public sealed class BossBehaviourTests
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
        private BossBehaviour m_Boss;
        private BossAttack m_Slam;
        private BossAttack m_Charge;
        private BossAttack m_Meteors;
        private readonly List<Object> m_Created = new List<Object>();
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
            m_Slam = Create<StrikeAttack>(("m_RecoverSeconds", 1.2f), ("m_Centres", new[] { Vector2.zero }), ("m_Radius", 4f), ("m_DelaySeconds", 1.4f), ("m_Damage", 15f));
            m_Charge = Create<ChargeAttack>(("m_RecoverSeconds", 1f));
            m_Meteors = Create<MeteorAttack>(("m_RecoverSeconds", 0.8f));
            m_Boss = Create<BossBehaviour>(("m_Attacks", new Object[] { m_Slam, m_Charge, m_Meteors }), ("m_StoppingDistance", 1.2f), ("m_GapSeconds", 2.5f));
            m_Definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var serialized = new SerializedObject(m_Definition);
            serialized.FindProperty("m_MaxHealth").floatValue = 2000f;
            serialized.FindProperty("m_MoveSpeed").floatValue = 1.8f;
            serialized.FindProperty("m_StunResistance").floatValue = 0f;
            serialized.FindProperty("m_Behaviour").objectReferenceValue = m_Boss;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            m_PlayerPosition = Vector2.zero;
            m_Time = 0f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Root);
            Object.DestroyImmediate(m_Definition);
            foreach (Object created in m_Created)
                Object.DestroyImmediate(created);
            m_Created.Clear();
        }

        private T Create<T>(params (string name, object value)[] fields) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            m_Created.Add(asset);
            TestAttack.Set(asset, fields);
            return asset;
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
            var expected = new (float time, BossPhase phase, BossAttack attack)[]
            {
                (2.4f, BossPhase.Approach, null), (k_InSlamWindUp, BossPhase.Attack, m_Slam), (3.4f, BossPhase.Attack, m_Slam),
                (4.1f, BossPhase.Recover, m_Slam), (5f, BossPhase.Recover, m_Slam), (5.3f, BossPhase.Approach, null),
                (7.5f, BossPhase.Approach, null), (k_InChargeWindUp, BossPhase.Attack, m_Charge), (8.4f, BossPhase.Attack, m_Charge),
                (8.7f, BossPhase.Attack, m_Charge), (k_AfterDash, BossPhase.Recover, m_Charge), (9.9f, BossPhase.Recover, m_Charge),
                (10.3f, BossPhase.Approach, null), (12.4f, BossPhase.Approach, null), (k_InMeteorCast, BossPhase.Attack, m_Meteors),
                (13.7f, BossPhase.Attack, m_Meteors), (14.1f, BossPhase.Recover, m_Meteors), (14.5f, BossPhase.Recover, m_Meteors),
                (15f, BossPhase.Approach, null), (17.5f, BossPhase.Attack, m_Slam),
            };

            foreach ((float time, BossPhase phase, BossAttack attack) in expected)
            {
                TickUntil(time);
                Assert.That(m_Boss.Phase(boss), Is.EqualTo(phase), $"at {time}");
                Assert.That(m_Boss.CurrentAttack(boss), Is.EqualTo(attack), $"at {time}");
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
                Assert.That(m_Boss.Phase(boss), Is.EqualTo(BossPhase.Approach), $"at {time}");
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

            Assert.That(boss.Position.x, Is.EqualTo(m_Boss.StoppingDistance).Within(1e-3f));
        }

        [Test]
        public void StunDoesNotStopIt()
        {
            Enemy boss = Spawn();
            TickUntil(k_InSlamWindUp);
            m_Enemies.ApplyStun(boss, 5f, m_Time);

            TickUntil(4.1f);
            Assert.That(m_Boss.Phase(boss), Is.EqualTo(BossPhase.Recover));
        }

        [Test]
        public void SlowedChargeCoversTheSameDistance()
        {
            Enemy boss = Spawn();
            TickUntil(k_InChargeWindUp);
            Vector2 start = boss.Position;
            m_Enemies.ApplySlow(boss, 0.5f, 10f, m_Time);

            TickUntil(k_AfterDash);
            Assert.That(m_Boss.Phase(boss), Is.EqualTo(BossPhase.Attack));
            TickUntil(10f);
            Assert.That(start.x - boss.Position.x, Is.EqualTo(8f).Within(1e-3f));
        }

        // Replaces the mini-boss's attacks; a gap of 1.6 s, 1.1 s at half health, and each attack and recovery take 0.5 s.
        private void UseTestAttacks(BossAttackOrder order, int attacksPerRest, params BossAttack[] attacks)
        {
            m_Created.AddRange(attacks);
            TestAttack.Set(m_Boss, ("m_Attacks", (Object[])attacks), ("m_Order", (int)order), ("m_GapSeconds", 1.6f),
                ("m_AttacksPerRest", attacksPerRest), ("m_RestSeconds", 2f), ("m_LowHealthFraction", 0.5f), ("m_LowHealthGapSeconds", 1.1f));
        }

        // Runs until the given number of attacks began, calling back at each begin.
        private void RunAttacks(Enemy boss, int count, System.Action<BossAttack, float> onBegin)
        {
            BossPhase last = m_Boss.Phase(boss);
            for (int ticks = 0; count > 0; ticks++)
            {
                Assert.That(ticks, Is.LessThan(20000), "the boss stopped attacking");
                TickUntil(m_Time + k_Step);
                BossPhase phase = m_Boss.Phase(boss);
                if (phase == BossPhase.Attack && last != BossPhase.Attack)
                {
                    count--;
                    onBegin(m_Boss.CurrentAttack(boss), m_Time);
                }

                last = phase;
            }
        }

        [Test]
        public void ShuffledOrderNeverRepeatsAndUsesEveryAttack()
        {
            UseTestAttacks(BossAttackOrder.Shuffled, 0, TestAttack.Create(), TestAttack.Create(), TestAttack.Create(), TestAttack.Create());
            BossAttack last = null;
            var used = new HashSet<BossAttack>();

            RunAttacks(Spawn(), 60, (attack, _) =>
            {
                Assert.That(attack, Is.Not.SameAs(last));
                last = attack;
                used.Add(attack);
            });
            Assert.That(used.Count, Is.EqualTo(4));
        }

        [Test]
        public void NotAfterIsRespected()
        {
            BossAttack first = TestAttack.Create();
            BossAttack second = TestAttack.Create();
            TestAttack.Set(second, ("m_NotAfter", first));
            UseTestAttacks(BossAttackOrder.Shuffled, 0, first, second, TestAttack.Create());
            BossAttack last = null;

            RunAttacks(Spawn(), 60, (attack, _) =>
            {
                Assert.That(attack == second && last == first, Is.False);
                last = attack;
            });
        }

        [TestCase(1f)]
        [TestCase(0.4f)]
        public void RestsAfterFiveAttacks(float health)
        {
            UseTestAttacks(BossAttackOrder.Shuffled, 5, TestAttack.Create(), TestAttack.Create(), TestAttack.Create());
            Enemy boss = Spawn();
            m_Enemies.ApplyDamage(boss, 2000f * (1f - health), 0f);
            float gap = health > 0.5f ? 1.6f : 1.1f;
            var begins = new List<float>();

            RunAttacks(boss, 11, (_, time) => begins.Add(time));
            for (int i = 1; i < begins.Count; i++)
            {
                // Attack 0.5 + recovery 0.5 + gap, and the 2 s rest after the fifth and the tenth.
                float expected = 1f + gap + (i % 5 == 0 ? 2f : 0f);
                Assert.That(begins[i] - begins[i - 1], Is.EqualTo(expected).Within(0.21f), $"before attack {i + 1}");
            }
        }

        [Test]
        public void StandsStillWhileResting()
        {
            UseTestAttacks(BossAttackOrder.Fixed, 1, TestAttack.Create());
            Enemy boss = Spawn();
            while (m_Boss.Phase(boss) != BossPhase.Rest)
                TickUntil(m_Time + k_Step);

            Vector2 position = boss.Position;
            m_PlayerPosition = new Vector2(-9f, 4f);
            TickUntil(m_Time + 1.8f);
            Assert.That(m_Boss.Phase(boss), Is.EqualTo(BossPhase.Rest));
            Assert.That(boss.Position, Is.EqualTo(position));
        }

        [Test]
        public void RefusedAttackIsReplaced()
        {
            BossAttack refusing = TestAttack.Create(refuses: true);
            UseTestAttacks(BossAttackOrder.Fixed, 0, refusing, TestAttack.Create(), TestAttack.Create());

            RunAttacks(Spawn(), 6, (attack, _) => Assert.That(attack, Is.Not.SameAs(refusing)));
        }

        [Test]
        public void OffScreenOnlyAllowedAttacksStart()
        {
            BossAttack anywhere = TestAttack.Create(mayStartOffScreen: true);
            UseTestAttacks(BossAttackOrder.Shuffled, 0, TestAttack.Create(), anywhere, TestAttack.Create());
            m_PlayerPosition = new Vector2(0f, 30f); // the boss follows the player, always outside the view
            Enemy boss = Spawn(0f, 28f);

            RunAttacks(boss, 5, (attack, _) => Assert.That(attack, Is.SameAs(anywhere))); // and may repeat
        }
    }
}
