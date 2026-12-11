using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>The prototype stage's enemy mix and swarm assignment (phase 4b design, Section 2).</summary>
    public sealed class StageContentTests
    {
        [Test]
        public void StageStrengthTablesMatchTheDefaults()
        {
            var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>("Assets/_Project/Content/Stages/Stage01.asset");

            Assert.That(stage.Spawning.HealthPerMinute, Is.EqualTo(SpawnSettings.Default.HealthPerMinute));
            Assert.That(stage.Spawning.DamagePerMinute, Is.EqualTo(SpawnSettings.Default.DamagePerMinute));
        }

        [Test]
        public void StageScheduleUsesTheEnemyMix()
        {
            var stage = AssetDatabase.LoadAssetAtPath<StageDefinition>("Assets/_Project/Content/Stages/Stage01.asset");
            SpawnSettings spawning = stage.Spawning;

            AssertEntry(spawning, "chaser", 0f, 6f);
            AssertEntry(spawning, "ranged", 90f, 2f);
            AssertEntry(spawning, "charger", 180f, 1.5f);
            AssertEntry(spawning, "heavy", 300f, 1f);
            Assert.That(spawning.Entries.Length, Is.EqualTo(4));

            SwarmEvent[] stampedes = spawning.Swarms.Where(s => s.Kind == SwarmKind.Stampede).ToArray();
            Assert.That(stampedes.Length, Is.EqualTo(3));
            Assert.That(stampedes.All(s => s.Enemy.Id == "runner" && s.Count == 30), Is.True);

            SwarmEvent[] rings = spawning.Swarms.Where(s => s.Kind == SwarmKind.Ring).ToArray();
            Assert.That(rings.Select(s => s.Enemy.Id), Is.EqualTo(new[] { "chaser", "heavy", "heavy" }));
            Assert.That(rings.Select(s => s.Count), Is.EqualTo(new[] { 24, 14, 16 }));

            EnemyDefinition runner = stampedes[0].Enemy;
            Assert.That(runner.MaxHealth, Is.EqualTo(5f));
            Assert.That(runner.MoveSpeed, Is.EqualTo(4f));
            Assert.That(runner.ContactDamage, Is.EqualTo(1f));

            EnemyDefinition heavy = rings[1].Enemy;
            Assert.That(heavy.MaxHealth, Is.EqualTo(60f));
            Assert.That(heavy.MoveSpeed, Is.EqualTo(1.6f));
            Assert.That(heavy.ContactDamage, Is.EqualTo(4f));
            Assert.That(heavy.CollisionRadius, Is.EqualTo(0.65f));
        }

        private static void AssertEntry(SpawnSettings spawning, string id, float from, float weight)
        {
            SpawnEntry entry = spawning.Entries.Single(e => e.Enemy != null && e.Enemy.Id == id);
            Assert.That(entry.FromSeconds, Is.EqualTo(from), id);
            Assert.That(entry.Weight, Is.EqualTo(weight), id);
            Assert.That(float.IsPositiveInfinity(entry.ToSeconds), Is.True, id);
        }
    }
}
