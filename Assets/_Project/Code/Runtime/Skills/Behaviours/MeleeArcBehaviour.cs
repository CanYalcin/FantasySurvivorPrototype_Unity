using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The warrior's basic attack: on its cooldown, a melee arc toward the facing direction stays active for a short
    /// window, and every living enemy whose edge reaches into it during that window is hit once per swing
    /// (TECHNICAL_DESIGN.md, Sections 7.6 and 9.1). No knockback.
    /// </summary>
    /// <remarks>
    /// The direction is locked when the swing starts; the arc follows the player's position while active. The active
    /// window matches the swing visual, so an enemy that walks into the visible arc is hit. It swings even when no
    /// enemy is inside, so the rhythm stays readable. At most one swing per tick: after a long frame the next swing is
    /// scheduled from now, without catch-up swings. With the alternate option (the Twin Slash evolution),
    /// every other swing goes backward.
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

        [SerializeField, Min(0f)]
        [Tooltip("Seconds the arc stays active after a swing starts; the swing visual lasts as long.")]
        private float m_ActiveSeconds = 0.25f;

        [SerializeField]
        [Tooltip("Swing forward, then backward, in turn (the Twin Slash evolution).")]
        private bool m_AlternateDirection;

        [SerializeField]
        [Tooltip("Levels 1 to 5.")]
        private Level[] m_Levels =
        {
            new Level { Damage = 10f, Cooldown = 1.2f, Reach = 1.6f, AngleDegrees = 120f },
            new Level { Damage = 10f, Cooldown = 1.2f, Reach = 1.6f, AngleDegrees = 120f },
            new Level { Damage = 10f, Cooldown = 1.2f, Reach = 1.6f, AngleDegrees = 120f },
            new Level { Damage = 10f, Cooldown = 1.2f, Reach = 1.6f, AngleDegrees = 120f },
            new Level { Damage = 10f, Cooldown = 1.2f, Reach = 1.6f, AngleDegrees = 120f },
        };

        /// <summary>The values of a level, clamped to the table (1 to its length).</summary>
        public Level GetLevel(int level)
        {
            return m_Levels[Mathf.Clamp(level, 1, m_Levels.Length) - 1];
        }

        public override void DescribeLevel(int level, List<StatLine> lines)
        {
            Level values = GetLevel(level);
            lines.Clear();
            lines.Add(new StatLine("stat.damage", values.Damage.ToString("0.#", CultureInfo.InvariantCulture)));
            lines.Add(new StatLine("stat.cooldown", values.Cooldown.ToString("0.0#", CultureInfo.InvariantCulture) + " s"));
            lines.Add(new StatLine("stat.reach", values.Reach.ToString("0.#", CultureInfo.InvariantCulture)));
            lines.Add(new StatLine("stat.angle", values.AngleDegrees.ToString("0", CultureInfo.InvariantCulture) + "°"));
        }

        public override SkillBehaviourState CreateState()
        {
            return new State();
        }

        public override void Tick(SkillInstance skill, SkillBehaviourState state, in SkillTickContext context, float deltaTime)
        {
            var arc = (State)state;
            Level level = GetLevel(skill.Level);

            if (context.RunTime >= arc.NextSwingTime)
            {
                arc.NextSwingTime = context.RunTime + level.Cooldown * context.CooldownMultiplier;
                arc.ActiveUntil = context.RunTime + m_ActiveSeconds;
                // Twin Slash turns every other swing backward.
                arc.Direction = m_AlternateDirection && arc.Swings % 2 == 1 ? -context.Facing : context.Facing;
                arc.Swings++;
                int circleEvery = Mathf.RoundToInt(context.Upgrades[UpgradeEffect.FullCircle]);
                arc.AngleDegrees = circleEvery > 0 && arc.Swings % circleEvery == 0
                    ? 360f
                    : Mathf.Min(360f, level.AngleDegrees + context.Upgrades[UpgradeEffect.SwingAngle]);
                arc.Hit.Clear();
                skill.RaiseActivated(arc.Direction, level.Reach * context.AreaMultiplier, arc.AngleDegrees, m_ActiveSeconds);
            }
            else if (context.RunTime >= arc.ActiveUntil)
            {
                return;
            }

            float cosHalfAngle = Mathf.Cos(arc.AngleDegrees * 0.5f * Mathf.Deg2Rad);
            EnemySystem enemies = context.Enemies;
            IReadOnlyList<Enemy> active = enemies.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                Enemy enemy = active[i];
                if (!enemy.IsTargetable || arc.Hit.Contains(enemy))
                    continue;

                if (ArcRules.Contains(context.PlayerPosition, arc.Direction, level.Reach * context.AreaMultiplier, cosHalfAngle,
                        enemy.Position, enemy.CollisionRadius))
                {
                    enemies.ApplyDamage(enemy, level.Damage * context.DamageMultiplier, context.RunTime, skill.Record);
                    arc.Hit.Add(enemy);
                }
            }
        }

        [Serializable]
        private sealed class State : SkillBehaviourState
        {
            public float NextSwingTime;
            public float ActiveUntil = -1f;
            public Vector2 Direction;
            public float AngleDegrees;
            public int Swings;

            // Enemies hit by the current swing; reused across swings, so swinging allocates nothing once warmed up.
            // shortcut: a pooled enemy that dies and respawns within one active window is not hit again by that swing; harmless at 0.25 s.
            [NonSerialized] public readonly HashSet<Enemy> Hit = new HashSet<Enemy>();
        }
    }
}
