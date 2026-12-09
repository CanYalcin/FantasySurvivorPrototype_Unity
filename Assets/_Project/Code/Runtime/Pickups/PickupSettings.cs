using System;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// XP pickup tuning (TECHNICAL_DESIGN.md, Section 7.8). Starting values, all [Open]; the pickup radius moves to the
    /// player stats (StatBlock) in phase 3.
    /// </summary>
    [Serializable]
    public struct PickupSettings
    {
        [Tooltip("World units within which a pickup starts flying to the player.")]
        public float PickupRadius;

        [Tooltip("World units within which a pickup is collected.")]
        public float CollectRadius;

        [Tooltip("Speed of a pickup when it starts flying (the player's move speed).")]
        public float StartSpeed;

        [Tooltip("Units per second squared.")]
        public float Acceleration;

        [Tooltip("Must exceed the player's speed, so a pulled pickup always catches a fleeing player.")]
        public float MaxSpeed;

        [Tooltip("Active pickups above which distant, off-screen pickups merge.")]
        public int SoftCap;

        [Tooltip("Only pickups farther than this from the player may merge.")]
        public float MergeDistance;

        [Tooltip("A candidate merges into another candidate within this distance.")]
        public float MergeRadius;

        public int MaxMergesPerFrame;

        [Tooltip("Pickups examined for merging per frame, resuming where the previous frame stopped.")]
        public int CandidateBudget;

        public static PickupSettings Default => new PickupSettings
        {
            PickupRadius = 1.5f,
            CollectRadius = 0.3f,
            StartSpeed = 5f,
            Acceleration = 20f,
            MaxSpeed = 12f,
            SoftCap = 300,
            MergeDistance = 10f,
            MergeRadius = 1.5f,
            MaxMergesPerFrame = 4,
            CandidateBudget = 16,
        };
    }
}
