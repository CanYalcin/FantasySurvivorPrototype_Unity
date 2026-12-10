using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The Editor-run obstacle layout generator's rules (TECHNICAL_DESIGN.md, Section 7.10).</summary>
    public sealed class ObstacleLayoutGeneratorTests
    {
        private static readonly Vector2 s_Area = new Vector2(300f, 300f);

        private static ObstacleData[] Generate(int seed = 1)
        {
            ObstacleLayoutSettings settings = ObstacleLayoutSettings.Default;
            settings.Seed = seed;
            return ObstacleLayoutGenerator.Generate(settings, s_Area);
        }

        [Test]
        public void SameSeedSameLayout()
        {
            Assert.That(Generate(1), Is.EqualTo(Generate(1)));
        }

        [Test]
        public void DifferentSeedDifferentLayout()
        {
            Assert.That(Generate(2), Is.Not.EqualTo(Generate(1)));
        }

        [Test]
        public void DefaultSettingsPlaceAllFourHundred()
        {
            Assert.That(Generate().Length, Is.EqualTo(400));
        }

        [Test]
        public void EveryObstacleIsInsideTheAreaWithTheMargin()
        {
            float margin = ObstacleLayoutSettings.Default.EdgeMargin;
            foreach (ObstacleData o in Generate())
            {
                Assert.That(Mathf.Abs(o.Position.x) + o.Radius, Is.LessThanOrEqualTo(150f - margin + 1e-4f));
                Assert.That(Mathf.Abs(o.Position.y) + o.Radius, Is.LessThanOrEqualTo(150f - margin + 1e-4f));
            }
        }

        [Test]
        public void NoObstacleInTheStartClearRadius()
        {
            float clear = ObstacleLayoutSettings.Default.StartClearRadius;
            foreach (ObstacleData o in Generate())
                Assert.That(o.Position.magnitude - o.Radius, Is.GreaterThanOrEqualTo(clear - 1e-4f));
        }

        [Test]
        public void EveryPairIsAtLeastTheMinimumGapApart()
        {
            float gap = ObstacleLayoutSettings.Default.MinGap;
            ObstacleData[] obstacles = Generate();
            for (int i = 0; i < obstacles.Length; i++)
            {
                for (int j = i + 1; j < obstacles.Length; j++)
                {
                    float edgeDistance = Vector2.Distance(obstacles[i].Position, obstacles[j].Position) - obstacles[i].Radius - obstacles[j].Radius;
                    Assert.That(edgeDistance, Is.GreaterThanOrEqualTo(gap - 1e-4f), $"{i} and {j}");
                }
            }
        }

        [Test]
        public void RadiiAreInRange()
        {
            ObstacleLayoutSettings settings = ObstacleLayoutSettings.Default;
            foreach (ObstacleData o in Generate())
                Assert.That(o.Radius, Is.InRange(settings.MinRadius, settings.MaxRadius));
        }

        [Test]
        public void ImpossibleRequestPlacesFewerAndStops()
        {
            ObstacleData[] obstacles = ObstacleLayoutGenerator.Generate(ObstacleLayoutSettings.Default, new Vector2(30f, 30f));

            Assert.That(obstacles.Length, Is.LessThan(400));
        }
    }
}
