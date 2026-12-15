using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The obstacle grid, area resolution and the spawn rule (TECHNICAL_DESIGN.md, Section 7.10).</summary>
    public sealed class StageWorldTests
    {
        private static readonly Vector2 s_Area = new Vector2(300f, 300f);

        private static ObstacleData Obstacle(float x, float y, float radius)
        {
            return new ObstacleData { Position = new Vector2(x, y), Radius = radius };
        }

        private static bool OverlapsAny(Vector2 position, float radius, IReadOnlyList<ObstacleData> obstacles)
        {
            foreach (ObstacleData o in obstacles)
            {
                if (Vector2.Distance(position, o.Position) < radius + o.Radius - 1e-3f)
                    return true;
            }

            return false;
        }

        [Test]
        public void ResolveAgainstOneObstacle()
        {
            var world = new StageWorld(s_Area, new[] { Obstacle(0f, 0f, 1f) });

            Vector2 result = world.Resolve(new Vector2(1f, 0f), 0.5f);

            Assert.That(result.x, Is.EqualTo(1.5f).Within(1e-4f));
        }

        [Test]
        public void ResolveBetweenTwoObstaclesSettlesWithoutOscillating()
        {
            // Closer than the circle's diameter: only possible in a hand-edited layout (the generator keeps a 3-unit gap).
            var obstacles = new[] { Obstacle(-1.2f, 0f, 1f), Obstacle(1.2f, 0f, 1f) };
            var world = new StageWorld(s_Area, obstacles);

            Vector2 position = new Vector2(0f, 0.1f);
            Vector2 previous = position;
            for (int frame = 0; frame < 30; frame++)
            {
                previous = position;
                position = world.Resolve(position, 0.5f);
            }

            Assert.That(OverlapsAny(position, 0.5f, obstacles), Is.False);
            Assert.That(Vector2.Distance(position, previous), Is.LessThan(1e-3f), "settled, not oscillating");
        }

        [Test]
        public void ResolveBetweenTwoObstaclesWithRoomOverlapsNeither()
        {
            var obstacles = new[] { Obstacle(-1.6f, 0f, 1f), Obstacle(1.6f, 0f, 1f) }; // a 1.2-unit gap
            var world = new StageWorld(s_Area, obstacles);

            Vector2 result = world.Resolve(new Vector2(0.3f, 0f), 0.5f);

            Assert.That(OverlapsAny(result, 0.5f, obstacles), Is.False);
        }

        [Test]
        public void LargeObstacleIsFoundFromEveryCellItTouches()
        {
            var world = new StageWorld(s_Area, new[] { Obstacle(2f, 2f, 5f) }); // spans several 4-unit cells

            foreach (Vector2 direction in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
            {
                Vector2 inside = new Vector2(2f, 2f) + direction * 5.2f; // overlapping the rim
                Vector2 result = world.Resolve(inside, 0.5f);
                Assert.That(Vector2.Distance(result, new Vector2(2f, 2f)), Is.EqualTo(5.5f).Within(1e-3f), direction.ToString());
            }
        }

        [Test]
        public void ResultsMatchABruteForceCheck()
        {
            // A lattice 6 units apart, so a circle overlaps at most one obstacle and the order cannot matter.
            var obstacles = new List<ObstacleData>();
            for (int x = -60; x <= 60; x += 6)
                for (int y = -60; y <= 60; y += 6)
                    obstacles.Add(Obstacle(x, y, 1.5f));

            var field = new ObstacleField(obstacles, s_Area);
            var random = new System.Random(7);
            for (int i = 0; i < 200; i++)
            {
                var position = new Vector2((float)(random.NextDouble() * 140 - 70), (float)(random.NextDouble() * 140 - 70));
                Vector2 expected = position;
                foreach (ObstacleData o in obstacles)
                    expected = CollisionRules.PushOutOfCircle(expected, 0.5f, o.Position, o.Radius);

                Assert.That(Vector2.Distance(field.PushOut(position, 0.5f), expected), Is.LessThan(1e-4f), position.ToString());
            }
        }

        [Test]
        public void IsValidSpawnRejectsOutsideAndInsideObstacles()
        {
            var world = new StageWorld(s_Area, new[] { Obstacle(10f, 10f, 1f) });

            Assert.That(world.IsValidSpawn(new Vector2(20f, 20f), 0.4f), Is.True);
            Assert.That(world.IsValidSpawn(new Vector2(10.5f, 10f), 0.4f), Is.False);
            Assert.That(world.IsValidSpawn(new Vector2(151f, 0f), 0.4f), Is.False);
        }

        [Test]
        public void FindSpawnPointIsOffScreenAndValid()
        {
            var world = new StageWorld(s_Area, new[] { Obstacle(12f, 0f, 1.5f), Obstacle(-12f, 0f, 1.5f), Obstacle(0f, 7f, 1.5f) });
            var view = new Rect(-10f, -5f, 20f, 10f);
            var random = new System.Random(3);

            for (int i = 0; i < 50; i++)
            {
                Vector2 point = world.FindSpawnPoint(view, 1f, 0.4f, random);
                Assert.That(world.IsValidSpawn(point, 0.4f), Is.True, point.ToString());
                Assert.That(view.Contains(point), Is.False, point.ToString());
            }
        }

        [Test]
        public void CornerSpawnsStayOffScreenOverManyTries()
        {
            // A landscape view (22.2 × 10) around a player clamped into the top-right corner.
            var world = new StageWorld(s_Area, new ObstacleData[0]);
            var view = new Rect(138.4f, 144.5f, 22.2f, 10f);
            var random = new System.Random(11);

            for (int i = 0; i < 3000; i++)
            {
                Vector2 point = world.FindSpawnPoint(view, 1f, 0.4f, random);
                Assert.That(world.IsValidSpawn(point, 0.4f), Is.True, $"try {i}: {point}");
                Assert.That(view.Contains(point), Is.False, $"try {i}: {point}");
            }
        }

        [Test]
        public void FindSpawnPointAtACornerIsValid()
        {
            var world = new StageWorld(s_Area, new ObstacleData[0]);
            var view = new Rect(140f, 140f, 20f, 10f); // pressed against the top-right corner
            var random = new System.Random(5);

            for (int i = 0; i < 50; i++)
            {
                Vector2 point = world.FindSpawnPoint(view, 1f, 0.4f, random);
                Assert.That(world.IsValidSpawn(point, 0.4f), Is.True, point.ToString());
                Assert.That(view.Contains(point), Is.False, point.ToString());
            }
        }

        [Test]
        public void ArenaConfinesOnlyConfinedCircles()
        {
            var world = new StageWorld(s_Area, new ObstacleData[0]);
            Circle arena = world.RaiseArena(new Vector2(10f, 0f), 20f);
            Assert.That(arena.Centre, Is.EqualTo(new Vector2(10f, 0f)));
            var outside = new Vector2(50f, 0f);

            Assert.That(world.Resolve(outside, 0.5f), Is.EqualTo(outside));
            Assert.That(Vector2.Distance(world.Resolve(outside, 0.5f, confined: true), new Vector2(29.5f, 0f)), Is.LessThan(1e-3f));
            Assert.That(world.Resolve(new Vector2(5f, 5f), 0.5f, confined: true), Is.EqualTo(new Vector2(5f, 5f)));
        }

        [TestCase(-149f, 20f)]
        [TestCase(0f, -149f)]
        [TestCase(140f, 140f)]
        public void ArenaFitsInsideTheArea(float x, float y)
        {
            var world = new StageWorld(s_Area, new ObstacleData[0]);
            Circle arena = world.RaiseArena(new Vector2(x, y), 20f);

            Assert.That(Mathf.Abs(arena.Centre.x), Is.LessThanOrEqualTo(130f));
            Assert.That(Mathf.Abs(arena.Centre.y), Is.LessThanOrEqualTo(130f));
        }

        [TestCase(149.5f, 149.5f)]
        [TestCase(-149.5f, 149.5f)]
        [TestCase(-149.5f, 0f)]
        public void ArenaNeverMovesThePlayer(float x, float y)
        {
            var world = new StageWorld(s_Area, new ObstacleData[0]);
            var player = new Vector2(x, y);
            Circle arena = world.RaiseArena(player, 20f);

            Assert.That(world.Resolve(player, 0.5f, confined: true), Is.EqualTo(player));
            Assert.That(Mathf.Abs(arena.Centre.x), Is.LessThan(137f)); // in a corner it reaches a little past the area
        }

        [Test]
        public void ObstaclesInTheArenaAreGoneAndOthersRemain()
        {
            var world = new StageWorld(s_Area, new[] { Obstacle(0f, 0f, 1f), Obstacle(20.5f, 0f, 1f), Obstacle(40f, 0f, 1f) });
            world.RaiseArena(Vector2.zero, 20f);

            Assert.That(world.Resolve(new Vector2(0.5f, 0f), 0.5f), Is.EqualTo(new Vector2(0.5f, 0f)));
            Assert.That(world.IsValidSpawn(new Vector2(20.5f, 0f), 0.5f), Is.True); // it touched the ring
            Assert.That(world.IsValidSpawn(new Vector2(40f, 0f), 0.5f), Is.False);
            world.LowerArena();
            Assert.That(world.IsValidSpawn(Vector2.zero, 0.5f), Is.True); // burnt for good
        }

        [Test]
        public void LoweringFreesTheMovementAndRaisesTheEvent()
        {
            var world = new StageWorld(s_Area, new ObstacleData[0]);
            int changes = 0;
            world.ArenaChanged += () => changes++;
            world.RaiseArena(Vector2.zero, 20f);
            world.LowerArena();

            Assert.That(world.Arena, Is.Null);
            Assert.That(world.Resolve(new Vector2(50f, 0f), 0.5f, confined: true), Is.EqualTo(new Vector2(50f, 0f)));
            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void ShrinkingKeepsTheCentreAndPushesInside()
        {
            var world = new StageWorld(s_Area, new ObstacleData[0]);
            world.ShrinkArena(14f);
            Assert.That(world.Arena, Is.Null);

            world.RaiseArena(new Vector2(10f, 0f), 20f);
            world.ShrinkArena(14f);
            Assert.That(world.Arena, Is.EqualTo(new Circle(new Vector2(10f, 0f), 14f)));
            Assert.That(Vector2.Distance(world.Resolve(new Vector2(29f, 0f), 0.5f, confined: true), new Vector2(23.5f, 0f)), Is.LessThan(1e-3f));

            world.ShrinkArena(20f);
            Assert.That(world.Arena.Value.Radius, Is.EqualTo(14f)); // never grows
        }

        [Test]
        public void ConfinedSpawnPointIsInTheArenaAndOffScreen()
        {
            var world = new StageWorld(s_Area, new ObstacleData[0]);
            world.RaiseArena(Vector2.zero, 20f);
            var random = new System.Random(3);
            for (int i = 0; i < 100; i++)
            {
                // A player near the ring, running straight at it.
                var view = new Rect(17f - 10f, -5f, 20f, 10f);
                Vector2 point = world.FindSpawnPoint(view, 1f, 1.3f, random, Vector2.right, confined: true);
                Assert.That(point.magnitude, Is.LessThanOrEqualTo(18.7f + 1e-3f));
                Assert.That(view.Contains(point), Is.False);
            }
        }
    }
}
