using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The melee arc containment check (TECHNICAL_DESIGN.md, Section 9.1).</summary>
    public sealed class ArcRulesTests
    {
        private const float k_Reach = 2f;
        private static readonly float s_Cos60 = Mathf.Cos(60f * Mathf.Deg2Rad);

        private static bool Contains(Vector2 point, float cosHalfAngle)
        {
            return ArcRules.Contains(Vector2.zero, Vector2.right, k_Reach, cosHalfAngle, point);
        }

        private static bool Contains(Vector2 point) => Contains(point, s_Cos60);

        [Test]
        public void ContainsPointInFront()
        {
            Assert.That(Contains(new Vector2(1f, 0f)), Is.True);
        }

        [Test]
        public void ExcludesPointBeyondReach()
        {
            Assert.That(Contains(new Vector2(2.01f, 0f)), Is.False);
        }

        [Test]
        public void ExcludesPointOutsideTheAngle()
        {
            Assert.That(Contains(new Vector2(0f, 1f)), Is.False);
            Assert.That(Contains(new Vector2(-1f, 0f)), Is.False);
        }

        [Test]
        public void BoundariesAreInclusive()
        {
            float angle = 60f * Mathf.Deg2Rad;
            Assert.That(Contains(new Vector2(2f, 0f)), Is.True);
            Assert.That(Contains(new Vector2(Mathf.Cos(angle) * 1.5f, Mathf.Sin(angle) * 1.5f)), Is.True);
        }

        [TestCase(0.4f, true)]
        [TestCase(0.2f, false)]
        public void EdgeInsideReachCounts(float targetRadius, bool hit)
        {
            Assert.That(ArcRules.Contains(Vector2.zero, Vector2.right, k_Reach, s_Cos60, new Vector2(2.3f, 0f), targetRadius), Is.EqualTo(hit));
        }

        [TestCase(0.6f, true)]
        [TestCase(0.1f, false)]
        public void EdgeInsideTheAngleCounts(float targetRadius, bool hit)
        {
            float angle = 70f * Mathf.Deg2Rad; // 10 degrees outside the arc: 0.26 from its boundary
            var point = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.5f;
            Assert.That(ArcRules.Contains(Vector2.zero, Vector2.right, k_Reach, s_Cos60, point, targetRadius), Is.EqualTo(hit));
        }

        [Test]
        public void TargetBehindIsHitOnlyWhenItOverlapsTheOrigin()
        {
            Assert.That(ArcRules.Contains(Vector2.zero, Vector2.right, k_Reach, s_Cos60, new Vector2(-1f, 0f), 1.1f), Is.True);
            Assert.That(ArcRules.Contains(Vector2.zero, Vector2.right, k_Reach, s_Cos60, new Vector2(-1.2f, 0f), 1.1f), Is.False);
        }

        [Test]
        public void PointAtOriginIsInside()
        {
            Assert.That(Contains(Vector2.zero), Is.True);
        }

        [Test]
        public void FullCircleContainsEveryPointWithinReach()
        {
            Assert.That(Contains(new Vector2(-1.9f, 0f), -1f), Is.True);
            Assert.That(Contains(new Vector2(0f, -1.9f), -1f), Is.True);
        }
    }
}
