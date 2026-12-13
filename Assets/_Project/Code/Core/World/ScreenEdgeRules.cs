using UnityEngine;

namespace Game.Core
{
    /// <summary>Places the markers of off-screen targets (TECHNICAL_DESIGN.md, Section 7.9).</summary>
    public static class ScreenEdgeRules
    {
        /// <summary>
        /// The point where the ray from the centre of <paramref name="rect"/> along <paramref name="direction"/> meets its
        /// edge, after shrinking the rect by <paramref name="inset"/> on every side. The centre when there is no direction.
        /// </summary>
        public static Vector2 EdgePoint(Rect rect, Vector2 direction, float inset)
        {
            float halfWidth = Mathf.Max(0f, rect.width * 0.5f - inset);
            float halfHeight = Mathf.Max(0f, rect.height * 0.5f - inset);
            float toSide = direction.x != 0f ? halfWidth / Mathf.Abs(direction.x) : float.PositiveInfinity;
            float toTop = direction.y != 0f ? halfHeight / Mathf.Abs(direction.y) : float.PositiveInfinity;
            float distance = Mathf.Min(toSide, toTop);
            return float.IsPositiveInfinity(distance) ? rect.center : rect.center + direction * distance;
        }
    }
}
