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

        /// <summary>
        /// Whether a circle touches the area a straight front swept in one step, given by the front's two ends before
        /// (<paramref name="a"/>, <paramref name="b"/>) and after it (<paramref name="d"/>, <paramref name="c"/>).
        /// </summary>
        public static bool CircleTouchesSweep(Vector2 centre, float radius, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float ab = Cross(b - a, centre - a);
            float bc = Cross(c - b, centre - b);
            float cd = Cross(d - c, centre - c);
            float da = Cross(a - d, centre - d);
            if ((ab > 0f && bc > 0f && cd > 0f && da > 0f) || (ab < 0f && bc < 0f && cd < 0f && da < 0f))
                return true;

            float sqrRadius = radius * radius;
            return SqrDistanceToSegment(centre, a, b) <= sqrRadius || SqrDistanceToSegment(centre, b, c) <= sqrRadius
                || SqrDistanceToSegment(centre, c, d) <= sqrRadius || SqrDistanceToSegment(centre, d, a) <= sqrRadius;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        private static float SqrDistanceToSegment(Vector2 point, Vector2 from, Vector2 to)
        {
            Vector2 along = to - from;
            float sqrLength = along.sqrMagnitude;
            float t = sqrLength > 0f ? Mathf.Clamp01(Vector2.Dot(point - from, along) / sqrLength) : 0f;
            return (from + along * t - point).sqrMagnitude;
        }

        /// <summary>Keeps a circle fully inside a larger one.</summary>
        public static Vector2 ClampToCircle(Vector2 position, float radius, in Circle bounds)
        {
            Vector2 offset = position - bounds.Centre;
            float reach = Mathf.Max(0f, bounds.Radius - radius);
            float sqrDistance = offset.sqrMagnitude;
            return sqrDistance <= reach * reach ? position : bounds.Centre + offset * (reach / Mathf.Sqrt(sqrDistance));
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
