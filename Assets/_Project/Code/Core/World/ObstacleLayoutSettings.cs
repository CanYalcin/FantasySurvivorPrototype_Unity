using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Rules for generating a stage's obstacle layout in the Editor (TECHNICAL_DESIGN.md, Section 7.10). Starting
    /// values, all [Open].
    /// </summary>
    [Serializable]
    public struct ObstacleLayoutSettings
    {
        [Tooltip("The same seed always produces the same layout.")]
        public int Seed;

        [Min(0)]
        public int Count;

        [Min(0.05f)]
        public float MinRadius;

        [Min(0.05f)]
        public float MaxRadius;

        [Min(0f), Tooltip("Minimum distance between obstacle edges; the player and a Chaser must pass between.")]
        public float MinGap;

        [Min(0f), Tooltip("No obstacle within this distance of the start (the origin).")]
        public float StartClearRadius;

        [Min(0f), Tooltip("Minimum distance from obstacle edges to the play-area edge.")]
        public float EdgeMargin;

        public static ObstacleLayoutSettings Default => new ObstacleLayoutSettings
        {
            Seed = 1,
            Count = 400,
            MinRadius = 0.6f,
            MaxRadius = 1.6f,
            MinGap = 3f,
            StartClearRadius = 10f,
            EdgeMargin = 2f,
        };
    }
}
