using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Where an off-screen arrow sits (TECHNICAL_DESIGN.md, Section 7.9).</summary>
    public sealed class ScreenEdgeRulesTests
    {
        private static readonly Rect s_Rect = new Rect(0f, 0f, 200f, 100f);

        private static void AssertEdge(Vector2 direction, float inset, Vector2 expected)
        {
            Vector2 point = ScreenEdgeRules.EdgePoint(s_Rect, direction, inset);
            Assert.That(Vector2.Distance(point, expected), Is.LessThan(1e-3f), $"{point} instead of {expected}");
        }

        [Test]
        public void EdgePointHitsTheEdgeInThatDirection()
        {
            AssertEdge(new Vector2(3f, 0f), 0f, new Vector2(200f, 50f));
            AssertEdge(new Vector2(0f, -0.5f), 0f, new Vector2(100f, 0f));
            AssertEdge(new Vector2(-1f, 0.25f), 0f, new Vector2(0f, 75f));
        }

        [Test]
        public void EdgePointHitsACorner()
        {
            AssertEdge(new Vector2(2f, 1f), 0f, new Vector2(200f, 100f));
        }

        [Test]
        public void EdgePointRespectsTheInset()
        {
            AssertEdge(new Vector2(1f, 0f), 20f, new Vector2(180f, 50f));
            AssertEdge(new Vector2(0f, 1f), 20f, new Vector2(100f, 80f));
        }

        [Test]
        public void NoDirectionGivesTheCentre()
        {
            AssertEdge(Vector2.zero, 20f, new Vector2(100f, 50f));
        }
    }
}
