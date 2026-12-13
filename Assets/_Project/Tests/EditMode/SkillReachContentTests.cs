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
            Assert.That(Load<FireballBehaviour>("FireballBehaviour").GetLevel(5).ExplosionRadius, Is.EqualTo(0.8f));
        }
    }
}
