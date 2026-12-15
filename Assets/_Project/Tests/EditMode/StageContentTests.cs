using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>The prototype stage's enemy mix and swarm assignment (phase 4b design, Section 2).</summary>
    public sealed class StageContentTests
    {
        [Test]
        public void Stage1IsGentlerInTheFirstMinutes()
        {
            var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>("Assets/_Project/Content/Stages/Stage01.asset");

            Assert.That(stage.Spawning.HealthPerMinute, Is.EqualTo(SpawnSettings.Default.HealthPerMinute));
            // Up to 8:00 its enemies hit less hard than the defaults (the user's test of 5d); from then on the same.
            Assert.That(stage.Spawning.DamagePerMinute.Take(8), Is.EqualTo(new[] { 0.7f, 0.7f, 0.75f, 0.8f, 0.9f, 1f, 1.1f, 1.2f }));
            Assert.That(stage.Spawning.DamagePerMinute.Skip(8), Is.EqualTo(SpawnSettings.Default.DamagePerMinute.Skip(8)));
        }

        [Test]
        public void StageScheduleUsesTheEnemyMix()
        {
            var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>("Assets/_Project/Content/Stages/Stage01.asset");
            SpawnSettings spawning = stage.Spawning;

            AssertEntry(spawning, "chaser", 1f, 6f);
            AssertEntry(spawning, "ranged", 90f, 1f, 0.2f);
            AssertEntry(spawning, "charger", 180f, 1.5f, 0.06f);
            AssertEntry(spawning, "heavy", 300f, 1f);
            AssertEntry(spawning, "exploder", 360f, 0.5f, 0.03f);
            Assert.That(spawning.Entries.Length, Is.EqualTo(5));
            Assert.That(spawning.Entries.Single(e => e.NotDuringBosses).Enemy.Id, Is.EqualTo("exploder"));

            EnemyDefinition exploder = spawning.Entries.Single(e => e.NotDuringBosses).Enemy;
            Assert.That(exploder.MaxHealth, Is.EqualTo(15f));
            Assert.That(exploder.MoveSpeed, Is.EqualTo(3.4f));
            Assert.That(exploder.ContactDamage, Is.Zero);
            Assert.That(exploder.XpReward, Is.EqualTo(2));
            Assert.That(exploder.Behaviour, Is.InstanceOf<ExploderBehaviour>());

            SwarmEvent[] stampedes = spawning.Swarms.Where(s => s.Kind == SwarmKind.Stampede).ToArray();
            Assert.That(stampedes.Length, Is.EqualTo(3));
            Assert.That(stampedes.All(s => s.Enemy.Id == "runner" && s.Count == 30), Is.True);

            SwarmEvent[] rings = spawning.Swarms.Where(s => s.Kind == SwarmKind.Ring).ToArray();
            Assert.That(rings.Select(s => s.Enemy.Id), Is.EqualTo(new[] { "chaser", "heavy", "heavy" }));
            Assert.That(rings.Select(s => s.Count), Is.EqualTo(new[] { 24, 14, 16 }));

            EnemyDefinition runner = stampedes[0].Enemy;
            Assert.That(runner.MaxHealth, Is.EqualTo(5f));
            Assert.That(runner.MoveSpeed, Is.EqualTo(7f)); // as fast as the player with every Swiftness level
            Assert.That(runner.ContactDamage, Is.EqualTo(1f));

            EnemyDefinition heavy = rings[1].Enemy;
            Assert.That(heavy.MaxHealth, Is.EqualTo(60f));
            Assert.That(heavy.MoveSpeed, Is.EqualTo(1.6f));
            Assert.That(heavy.ContactDamage, Is.EqualTo(4f));
            Assert.That(heavy.CollisionRadius, Is.EqualTo(0.65f));
        }

        // A moment for the player's finger to get from the Play button to the joystick (user's test of 5a).
        [TestCase("Stage01")]
        [TestCase("Stage02")]
        public void NoEnemyArrivesInTheFirstSecond(string name)
        {
            var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>($"Assets/_Project/Content/Stages/{name}.asset");

            Assert.That(stage.Spawning.Entries.Min(e => e.FromSeconds), Is.EqualTo(1f));
            Assert.That(stage.Spawning.Swarms.Min(s => s.TimeSeconds), Is.GreaterThan(1f));
        }

        [TestCase("Stage01", 100, false)]
        [TestCase("Stage02", 300, true)]
        public void RewardAndDifficulty(string name, int reward, bool hard)
        {
            var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>($"Assets/_Project/Content/Stages/{name}.asset");

            Assert.That(stage.VictoryReward, Is.EqualTo(reward));
            Assert.That(stage.IsHard, Is.EqualTo(hard));
        }

        // Stage 2 is the default schedule with stronger enemies; only the two factors are tuned (phase 5d).
        [Test]
        public void TheHardStageIsTheDefaultScheduleWithStrongerEnemies()
        {
            SpawnSettings normal = AssetDatabase.LoadAssetAtPath<StageDefinition>("Assets/_Project/Content/Stages/Stage01.asset").Spawning;
            SpawnSettings hard = AssetDatabase.LoadAssetAtPath<StageDefinition>("Assets/_Project/Content/Stages/Stage02.asset").Spawning;

            Assert.That(hard.HealthPerMinute, Is.EqualTo(SpawnSettings.Default.HealthPerMinute.Select(v => v * 2.75f)).Within(0.001f));
            Assert.That(hard.DamagePerMinute, Is.EqualTo(SpawnSettings.Default.DamagePerMinute.Select(v => v * 3f)).Within(0.001f));
            Assert.That(hard.CrowdDamagePerMinute, Is.EqualTo(normal.CrowdDamagePerMinute));
            Assert.That(hard.TargetAlivePerMinute, Is.EqualTo(normal.TargetAlivePerMinute));
            Assert.That(hard.Entries, Is.EqualTo(normal.Entries));
            Assert.That(hard.Swarms, Is.EqualTo(normal.Swarms));
            Assert.That(hard.Bosses.Select(b => (b.TimeSeconds, b.Enemy)), Is.EqualTo(normal.Bosses.Select(b => (b.TimeSeconds, b.Enemy))));
        }

        // With one drop per 30 s at most, the doubled chance gives about the same rate in every minute (phase 5c).
        [TestCase("Chaser", 0.01f)]
        [TestCase("Charger", 0.01f)]
        [TestCase("Ranged", 0.01f)]
        [TestCase("Exploder", 0.01f)]
        [TestCase("Heavy", 0.02f)]
        [TestCase("Runner", 0.005f)]
        public void OrdinaryHealthDropChances(string name, float chance)
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"Assets/_Project/Content/Enemies/{name}.asset").HealthDropChance, Is.EqualTo(chance));
            Assert.That(AssetDatabase.LoadAssetAtPath<EconomyConfig>("Assets/_Project/Content/EconomyConfig.asset").HealthPickupInterval, Is.EqualTo(30f));
        }

        [Test]
        public void Stage01HasTheBossSchedule()
        {
            var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>("Assets/_Project/Content/Stages/Stage01.asset");

            Assert.That(stage.Spawning.Bosses.Select(b => b.TimeSeconds), Is.EqualTo(new[] { 300f, 600f, stage.BossTime }));
            Assert.That(stage.Spawning.Bosses.Select(b => b.Enemy.Id), Is.EqualTo(new[] { "miniboss", "miniboss", "stageboss" }));
            Assert.That(stage.Spawning.Breathers, Is.Empty); // a boss kill starts the breather instead
            Assert.That(stage.Spawning.RelocationDistance, Is.EqualTo(22f));
        }

        [Test]
        public void SecondMiniBossHasTwoEliteHeavies()
        {
            var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>("Assets/_Project/Content/Stages/Stage01.asset");

            Assert.That(stage.Spawning.Bosses[0].Escorts, Is.Empty);
            Escort escort = stage.Spawning.Bosses[1].Escorts.Single();
            Assert.That(escort.Enemy.Id, Is.EqualTo("heavy"));
            Assert.That(escort.Count, Is.EqualTo(2));
        }

        [Test]
        public void StageBossDefinition()
        {
            var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>("Assets/_Project/Content/Stages/Stage01.asset");
            BossEvent arrival = stage.Spawning.Bosses[2];
            Assert.That(arrival.Escorts.Select(e => (e.Enemy.Id, e.Count)), Is.EqualTo(new[] { ("heavy", 4), ("charger", 2) }));

            EnemyDefinition boss = arrival.Enemy;
            Assert.That(boss.Role, Is.EqualTo(EnemyRole.StageBoss));
            Assert.That(boss.StunResistance, Is.Zero);
            Assert.That(boss.SlowResistance, Is.EqualTo(0.5f));
            Assert.That((boss.GoldChance, boss.GoldAmount), Is.EqualTo((1f, 200)));
            Assert.That(boss.Prefab.GetComponentInChildren<BossHealthBar>(true), Is.Not.Null);

            var behaviour = (BossBehaviour)boss.Behaviour;
            Assert.That(behaviour.Attacks.Select(a => a.name), Is.EqualTo(new[] { "Teleport", "FourStrikes", "FlameWave", "Lava" }));
            Assert.That(behaviour.Order, Is.EqualTo(BossAttackOrder.Shuffled));
            Assert.That((behaviour.AttacksPerRest, behaviour.RestSeconds), Is.EqualTo((5, 2f)));
            BossAttack teleport = behaviour.Attacks[0];
            BossAttack lava = behaviour.Attacks[3];
            Assert.That(behaviour.Attacks.Where(a => a.MayStartOffScreen), Is.EqualTo(new[] { teleport }));
            Assert.That(teleport.NotAfter, Is.SameAs(lava));
            Assert.That(lava.NotAfter, Is.SameAs(teleport));
        }

        [TestCase("Stage01")]
        [TestCase("Stage02")]
        public void StageBossFightHasNoRangedEnemiesOrExploders(string name)
        {
            StageBossSettings fight = AssetDatabase.LoadAssetAtPath<StageDefinition>($"Assets/_Project/Content/Stages/{name}.asset").StageBoss;

            Assert.That(fight.Entries.Select(e => e.Enemy.Id), Is.EqualTo(new[] { "chaser", "charger" }));
            Assert.That(fight.Waves.Select(w => (w.Enemy.Id, w.Count)), Is.EqualTo(new[] { ("chaser", 24), ("runner", 24) }));
            Assert.That(fight.BurnAlways.Select(e => e.Id), Is.EqualTo(new[] { "ranged", "exploder" }));
            Assert.That((fight.RingRadius, fight.ShrinkAtHealth, fight.ShrunkRingRadius, fight.ShrinkSeconds), Is.EqualTo((20f, 0.5f, 14f, 4f)));
            Assert.That((fight.KeepNearest, fight.TargetAlive), Is.EqualTo((25, 25)));
            Assert.That(fight.WaveIntervalSeconds, Is.EqualTo(20f));
        }

        [Test]
        public void MiniBossDefinition()
        {
            var boss = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Content/Enemies/MiniBoss.asset");

            Assert.That(boss.Role, Is.EqualTo(EnemyRole.MiniBoss));
            Assert.That(boss.StunResistance, Is.Zero);
            Assert.That(boss.SlowResistance, Is.EqualTo(0.5f));
            Assert.That(boss.XpReward, Is.Zero);
            Assert.That(boss.GivesLevel, Is.True);
            Assert.That(boss.GoldChance, Is.EqualTo(1f));
            Assert.That(boss.GoldAmount, Is.EqualTo(100));
            Assert.That(boss.HealthDropChance, Is.EqualTo(1f));
            var behaviour = (BossBehaviour)boss.Behaviour;
            Assert.That(behaviour.Attacks.Select(a => a.name), Is.EqualTo(new[] { "Slam", "Charge", "Meteors" }));
            Assert.That(behaviour.Order, Is.EqualTo(BossAttackOrder.Fixed));
            Assert.That(behaviour.AttacksPerRest, Is.Zero);
            Assert.That(boss.Prefab, Is.Not.Null);
            Assert.That(PrefabUtility.GetPrefabAssetType(boss.Prefab), Is.EqualTo(PrefabAssetType.Variant));
            Assert.That(boss.Prefab.GetComponentInChildren<BossHealthBar>(true), Is.Not.Null);
        }

        private static void AssertEntry(SpawnSettings spawning, string id, float from, float weight, float maxShare = 0f)
        {
            SpawnEntry entry = spawning.Entries.Single(e => e.Enemy != null && e.Enemy.Id == id);
            Assert.That(entry.FromSeconds, Is.EqualTo(from), id);
            Assert.That(entry.Weight, Is.EqualTo(weight), id);
            Assert.That(entry.MaxShare, Is.EqualTo(maxShare), id);
            Assert.That(float.IsPositiveInfinity(entry.ToSeconds), Is.True, id);
        }
    }
}
