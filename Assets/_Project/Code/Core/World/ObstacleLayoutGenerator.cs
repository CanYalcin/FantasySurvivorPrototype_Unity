using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Generates a stage's obstacle layout by rejection sampling (TECHNICAL_DESIGN.md, Section 7.10). Run from the
    /// Editor; the result is saved in the stage asset, so later changes to this code never move a finished level.
    /// </summary>
    public static class ObstacleLayoutGenerator
    {
        private const int k_AttemptsPerObstacle = 30;

        /// <summary>
        /// Places up to <see cref="ObstacleLayoutSettings.Count"/> obstacles inside an area centred on the origin.
        /// Returns fewer when the attempt budget runs out; the array length is the number placed.
        /// </summary>
        public static ObstacleData[] Generate(ObstacleLayoutSettings settings, Vector2 areaSize)
        {
            var random = new System.Random(settings.Seed);
            var placed = new List<ObstacleData>(settings.Count);
            float minRadius = Mathf.Min(settings.MinRadius, settings.MaxRadius);
            float maxRadius = Mathf.Max(settings.MinRadius, settings.MaxRadius);
            int attempts = settings.Count * k_AttemptsPerObstacle;

            for (int attempt = 0; attempt < attempts && placed.Count < settings.Count; attempt++)
            {
                float radius = Mathf.Lerp(minRadius, maxRadius, (float)random.NextDouble());
                float halfWidth = areaSize.x * 0.5f - settings.EdgeMargin - radius;
                float halfHeight = areaSize.y * 0.5f - settings.EdgeMargin - radius;
                if (halfWidth <= 0f || halfHeight <= 0f)
                    continue;

                var position = new Vector2(
                    (float)(random.NextDouble() * 2.0 - 1.0) * halfWidth,
                    (float)(random.NextDouble() * 2.0 - 1.0) * halfHeight);

                if (position.magnitude - radius < settings.StartClearRadius)
                    continue;

                if (TooClose(placed, position, radius, settings.MinGap))
                    continue;

                placed.Add(new ObstacleData { Position = position, Radius = radius });
            }

            return placed.ToArray();
        }

        private static bool TooClose(List<ObstacleData> placed, Vector2 position, float radius, float gap)
        {
            for (int i = 0; i < placed.Count; i++)
            {
                float minDistance = placed[i].Radius + radius + gap;
                if ((placed[i].Position - position).sqrMagnitude < minDistance * minDistance)
                    return true;
            }

            return false;
        }
    }
}
