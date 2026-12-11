using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The warrior's basic attack: on its cooldown, a melee arc toward the facing direction stays active for a short
    /// window, and every living enemy whose centre is inside it during that window is hit once per swing
    /// (TECHNICAL_DESIGN.md, Sections 7.6 and 9.1). No knockback.
    /// </summary>
    /// <remarks>
    /// The direction is locked when the swing starts; the arc follows the player's position while active. The active
    /// window matches the swing visual, so an enemy that walks into the visible arc is hit. It swings even when no
    /// enemy is inside, so the rhythm stays readable. At most one swing per tick: after a long frame the next swing is
    /// scheduled from now, without catch-up swings. With a wave damage above 0 (the Blade Wave evolution),
    /// each swing also launches a wave that hits every enemy it touches within its range.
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

        [Header("Wave (Blade Wave evolution)")]
        [SerializeField, Min(0f), Tooltip("Damage of the wave each swing launches; 0 launches none.")]
        private float m_WaveDamage;

        [SerializeField, Min(0.1f), Tooltip("World units per second.")]
        private float m_WaveSpeed = 12f;

        [SerializeField, Min(0.01f), Tooltip("Hit radius in world units; grows with Expanse.")]
        private float m_WaveRadius = 0.6f;

        [SerializeField, Min(0.1f), Tooltip("World units the wave travels; Expanse does not change it.")]
        private float m_WaveRange = 8f;

        [SerializeField] private Sprite m_WaveSprite;
        [SerializeField] private Color m_WaveColor = new Color(0.85f, 0.9f, 1f, 0.8f);
        [SerializeField, Tooltip("x along the direction of travel.")] private Vector2 m_WaveSize = new Vector2(0.5f, 1.4f);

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

        public override void DescribeLevel(int level, List<StatLine> lines)
        {
            Level values = GetLevel(level);
            lines.Clear();
            lines.Add(new StatLine("stat.damage", values.Damage.ToString("0.#", CultureInfo.InvariantCulture)));
            lines.Add(new StatLine("stat.cooldown", values.Cooldown.ToString("0.0#", CultureInfo.InvariantCulture) + " s"));
            lines.Add(new StatLine("stat.reach", values.Reach.ToString("0.#", CultureInfo.InvariantCulture)));
            lines.Add(new StatLine("stat.angle", values.AngleDegrees.ToString("0", CultureInfo.InvariantCulture) + "°"));
            if (m_WaveDamage > 0f)
                lines.Add(new StatLine("stat.wave", m_WaveDamage.ToString("0.#", CultureInfo.InvariantCulture)));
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
                arc.Direction = context.Facing;
                arc.Hit.Clear();
                skill.RaiseActivated(arc.Direction, level.Reach * context.AreaMultiplier, level.AngleDegrees, m_ActiveSeconds);
                LaunchWave(arc.Direction, context);
            }
            else if (context.RunTime >= arc.ActiveUntil)
            {
                return;
            }

            float cosHalfAngle = Mathf.Cos(level.AngleDegrees * 0.5f * Mathf.Deg2Rad);
            EnemySystem enemies = context.Enemies;
            IReadOnlyList<Enemy> active = enemies.ActiveEnemies;
            for (int i = 0; i < active.Count; i++)
            {
                Enemy enemy = active[i];
                if (enemy.IsDead || arc.Hit.Contains(enemy))
                    continue;

                if (ArcRules.Contains(context.PlayerPosition, arc.Direction, level.Reach * context.AreaMultiplier, cosHalfAngle, enemy.Position))
                {
                    enemies.ApplyDamage(enemy, level.Damage * context.DamageMultiplier, context.RunTime);
                    arc.Hit.Add(enemy);
                }
            }
        }

        // The wave hits every enemy it touches within its range, each once.
        private void LaunchWave(Vector2 direction, in SkillTickContext context)
        {
            if (m_WaveDamage <= 0f || context.Projectiles == null)
                return;

            context.Projectiles.Spawn(new ProjectileSpec
            {
                Position = context.PlayerPosition,
                Velocity = direction * m_WaveSpeed,
                Radius = m_WaveRadius * context.AreaMultiplier,
                Damage = m_WaveDamage * context.DamageMultiplier,
                Range = m_WaveRange,
                MaxHits = int.MaxValue,
                Sprite = m_WaveSprite,
                Color = m_WaveColor,
                Size = m_WaveSize * context.AreaMultiplier,
            });
        }

        [Serializable]
        private sealed class State : SkillBehaviourState
        {
            public float NextSwingTime;
            public float ActiveUntil = -1f;
            public Vector2 Direction;

            // Enemies hit by the current swing; reused across swings, so swinging allocates nothing once warmed up.
            // shortcut: a pooled enemy that dies and respawns within one active window is not hit again by that swing; harmless at 0.25 s.
            [NonSerialized] public readonly HashSet<Enemy> Hit = new HashSet<Enemy>();
        }
    }
}
