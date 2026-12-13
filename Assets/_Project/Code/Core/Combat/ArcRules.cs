using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Melee arc containment (TECHNICAL_DESIGN.md, Section 9.1): squared distance for the reach plus a dot product
    /// against the cosine of the half-angle, so no trigonometry runs per enemy.
    /// </summary>
    public static class ArcRules
    {
        // Lets points exactly on the angle boundary pass despite float rounding.
        private const float k_Tolerance = 1e-5f;

        /// <summary>
        /// Whether a target at <paramref name="point"/> lies within <paramref name="reach"/> of <paramref name="origin"/>
        /// and within the arc around the unit <paramref name="facing"/> direction, or touches that arc with its edge when
        /// <paramref name="targetRadius"/> is given. Boundaries are inclusive; the origin is inside.
        /// </summary>
        public static bool Contains(Vector2 origin, Vector2 facing, float reach, float cosHalfAngle, Vector2 point,
            float targetRadius = 0f)
        {
            Vector2 offset = point - origin;
            float sqrDistance = offset.sqrMagnitude;
            float limit = reach + targetRadius;
            if (sqrDistance > limit * limit)
                return false;

            if (sqrDistance == 0f)
                return true;

            float along = Vector2.Dot(facing, offset);
            if (along >= (cosHalfAngle - k_Tolerance) * Mathf.Sqrt(sqrDistance))
                return true;

            if (targetRadius <= 0f)
                return false;

            // Its centre is outside the angle: the target still counts when its edge crosses the nearer side of the arc.
            float side = Mathf.Abs(facing.x * offset.y - facing.y * offset.x);
            float sinHalfAngle = Mathf.Sqrt(Mathf.Max(0f, 1f - cosHalfAngle * cosHalfAngle));
            float onSide = Mathf.Clamp(along * cosHalfAngle + side * sinHalfAngle, 0f, reach);
            float x = along - onSide * cosHalfAngle;
            float y = side - onSide * sinHalfAngle;
            return x * x + y * y <= targetRadius * targetRadius;
        }
    }
}
