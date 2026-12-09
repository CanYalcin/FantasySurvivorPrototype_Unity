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
