using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>How a swarm is placed around the player.</summary>
    public enum SwarmKind
    {
        /// <summary>Evenly around the player, just off-screen.</summary>
        Ring,

        /// <summary>A tight band arriving from one side.</summary>
        Stampede,
    }

    /// <summary>An ordinary enemy type the refill may spawn during a time window, picked by weight.</summary>
    [Serializable]
    public struct SpawnEntry
    {
        public EnemyDefinition Enemy;
        [Min(0f)] public float FromSeconds;
        [Tooltip("Exclusive; use a large value for the rest of the run.")] public float ToSeconds;
        [Min(0f)] public float Weight;
    }

    /// <summary>A scheduled burst of enemies (TECHNICAL_DESIGN.md, Section 7.5).</summary>
    [Serializable]
    public struct SwarmEvent
    {
        [Min(0f)] public float TimeSeconds;
        public SwarmKind Kind;
        [Min(1)] public int Count;
        public EnemyDefinition Enemy;
    }

    /// <summary>From its time on, newly spawned enemies are stronger.</summary>
    [Serializable]
    public struct EnemyTier
    {
        [Min(0f)] public float TimeSeconds;
        [Min(0.01f)] public float HealthMultiplier;
        [Min(0.01f)] public float DamageMultiplier;
        [Tooltip("Start a breather at this time.")] public bool StartsBreather;
    }

    /// <summary>
    /// A stage's spawn schedule data (TECHNICAL_DESIGN.md, Section 7.5). Every value is an [Open] starting value, tuned in
    /// playtesting.
    /// </summary>
    [Serializable]
    public sealed class SpawnSettings
    {
        public SpawnEntry[] Entries = new SpawnEntry[0];

        [Tooltip("Target living enemies for each minute from 0:00; the last value holds after the table ends.")]
        public int[] TargetAlivePerMinute = new int[0];

        [Min(0.1f)] public float RefillPerSecond = 10f;

        [Tooltip("Refill keeps the living count at or below this; swarms always spawn in full.")]
        [Min(1)] public int MaxAlive = 150;

        [Tooltip("Sorted by time.")]
        public SwarmEvent[] Swarms = new SwarmEvent[0];

        [Min(0f)] public float BreatherSeconds = 12f;
        [Range(0f, 1f)] public float BreatherFactor = 0.5f;

        [Tooltip("Sorted by time.")]
        public EnemyTier[] Tiers = new EnemyTier[0];

        [Tooltip("Off-screen ordinary enemies farther than this from the player are removed without rewards.")]
        [Min(1f)] public float DespawnDistance = 18f;

        /// <summary>The prototype stage's starting values; enemy references are filled in by the stage asset.</summary>
        public static SpawnSettings Default => new SpawnSettings
        {
            Entries = new[] { new SpawnEntry { FromSeconds = 0f, ToSeconds = float.PositiveInfinity, Weight = 1f } },
            TargetAlivePerMinute = new[] { 15, 22, 29, 36, 43, 50, 56, 62, 68, 74, 80, 85, 90, 95, 100 },
            Swarms = new[]
            {
                new SwarmEvent { TimeSeconds = 120f, Kind = SwarmKind.Ring, Count = 24 },
                new SwarmEvent { TimeSeconds = 240f, Kind = SwarmKind.Stampede, Count = 30 },
                new SwarmEvent { TimeSeconds = 360f, Kind = SwarmKind.Ring, Count = 24 },
                new SwarmEvent { TimeSeconds = 510f, Kind = SwarmKind.Stampede, Count = 30 },
                new SwarmEvent { TimeSeconds = 660f, Kind = SwarmKind.Ring, Count = 24 },
                new SwarmEvent { TimeSeconds = 780f, Kind = SwarmKind.Stampede, Count = 30 },
            },
            Tiers = new[]
            {
                new EnemyTier { TimeSeconds = 300f, HealthMultiplier = 1.6f, DamageMultiplier = 1.25f, StartsBreather = true },
                new EnemyTier { TimeSeconds = 600f, HealthMultiplier = 2.5f, DamageMultiplier = 1.5f, StartsBreather = true },
                new EnemyTier { TimeSeconds = 900f, HealthMultiplier = 4f, DamageMultiplier = 1.75f },
            },
        };
    }
}
