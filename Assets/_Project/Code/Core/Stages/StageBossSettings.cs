using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// The stage boss fight's ring and crowd (TECHNICAL_DESIGN.md, Section 7.5). Replaces the stage's own spawning while the
    /// fight lasts. Every value is an [Open] starting value.
    /// </summary>
    [Serializable]
    public sealed class StageBossSettings
    {
        [Tooltip("Between the last level-up before the fight and the boss's arrival. All XP on the ground is collected before.")]
        [Min(0f)] public float CalmSeconds = 1.5f;

        [Min(1f)] public float RingRadius = 20f;

        [Tooltip("The ring shrinks once the boss is at or below this share of its health.")]
        [Range(0f, 1f)] public float ShrinkAtHealth = 0.5f;

        [Min(1f)] public float ShrunkRingRadius = 14f;
        [Min(0.1f)] public float ShrinkSeconds = 4f;

        [Tooltip("Burnt when the ring rises, however near they are.")]
        public EnemyDefinition[] BurnAlways = new EnemyDefinition[0];

        [Tooltip("How many of the other ordinary enemies survive the rising ring, the nearest ones first.")]
        [Min(0)] public int KeepNearest = 25;

        [Tooltip("Ordinary enemies kept around during the fight, from the entries below.")]
        [Min(0)] public int TargetAlive = 25;

        [Min(0.1f)] public float RefillPerSecond = 3f;
        public SpawnEntry[] Entries = new SpawnEntry[0];

        [Min(1f)] public float WaveIntervalSeconds = 20f;

        [Tooltip("Sent in turn; their times are ignored.")]
        public SwarmEvent[] Waves = new SwarmEvent[0];

        [Tooltip("A wave is left out while more ordinary enemies than this live.")]
        [Min(0)] public int SkipWaveAbove = 40;

        /// <summary>The prototype's starting values; enemy references are filled in by the stage asset.</summary>
        public static StageBossSettings Default => new StageBossSettings
        {
            Entries = new[] { new SpawnEntry { ToSeconds = float.PositiveInfinity, Weight = 6f } },
            Waves = new[]
            {
                new SwarmEvent { Kind = SwarmKind.Ring, Count = 24 },
                new SwarmEvent { Kind = SwarmKind.Ring, Count = 24 },
            },
        };
    }
}
