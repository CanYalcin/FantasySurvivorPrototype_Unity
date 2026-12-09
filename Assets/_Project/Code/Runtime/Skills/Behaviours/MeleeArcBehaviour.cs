using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The warrior's basic attack: on its cooldown, a melee arc toward the facing direction damages every living enemy
    /// whose centre lies inside it (TECHNICAL_DESIGN.md, Sections 7.6 and 9.1). No knockback.
    /// </summary>
    /// <remarks>
    /// It swings even when no enemy is inside, so the rhythm stays readable. At most one swing per tick: after a long
    /// frame the next swing is scheduled from now, without catch-up swings. Only Level 1 is used in this slice.
    /// </remarks>
    [CreateAssetMenu(menuName = "Game/Skills/Melee Arc", fileName = "MeleeArcBehaviour")]
    public sealed class MeleeArcBehaviour : SkillTickBehaviour
    {
        /// <summary>One level's values. Prototype values, not balance decisions.</summary>
        [Serializable]
        public struct Level : IEquatable<Level>
        {
            [Min(0f)] public float Damage;
            [Min(0.05f), Tooltip("Seconds between swings.")] public float Cooldown;
            [Min(0.1f), Tooltip("World units.")] public float Reach;
            [Range(1f, 360f)] public float AngleDegrees;

            // Typed, so callers that compare every frame (the developer panel) do not box.
            public bool Equals(Level other)
            {
                return Damage == other.Damage && Cooldown == other.Cooldown && Reach == other.Reach && AngleDegrees == other.AngleDegrees;
            }

            public override bool Equals(object obj) => obj is Level other && Equals(other);

            public override int GetHashCode() => HashCode.Combine(Damage, Cooldown, Reach, AngleDegrees);
        }

        [SerializeField]
        [Tooltip("Levels 1 to 5.")]
        private Level[] m_Levels =
        {
            new Level { Damage = 10f, Cooldown = 1.2f, Reach = 2f, AngleDegrees = 120f },
            new Level { Damage = 10f, Cooldown = 1.2f, Reach = 2f, AngleDegrees = 120f },
            new Level { Damage = 10f, Cooldown = 1.2f, Reach = 2f, AngleDegrees = 120f },
            new Level { Damage = 10f, Cooldown = 1.2f, Reach = 2f, AngleDegrees = 120f },
            new Level { Damage = 10f, Cooldown = 1.2f, Reach = 2f, AngleDegrees = 120f },
        };

        /// <summary>The values of a level, clamped to the table (1 to its length).</summary>
        public Level GetLevel(int level)
        {
            return m_Levels[Mathf.Clamp(level, 1, m_Levels.Length) - 1];
        }

        public override SkillBehaviourState CreateState()
        {
            return new State();
        }

        public override void Tick(SkillInstance skill, SkillBehaviourState state, in SkillTickContext context, float deltaTime)
        {
            var arc = (State)state;
            if (context.RunTime < arc.NextSwingTime)
                return;

            Level level = GetLevel(skill.Level);
            float cosHalfAngle = Mathf.Cos(level.AngleDegrees * 0.5f * Mathf.Deg2Rad);
            EnemySystem enemies = context.Enemies;
            IReadOnlyList<Enemy> active = enemies.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                Enemy enemy = active[i];
                if (!enemy.IsDead && ArcRules.Contains(context.PlayerPosition, context.Facing, level.Reach, cosHalfAngle, enemy.Position))
                    enemies.ApplyDamage(enemy, level.Damage, context.RunTime);
            }

            arc.NextSwingTime = context.RunTime + level.Cooldown;
            skill.RaiseActivated(context.Facing, level.Reach, level.AngleDegrees);
        }

        [Serializable]
        private sealed class State : SkillBehaviourState
        {
            public float NextSwingTime;
        }
    }
}
