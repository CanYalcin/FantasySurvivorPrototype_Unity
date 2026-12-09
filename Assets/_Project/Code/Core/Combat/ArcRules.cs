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
        /// Whether <paramref name="point"/> lies within <paramref name="reach"/> of <paramref name="origin"/> and within
        /// the arc around the unit <paramref name="facing"/> direction. Boundaries are inclusive; the origin is inside.
        /// </summary>
        public static bool Contains(Vector2 origin, Vector2 facing, float reach, float cosHalfAngle, Vector2 point)
        {
            Vector2 offset = point - origin;
            float sqrDistance = offset.sqrMagnitude;
            if (sqrDistance > reach * reach)
                return false;

            if (sqrDistance == 0f)
                return true;

            return Vector2.Dot(facing, offset) >= (cosHalfAngle - k_Tolerance) * Mathf.Sqrt(sqrDistance);
        }
    }
}
