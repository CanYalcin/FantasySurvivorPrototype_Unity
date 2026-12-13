using System;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// What a running <see cref="BossAttack"/> needs to remember, kept in the boss's own state because attack assets are
    /// shared (TECHNICAL_DESIGN.md, Section 7.4). Each attack uses the fields it needs.
    /// </summary>
    [Serializable]
    public sealed class BossAttackState
    {
        public BossAttackState()
        {
        }

        /// <param name="random">The boss's random source; the boss behaviour sets it, tests pass their own.</param>
        public BossAttackState(System.Random random, bool isLowHealth = false)
        {
            Random = random;
            IsLowHealth = isLowHealth;
        }

        public float EndTime;
        public float NextTime;
        public int Count;
        public Vector2 Direction;
        public Vector2 Target;
        public float Remaining;

        /// <summary>Attacks this boss has begun, the running one included.</summary>
        public int Casts { get; internal set; }

        public bool IsLowHealth { get; internal set; }

        /// <summary>The boss's own random source, for attacks that scatter.</summary>
        public System.Random Random { get; internal set; }

        internal void Reset()
        {
            EndTime = 0f;
            NextTime = 0f;
            Count = 0;
            Direction = Vector2.zero;
            Target = Vector2.zero;
            Remaining = 0f;
        }
    }
}
