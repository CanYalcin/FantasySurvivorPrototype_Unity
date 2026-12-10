using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Circle push-out and area clamping (TECHNICAL_DESIGN.md, Section 7.10).</summary>
    public sealed class CollisionRulesTests
    {
        private const float k_Tolerance = 1e-4f;

        [Test]
        public void NoOverlapLeavesPositionUnchanged()
        {
            Vector2 result = CollisionRules.PushOutOfCircle(new Vector2(3f, 0f), 0.5f, Vector2.zero, 1f);

            Assert.That(result, Is.EqualTo(new Vector2(3f, 0f)));
        }

        [Test]
        public void OverlapPushesToTouchingDistanceAlongTheNormal()
        {
            Vector2 result = CollisionRules.PushOutOfCircle(new Vector2(1f, 0f), 0.5f, Vector2.zero, 1f);

            Assert.That(result.x, Is.EqualTo(1.5f).Within(k_Tolerance));
            Assert.That(result.y, Is.EqualTo(0f).Within(k_Tolerance));
        }

        [Test]
        public void CircleAtCentreIsPushedAlongPlusX()
        {
            Vector2 result = CollisionRules.PushOutOfCircle(Vector2.zero, 0.5f, Vector2.zero, 1f);

            Assert.That(result.x, Is.EqualTo(1.5f).Within(k_Tolerance));
            Assert.That(result.y, Is.EqualTo(0f).Within(k_Tolerance));
        }

        [Test]
        public void SlidingKeepsTheTangentialMotion()
        {
            var start = new Vector2(-1.5f, 0.2f);
            Vector2 moved = start + new Vector2(0.5f, 0.5f); // diagonally into the obstacle

            Vector2 result = CollisionRules.PushOutOfCircle(moved, 0.5f, Vector2.zero, 1f);

            Assert.That(result.magnitude, Is.EqualTo(1.5f).Within(k_Tolerance));
            Assert.That(result.y - start.y, Is.GreaterThanOrEqualTo(0.45f), "the sideways motion is kept");
            Assert.That(result.x - start.x, Is.LessThan(0.5f), "the inward motion is removed");
        }

        [Test]
        public void ClampKeepsAnInsideCircle()
        {
            Vector2 result = CollisionRules.ClampToArea(new Vector2(1f, -2f), 0.5f, new Vector2(10f, 10f));

            Assert.That(result, Is.EqualTo(new Vector2(1f, -2f)));
        }

        [Test]
        public void ClampPullsAnOutsideCircleFullyInside()
        {
            Vector2 result = CollisionRules.ClampToArea(new Vector2(7f, 0f), 0.5f, new Vector2(10f, 10f));

            Assert.That(result, Is.EqualTo(new Vector2(4.5f, 0f)));
        }

        [Test]
        public void ClampHandlesEveryEdgeAndACorner()
        {
            var area = new Vector2(10f, 10f);
            Assert.That(CollisionRules.ClampToArea(new Vector2(-7f, 0f), 0.5f, area), Is.EqualTo(new Vector2(-4.5f, 0f)));
            Assert.That(CollisionRules.ClampToArea(new Vector2(0f, 7f), 0.5f, area), Is.EqualTo(new Vector2(0f, 4.5f)));
            Assert.That(CollisionRules.ClampToArea(new Vector2(0f, -7f), 0.5f, area), Is.EqualTo(new Vector2(0f, -4.5f)));
            Assert.That(CollisionRules.ClampToArea(new Vector2(9f, -9f), 0.5f, area), Is.EqualTo(new Vector2(4.5f, -4.5f)));
        }
    }
}
