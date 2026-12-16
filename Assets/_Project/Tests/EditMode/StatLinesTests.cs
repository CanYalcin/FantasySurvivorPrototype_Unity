using System.Collections.Generic;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Level-up card stat lines and the shipped basic-attack level table (TECHNICAL_DESIGN.md, Section 7.7).</summary>
    public sealed class StatLinesTests
    {
        private static List<StatLine> Lines(params (string key, string value)[] lines)
        {
            var list = new List<StatLine>();
            foreach (var (key, value) in lines)
                list.Add(new StatLine(key, value));
            return list;
        }

        [Test]
        public void DiffListsOnlyChangedLines()
        {
            var from = Lines(("stat.damage", "13"), ("stat.cooldown", "1.2 s"), ("stat.reach", "2"), ("stat.angle", "120°"));
            var to = Lines(("stat.damage", "15"), ("stat.cooldown", "1.2 s"), ("stat.reach", "2"), ("stat.angle", "150°"));
            var result = new List<StatLine>();

            StatLines.Diff(from, to, result);

            Assert.That(result, Is.EqualTo(Lines(("stat.damage", "13 » 15"), ("stat.angle", "120° » 150°"))));
        }

        [Test]
        public void NewItemListsEveryLine()
        {
            var to = Lines(("stat.damage", "10"), ("stat.cooldown", "1.2 s"));
            var result = new List<StatLine>();

            StatLines.Diff(new List<StatLine>(), to, result);

            Assert.That(result, Is.EqualTo(to));
        }

        [Test]
        public void AtMostFiveLines()
        {
            var to = Lines(("a", "1"), ("b", "2"), ("c", "3"), ("d", "4"), ("e", "5"), ("f", "6"));
            var result = new List<StatLine>();

            StatLines.Diff(new List<StatLine>(), to, result);

            Assert.That(result.Count, Is.EqualTo(5));
        }

        [Test]
        public void PassiveLineShowsPercent()
        {
            PassiveDefinition vitality = PlayerStatsTests.CreatePassive(PassiveStat.MaxHealth, 0.2f);
            try
            {
                var result = new List<StatLine>();
                StatLines.ForPassive(vitality, 2, result);

                Assert.That(result, Is.EqualTo(Lines(("stat.max_health", "+40%"))));
            }
            finally
            {
                Object.DestroyImmediate(vitality);
            }
        }

        [Test]
        public void ShippedLevelTableMatchesTheDesign()
        {
            var arc = AssetDatabase.LoadAssetAtPath<MeleeArcBehaviour>("Assets/_Project/Content/Skills/MeleeArcBehaviour.asset");
            float[,] expected =
            {
                { 12f, 1.2f, 1.6f, 120f },
                { 15f, 1.2f, 1.6f, 120f },
                { 17f, 1.2f, 1.6f, 150f },
                { 18f, 1.0f, 1.6f, 150f },
                { 23f, 1.0f, 2f, 150f },
            };

            for (int level = 1; level <= 5; level++)
            {
                MeleeArcBehaviour.Level values = arc.GetLevel(level);
                Assert.That(values.Damage, Is.EqualTo(expected[level - 1, 0]), $"level {level} damage");
                Assert.That(values.Cooldown, Is.EqualTo(expected[level - 1, 1]).Within(1e-4f), $"level {level} cooldown");
                Assert.That(values.Reach, Is.EqualTo(expected[level - 1, 2]).Within(1e-4f), $"level {level} reach");
                Assert.That(values.AngleDegrees, Is.EqualTo(expected[level - 1, 3]), $"level {level} angle");
            }
        }

        [Test]
        public void MeleeArcDescribesItsLevel()
        {
            var arc = AssetDatabase.LoadAssetAtPath<MeleeArcBehaviour>("Assets/_Project/Content/Skills/MeleeArcBehaviour.asset");
            var lines = new List<StatLine>();

            arc.DescribeLevel(3, lines);

            Assert.That(lines, Is.EqualTo(Lines(("stat.damage", "17"), ("stat.cooldown", "1.2 s"), ("stat.reach", "1.6"), ("stat.angle", "150°"))));
        }
    
        [Test]
        public void HasteAndExpanseLines()
        {
            PassiveDefinition haste = PlayerStatsTests.CreatePassive(PassiveStat.Cooldown, 0.06f);
            PassiveDefinition expanse = PlayerStatsTests.CreatePassive(PassiveStat.Area, 0.08f);
            try
            {
                var result = new List<StatLine>();
                StatLines.ForPassive(haste, 2, result);
                Assert.That(result, Is.EqualTo(Lines(("stat.cooldown", "-12%"))));
                StatLines.ForPassive(expanse, 2, result);
                Assert.That(result, Is.EqualTo(Lines(("stat.area", "+16%"))));
            }
            finally
            {
                Object.DestroyImmediate(haste);
                Object.DestroyImmediate(expanse);
            }
        }
    }
}
