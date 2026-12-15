using System.Linq;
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
            Assert.That(levels.Select(l => tremor.GetLevel(l).Radius), Is.EqualTo(new[] { 2.1f, 2.1f, 2.6f, 2.6f, 3.1f }));
            Assert.That(Load<FireballBehaviour>("FireballBehaviour").GetLevel(5).ExplosionRadius, Is.EqualTo(1.2f)); // widened in phase 7a
        }

        // Balanced from the user's statistics of real runs (phase 7a).
        [TestCase("MeleeArcBehaviour", 12f, 15f, 17f, 18f, 23f)]
        [TestCase("FireballBehaviour", 12f, 16f, 16f, 18f, 20f)]
        [TestCase("IcicleShardBehaviour", 9f, 9f, 10f, 13f, 15f)]
        [TestCase("GaleBladeBehaviour", 10f, 10f, 13f, 13f, 17f)]
        [TestCase("TremorBehaviour", 8f, 11f, 13f, 15f, 17f)]
        [TestCase("OrbitingBladesBehaviour", 6f, 6f, 8f, 8f, 9f)]
        [TestCase("TwinSlashBehaviour", 20f)]
        [TestCase("TempestBehaviour", 18f)]
        [TestCase("BladeHaloBehaviour", 9f)]
        public void ShippedDamagePerLevel(string name, params float[] expected)
        {
            SerializedProperty levels = new SerializedObject(Load<SkillTickBehaviour>(name)).FindProperty("m_Levels");

            Assert.That(Enumerable.Range(0, levels.arraySize).Select(i => levels.GetArrayElementAtIndex(i).FindPropertyRelative("Damage").floatValue),
                Is.EqualTo(expected));
        }

        [Test]
        public void ShippedPierceAndOuterRing()
        {
            var icicle = Load<IcicleShardBehaviour>("IcicleShardBehaviour");

            Assert.That(Enumerable.Range(1, 5).Select(l => icicle.GetLevel(l).Pierce), Is.EqualTo(new[] { 1, 1, 2, 2, 2 }));
            Assert.That(Load<GaleBladeBehaviour>("TempestBehaviour").GetLevel(1).Pierce, Is.EqualTo(10));
            Assert.That(new SerializedObject(Load<OrbitingBladesBehaviour>("BladeHaloBehaviour")).FindProperty("m_OuterDamage").floatValue, Is.EqualTo(11f));
        }
    }
}
