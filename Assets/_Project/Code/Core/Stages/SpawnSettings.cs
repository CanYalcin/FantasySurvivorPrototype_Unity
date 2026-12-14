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

        [Tooltip("Not refilled while this many of it live, as a share of the living target; 0 = no limit. For enemies that outlive the others, such as ranged ones.")]
        [Range(0f, 1f)] public float MaxShare;

        [Tooltip("Not refilled while a boss lives.")]
        public bool NotDuringBosses;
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

    /// <summary>A scheduled boss arrival (TECHNICAL_DESIGN.md, Section 7.5).</summary>
    [Serializable]
    public struct BossEvent
    {
        [Min(0f)] public float TimeSeconds;
        public EnemyDefinition Enemy;

        [Tooltip("Elites that arrive with the boss.")]
        public Escort[] Escorts;
    }

    /// <summary>Elite bodyguards of one type.</summary>
    [Serializable]
    public struct Escort
    {
        public EnemyDefinition Enemy;
        [Min(1)] public int Count;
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

        [Tooltip("Sorted by time. A boss ignores the cap, is never culled and is not part of the target.")]
        public BossEvent[] Bosses = new BossEvent[0];

        [Tooltip("Off-screen bosses farther than this from the player are moved back to just off-screen.")]
        [Min(1f)] public float RelocationDistance = 22f;

        [Tooltip("Length of the pause after a swarm, a boss kill and each breather time.")]
        [Min(0f)] public float BreatherSeconds = 12f;
        [Range(0f, 1f)] public float BreatherFactor = 0.5f;

        [Tooltip("Extra run times (sorted) that start a breather, besides the swarms and boss kills.")]
        public float[] Breathers = new float[0];

        [Tooltip("Health multiplier for enemies spawned during each minute from 0:00; the last value holds after the table ends.")]
        public float[] HealthPerMinute = new float[0];

        [Tooltip("Contact-damage multiplier for enemies spawned during each minute; the last value holds after the table ends.")]
        public float[] DamagePerMinute = new float[0];

        [Tooltip("On top of the table above, for refilled and swarm enemies only: not for bosses, their escorts or the stage boss fight.")]
        public float[] CrowdDamagePerMinute = new float[0];

        [Tooltip("Ordinary enemies this far outside the screen's edge are removed without rewards; keep it above the spawn margin (1 plus the enemy's radius).")]
        [Min(1f)] public float DespawnMargin = 2f;

        [Tooltip("Swarm enemies that were not on screen yet, and all during the stage boss fight, are removed only farther than this from the player.")]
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
            // Enemies grow every minute, with bigger steps at the 5:00 and 10:00 boss moments (user decision, 2026-12-11;
            // growth cut by 40% after the 4b test, when the new enemy types made the run too hard).
            HealthPerMinute = new[] { 1f, 1.06f, 1.15f, 1.24f, 1.33f, 1.6f, 1.72f, 1.84f, 1.96f, 2.08f, 2.44f, 2.62f, 2.8f, 2.98f, 3.16f, 3.4f },
            DamagePerMinute = new[] { 1f, 1f, 1.03f, 1.06f, 1.09f, 1.18f, 1.21f, 1.24f, 1.27f, 1.3f, 1.39f, 1.42f, 1.45f, 1.48f, 1.51f, 1.6f },
        };
    }
}
