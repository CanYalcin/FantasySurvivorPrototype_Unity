using System.Linq;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// The shipped area reaches: each dropped by the Chaser's radius (0.4) when area hits started to reach the target's
    /// edge, so against Chasers nothing changed (phase 4c-1 design, Section 2).
    /// </summary>
    public sealed class SkillReachContentTests
    {
        private static T Load<T>(string name) where T : SkillTickBehaviour
        {
            return AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Content/Skills/{name}.asset");
        }

        [Test]
        public void ShippedReachesAreReducedByTheChaserRadius()
        {
            int[] levels = { 1, 2, 3, 4, 5 };
            var melee = Load<MeleeArcBehaviour>("MeleeArcBehaviour");
            var tremor = Load<TremorBehaviour>("TremorBehaviour");

            Assert.That(levels.Select(l => melee.GetLevel(l).Reach), Is.EqualTo(new[] { 1.6f, 1.6f, 1.6f, 1.6f, 2f }));
            Assert.That(Load<MeleeArcBehaviour>("TwinSlashBehaviour").GetLevel(1).Reach, Is.EqualTo(1.8f));
            Assert.That(levels.Select(l => tremor.GetLevel(l).Radius), Is.EqualTo(new[] { 2.1f, 2.3f, 2.6f, 2.8f, 3.1f }));
        }

        // Balanced from the user's statistics of real runs (phase 7a).
        [TestCase("MeleeArcBehaviour", 12f, 15f, 17f, 18f, 23f)]
        [TestCase("FireballBehaviour", 12f, 12f, 16f, 18f, 20f)]
        [TestCase("IcicleShardBehaviour", 9f, 10f, 12f, 13f, 15f)]
        [TestCase("GaleBladeBehaviour", 10f, 12f, 14f, 16f, 20f)]
        [TestCase("TremorBehaviour", 8f, 11f, 13f, 15f, 17f)]
        [TestCase("OrbitingBladesBehaviour", 6f, 7f, 8f, 9f, 9f)]
        [TestCase("TwinSlashBehaviour", 20f)]
        [TestCase("TempestBehaviour", 20f)]
        [TestCase("BladeHaloBehaviour", 9f)]
        [TestCase("FrostStormBehaviour", 15f)]
        public void ShippedDamagePerLevel(string name, params float[] expected)
        {
            SerializedProperty levels = new SerializedObject(Load<SkillTickBehaviour>(name)).FindProperty("m_Levels");

            Assert.That(Enumerable.Range(0, levels.arraySize).Select(i => levels.GetArrayElementAtIndex(i).FindPropertyRelative("Damage").floatValue),
                Is.EqualTo(expected));
        }

        [TestCase("FireballBehaviour", "Cooldown", 1.2f, 1.2f, 1.2f, 1.2f, 1.2f)]
        [TestCase("FireballBehaviour", "ExplosionRadius", 0f, 0f, 0.7f, 1f, 1.3f)]
        [TestCase("TremorBehaviour", "Cooldown", 3f, 2.9f, 2.8f, 2.7f, 2.6f)]
        [TestCase("OrbitingBladesBehaviour", "ActiveSeconds", 3f, 3.3f, 3.6f, 4f, 4f)]
        [TestCase("OrbitingBladesBehaviour", "InactiveSeconds", 2f, 1.7f, 1.4f, 1f, 0f)]
        [TestCase("OrbitingBladesBehaviour", "Radius", 1.2f, 1.3f, 1.4f, 1.5f, 1.6f)]
        public void ShippedValuePerLevel(string name, string field, params float[] expected)
        {
            SerializedProperty levels = new SerializedObject(Load<SkillTickBehaviour>(name)).FindProperty("m_Levels");

            Assert.That(Enumerable.Range(0, levels.arraySize).Select(i => levels.GetArrayElementAtIndex(i).FindPropertyRelative(field).floatValue),
                Is.EqualTo(expected));
        }

        // Runners stop 1 unit from the player (collision 0.35); the largest area is Expanse 1.4 times the permanent 1.15.
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void ShippedBladesReachEnemiesAgainstThePlayer(int level)
        {
            OrbitingBladesBehaviour.Level blades = Load<OrbitingBladesBehaviour>("OrbitingBladesBehaviour").GetLevel(level);

            Assert.That((blades.Radius - blades.BladeRadius) * 1.4f * 1.15f, Is.LessThanOrEqualTo(1f + 0.35f));
        }

        // The pairs are settled for the full game too: Fireball with Haste and Tremor with Vitality wait for their evolved forms.
        [TestCase("BasicAttack", "might", "twin_slash")]
        [TestCase("GaleBlade", "swiftness", "tempest")]
        [TestCase("OrbitingBlades", "expanse", "blade_halo")]
        [TestCase("IcicleShard", "magnet", "frost_storm")]
        public void ShippedEvolutionPairs(string skill, string passive, string evolved)
        {
            var definition = AssetDatabase.LoadAssetAtPath<SkillDefinition>($"Assets/_Project/Content/Skills/{skill}.asset");

            Assert.That(definition.EvolutionPassive.Id, Is.EqualTo(passive));
            Assert.That(definition.EvolvedForm.Id, Is.EqualTo(evolved));
        }

        [TestCase("GaleBladeBehaviour")]
        [TestCase("TempestBehaviour")]
        public void ShippedWindBladesGrowByHalf(string name)
        {
            Assert.That(new SerializedObject(Load<GaleBladeBehaviour>(name)).FindProperty("m_Growth").floatValue, Is.EqualTo(0.5f));
        }

        [Test]
        public void ShippedCountsPierceAndOuterRing()
        {
            var icicle = Load<IcicleShardBehaviour>("IcicleShardBehaviour");

            Assert.That(Enumerable.Range(1, 5).Select(l => icicle.GetLevel(l).Count), Is.EqualTo(new[] { 2, 3, 3, 4, 5 }));
            Assert.That(Enumerable.Range(1, 5).Select(l => Load<FireballBehaviour>("FireballBehaviour").GetLevel(l).Count), Is.EqualTo(new[] { 1, 2, 2, 2, 3 }));
            Assert.That(Load<GaleBladeBehaviour>("TempestBehaviour").GetLevel(1).Pierce, Is.EqualTo(10));
            Assert.That(new SerializedObject(Load<OrbitingBladesBehaviour>("BladeHaloBehaviour")).FindProperty("m_OuterDamage").floatValue, Is.EqualTo(11f));
        }
    }
}
