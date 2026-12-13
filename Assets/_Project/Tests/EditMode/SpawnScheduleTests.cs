using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The stage spawn schedule: minute targets, breathers, thresholds, swarms, picks (TECHNICAL_DESIGN.md, Section 7.5).</summary>
    public sealed class SpawnScheduleTests
    {
        private static SpawnSchedule Default() => new SpawnSchedule(SpawnSettings.Default);

        [Test]
        public void TargetFollowsTheMinuteTable()
        {
            SpawnSchedule schedule = Default();

            Assert.That(schedule.TargetAlive(0f), Is.EqualTo(15));
            Assert.That(schedule.TargetAlive(59.9f), Is.EqualTo(15));
            Assert.That(schedule.TargetAlive(60f), Is.EqualTo(22));
            Assert.That(schedule.TargetAlive(14f * 60f), Is.EqualTo(100));
            Assert.That(schedule.TargetAlive(2000f), Is.EqualTo(100));
        }

        [Test]
        public void BreatherHalvesTheTargetAfterASwarmAndABreatherTime()
        {
            SpawnSettings settings = SpawnSettings.Default;
            settings.Breathers = new[] { 300f };
            var schedule = new SpawnSchedule(settings);

            Assert.That(schedule.TargetAlive(125f), Is.EqualTo(15)); // 29 × 0.5 rounded up, after the 2:00 ring
            Assert.That(schedule.InBreather(125f), Is.True);
            Assert.That(schedule.TargetAlive(133f), Is.EqualTo(29));
            Assert.That(schedule.TargetAlive(305f), Is.EqualTo(25)); // 50 × 0.5, after the 5:00 breather time
        }

        [Test]
        public void ExtraBreatherHalvesTheTarget()
        {
            SpawnSchedule schedule = Default();

            Assert.That(schedule.TargetAlive(305f), Is.EqualTo(50));
            Assert.That(schedule.TargetAlive(305f, 300f), Is.EqualTo(25));
            Assert.That(schedule.TargetAlive(313f, 300f), Is.EqualTo(50)); // 12 s later
        }

        [Test]
        public void DefaultHasNoClockBreathers()
        {
            Assert.That(SpawnSettings.Default.Breathers, Is.Empty);
        }

        [Test]
        public void BossEventsAreTakenOnceEach()
        {
            SpawnSettings settings = SpawnSettings.Default;
            settings.Bosses = new[] { new BossEvent { TimeSeconds = 300f }, new BossEvent { TimeSeconds = 600f } };
            var schedule = new SpawnSchedule(settings);
            int next = 0;

            Assert.That(schedule.TryTakeDueBoss(ref next, 299f, out _), Is.False);
            Assert.That(schedule.TryTakeDueBoss(ref next, 650f, out BossEvent first), Is.True);
            Assert.That(first.TimeSeconds, Is.EqualTo(300f));
            Assert.That(schedule.TryTakeDueBoss(ref next, 650f, out BossEvent second), Is.True);
            Assert.That(second.TimeSeconds, Is.EqualTo(600f));
            Assert.That(schedule.TryTakeDueBoss(ref next, 650f, out _), Is.False);
        }

        [Test]
        public void MultipliersFollowTheMinuteTables()
        {
            SpawnSchedule schedule = Default();

            AssertMultipliers(schedule, 0f, 1f, 1f);
            AssertMultipliers(schedule, 119f, 1.06f, 1f);
            AssertMultipliers(schedule, 299f, 1.33f, 1.09f);
            AssertMultipliers(schedule, 300f, 1.6f, 1.18f);
            AssertMultipliers(schedule, 600f, 2.44f, 1.39f);
            AssertMultipliers(schedule, 900f, 3.4f, 1.6f);
            AssertMultipliers(schedule, 2000f, 3.4f, 1.6f);
        }

        private static void AssertMultipliers(SpawnSchedule schedule, float time, float health, float damage)
        {
            schedule.Multipliers(time, out float h, out float d);
            Assert.That(h, Is.EqualTo(health).Within(1e-5f), $"health at {time}");
            Assert.That(d, Is.EqualTo(damage).Within(1e-5f), $"damage at {time}");
        }

        [Test]
        public void EventsFireOncePerCallAcrossASkip()
        {
            SpawnSchedule schedule = Default();
            int next = 0;

            Assert.That(schedule.TryTakeDueSwarm(ref next, 300f, out SwarmEvent first), Is.True);
            Assert.That(first.Kind, Is.EqualTo(SwarmKind.Ring));
            Assert.That(first.TimeSeconds, Is.EqualTo(120f));
            Assert.That(schedule.TryTakeDueSwarm(ref next, 300f, out SwarmEvent second), Is.True);
            Assert.That(second.Kind, Is.EqualTo(SwarmKind.Stampede));
            Assert.That(second.TimeSeconds, Is.EqualTo(240f));
            Assert.That(schedule.TryTakeDueSwarm(ref next, 300f, out _), Is.False);
            Assert.That(schedule.TryTakeDueSwarm(ref next, 300f, out _), Is.False);
        }

        [Test]
        public void PickRespectsTimeWindowsAndWeights()
        {
            var a = ScriptableObject.CreateInstance<EnemyDefinition>();
            var b = ScriptableObject.CreateInstance<EnemyDefinition>();
            try
            {
                SpawnSettings settings = SpawnSettings.Default;
                settings.Entries = new[]
                {
                    new SpawnEntry { Enemy = a, FromSeconds = 0f, ToSeconds = 60f, Weight = 1f },
                    new SpawnEntry { Enemy = b, FromSeconds = 30f, ToSeconds = float.PositiveInfinity, Weight = 3f },
                };
                var schedule = new SpawnSchedule(settings);
                var random = new System.Random(3);

                for (int i = 0; i < 20; i++)
                {
                    Assert.That(schedule.PickEnemy(10f, random), Is.SameAs(a));
                    Assert.That(schedule.PickEnemy(100f, random), Is.SameAs(b));
                }

                int bs = 0;
                for (int i = 0; i < 2000; i++)
                    if (schedule.PickEnemy(45f, random) == b)
                        bs++;
                Assert.That(bs / 2000f, Is.InRange(0.7f, 0.8f));
            }
            finally
            {
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
            }
        }
    }
}
