using UnityEngine;

namespace Game.Runtime
{
    /// <summary>What the pickup tick reads in tick step 6 (TECHNICAL_DESIGN.md, Sections 6 and 7.8).</summary>
    public readonly struct PickupTickContext
    {
        public PickupTickContext(Vector2 playerPosition, Rect visibleWorldArea)
        {
            PlayerPosition = playerPosition;
            VisibleWorldArea = visibleWorldArea;
        }

        public Vector2 PlayerPosition { get; }

        /// <summary>The camera's visible area in world units; pickups inside it never merge.</summary>
        public Rect VisibleWorldArea { get; }
    }
}
