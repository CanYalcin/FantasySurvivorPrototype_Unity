using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Geometric collision against static circles and the play-area bounds (TECHNICAL_DESIGN.md, Section 7.10). No
    /// Physics2D: positions are corrected after movement.
    /// </summary>
    /// <remarks>
    /// Pushing a moved circle out along the contact normal removes only the part of the movement that pointed into the
    /// obstacle, so movement slides around it.
    /// </remarks>
    public static class CollisionRules
    {
        /// <summary>
        /// Moves a circle out of an overlapping obstacle along the contact normal, to exactly touching distance. A circle
        /// at the obstacle's centre is pushed along +X. Returns the position unchanged when they do not overlap.
        /// </summary>
        public static Vector2 PushOutOfCircle(Vector2 position, float radius, Vector2 obstacleCentre, float obstacleRadius)
        {
            Vector2 offset = position - obstacleCentre;
            float minDistance = radius + obstacleRadius;
            float sqrDistance = offset.sqrMagnitude;
            if (sqrDistance >= minDistance * minDistance)
                return position;

            if (sqrDistance == 0f)
                return obstacleCentre + new Vector2(minDistance, 0f);

            return obstacleCentre + offset * (minDistance / Mathf.Sqrt(sqrDistance));
        }

        /// <summary>Keeps a circle fully inside a play area of <paramref name="areaSize"/> centred on the origin.</summary>
        public static Vector2 ClampToArea(Vector2 position, float radius, Vector2 areaSize)
        {
            float halfWidth = Mathf.Max(0f, areaSize.x * 0.5f - radius);
            float halfHeight = Mathf.Max(0f, areaSize.y * 0.5f - radius);
            return new Vector2(Mathf.Clamp(position.x, -halfWidth, halfWidth), Mathf.Clamp(position.y, -halfHeight, halfHeight));
        }
    }
}
