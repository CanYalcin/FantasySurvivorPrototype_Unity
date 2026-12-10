using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>One static circle obstacle of a stage layout (TECHNICAL_DESIGN.md, Section 7.10).</summary>
    [Serializable]
    public struct ObstacleData
    {
        public Vector2 Position;

        [Min(0.05f)]
        public float Radius;
    }
}
