using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Target queries over the enemy registry for skills (TECHNICAL_DESIGN.md, Sections 7.6 and 9).</summary>
    public static class SkillTargeting
    {
        /// <summary>The nearest targetable enemy within <paramref name="range"/> that is not in <paramref name="exclude"/>, or null.</summary>
        public static Enemy Nearest(IReadOnlyList<Enemy> enemies, Vector2 from, float range, List<Enemy> exclude = null)
        {
            Enemy nearest = null;
            float bestSqr = range * range;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy enemy = enemies[i];
                if (!enemy.IsTargetable || (exclude != null && exclude.Contains(enemy)))
                    continue;

                float sqr = (enemy.Position - from).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    nearest = enemy;
                }
            }

            return nearest;
        }

        /// <summary>Fills <paramref name="results"/> with every targetable enemy within <paramref name="range"/>; returns the count.</summary>
        public static int InRange(IReadOnlyList<Enemy> enemies, Vector2 from, float range, List<Enemy> results)
        {
            results.Clear();
            float rangeSqr = range * range;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy enemy = enemies[i];
                if (enemy.IsTargetable && (enemy.Position - from).sqrMagnitude <= rangeSqr)
                    results.Add(enemy);
            }

            return results.Count;
        }
    }
}
