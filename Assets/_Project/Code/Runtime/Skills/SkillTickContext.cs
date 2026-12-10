using UnityEngine;

namespace Game.Runtime
{
    /// <summary>What a skill behaviour may read during tick step 4 (TECHNICAL_DESIGN.md, Sections 6 and 7.6).</summary>
    /// <remarks>Damage to enemies goes through <see cref="EnemySystem.ApplyDamage"/>.</remarks>
    public readonly struct SkillTickContext
    {
        public SkillTickContext(Vector2 playerPosition, Vector2 facing, EnemySystem enemies, float runTime, float damageMultiplier = 1f)
        {
            PlayerPosition = playerPosition;
            Facing = facing;
            Enemies = enemies;
            RunTime = runTime;
            DamageMultiplier = damageMultiplier;
        }

        public Vector2 PlayerPosition { get; }

        /// <summary>The player's current or last movement direction, unit length.</summary>
        public Vector2 Facing { get; }

        public EnemySystem Enemies { get; }
        public float RunTime { get; }

        /// <summary>The player's damage multiplier from passives; skills scale their damage by it.</summary>
        public float DamageMultiplier { get; }
    }
}
