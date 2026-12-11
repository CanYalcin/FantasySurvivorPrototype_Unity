using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Orbiting Blades: blades circle the player and hit what they touch, each enemy at most once per hit interval.
    /// They run in an active / inactive cycle that grows to always active at level 5 (TECHNICAL_DESIGN.md, Section
    /// 7.6; phase 3b-2 design, Section 7.3).
    /// </summary>
    /// <remarks>
    /// The blades start active when acquired. A level change applies count, damage, radius and speed at once, and the
    /// phase durations from the next phase change. Haste shortens the inactive time; Expanse scales the orbit and blades.
    /// At level 5 the orbit and the blades grow together, so the blades still reach enemies stopped against the player.
    /// </remarks>
    [CreateAssetMenu(menuName = "Game/Skills/Orbiting Blades", fileName = "OrbitingBladesBehaviour")]
    public sealed class OrbitingBladesBehaviour : SkillTickBehaviour
    {
        private const int k_MaxBlades = 8;

        /// <summary>One level's values. Prototype values, not balance decisions.</summary>
        [Serializable]
        public struct Level
        {
            [Min(0f)] public float Damage;
            [Range(1, k_MaxBlades)] public int Blades;
            [Min(0.1f), Tooltip("Seconds the blades spin.")] public float ActiveSeconds;
            [Min(0f), Tooltip("Seconds the blades are gone; 0 keeps them always active.")] public float InactiveSeconds;
            [Min(0.1f), Tooltip("Orbit radius in world units.")] public float Radius;
            [Min(0.01f), Tooltip("Each blade's hit radius in world units; orbit minus blade must stay near 1 so enemies stopped against the player stay in reach.")] public float BladeRadius;
            [Min(0f)] public float DegreesPerSecond;
        }

        /// <summary>Where the blades are, for the view and tests; radii include Expanse from the last tick.</summary>
        public readonly struct BladeSnapshot
        {
            public BladeSnapshot(bool active, int count, float angleRadians, float radius, float bladeRadius)
            {
                Active = active;
                Count = count;
                AngleRadians = angleRadians;
                Radius = radius;
                BladeRadius = bladeRadius;
            }

            public bool Active { get; }
            public int Count { get; }

            /// <summary>The angle of blade 0; the others follow evenly spaced.</summary>
            public float AngleRadians { get; }

            public float Radius { get; }
            public float BladeRadius { get; }
        }

        [SerializeField, Min(0.05f), Tooltip("Seconds before the blades can hit the same enemy again.")]
        private float m_HitInterval = 0.5f;

        [SerializeField]
        [Tooltip("Levels 1 to 5.")]
        private Level[] m_Levels =
        {
            new Level { Damage = 6f, Blades = 2, ActiveSeconds = 3f, InactiveSeconds = 2f, Radius = 1.4f, BladeRadius = 0.5f, DegreesPerSecond = 180f },
            new Level { Damage = 6f, Blades = 3, ActiveSeconds = 3f, InactiveSeconds = 2f, Radius = 1.4f, BladeRadius = 0.5f, DegreesPerSecond = 180f },
            new Level { Damage = 8f, Blades = 3, ActiveSeconds = 4f, InactiveSeconds = 1f, Radius = 1.4f, BladeRadius = 0.5f, DegreesPerSecond = 180f },
            new Level { Damage = 8f, Blades = 4, ActiveSeconds = 4f, InactiveSeconds = 1f, Radius = 1.4f, BladeRadius = 0.5f, DegreesPerSecond = 240f },
            new Level { Damage = 10f, Blades = 4, ActiveSeconds = 4f, InactiveSeconds = 0f, Radius = 1.8f, BladeRadius = 0.85f, DegreesPerSecond = 240f },
        };

        public Level GetLevel(int level) => m_Levels[Mathf.Clamp(level, 1, m_Levels.Length) - 1];

        public BladeSnapshot Snapshot(SkillInstance skill)
        {
            var s = (State)skill.State;
            return new BladeSnapshot(s.Active, s.Count, s.Angle, s.Radius, s.BladeRadius);
        }

        public override void DescribeLevel(int level, List<StatLine> lines)
        {
            Level values = GetLevel(level);
            CultureInfo c = CultureInfo.InvariantCulture;
            lines.Clear();
            lines.Add(new StatLine("stat.damage", values.Damage.ToString("0.#", c)));
            lines.Add(new StatLine("stat.blades", values.Blades.ToString(c)));
            lines.Add(new StatLine("stat.radius", values.Radius.ToString("0.#", c)));
            if (values.InactiveSeconds > 0f)
                lines.Add(new StatLine("stat.active", string.Format(c, "{0:0.#} s / {1:0.#} s", values.ActiveSeconds, values.InactiveSeconds)));
            else
                lines.Add(new StatLine("stat.always_active", string.Empty));
        }

        public override SkillBehaviourState CreateState()
        {
            return new State();
        }

        public override void Tick(SkillInstance skill, SkillBehaviourState state, in SkillTickContext context, float deltaTime)
        {
            var s = (State)state;
            Level values = GetLevel(skill.Level);
            UpdatePhase(s, values, context);

            s.Angle = Mathf.Repeat(s.Angle + values.DegreesPerSecond * Mathf.Deg2Rad * deltaTime, 2f * Mathf.PI);
            s.Count = Mathf.Clamp(values.Blades, 1, k_MaxBlades);
            s.Radius = values.Radius * context.AreaMultiplier;
            s.BladeRadius = values.BladeRadius * context.AreaMultiplier;
            if (!s.Active)
                return;

            for (int i = 0; i < s.Count; i++)
            {
                float angle = s.Angle + i * 2f * Mathf.PI / s.Count;
                s.Positions[i] = context.PlayerPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * s.Radius;
            }

            float damage = values.Damage * context.DamageMultiplier;
            EnemySystem enemies = context.Enemies;
            IReadOnlyList<Enemy> active = enemies.ActiveEnemies;
            for (int e = 0; e < active.Count; e++)
            {
                Enemy enemy = active[e];
                if (enemy.IsDead || (s.NextHit.TryGetValue(enemy, out float next) && context.RunTime < next))
                    continue;

                float reach = s.BladeRadius + enemy.Definition.CollisionRadius;
                for (int i = 0; i < s.Count; i++)
                {
                    if ((enemy.Position - s.Positions[i]).sqrMagnitude > reach * reach)
                        continue;

                    enemies.ApplyDamage(enemy, damage, context.RunTime);
                    s.NextHit[enemy] = context.RunTime + m_HitInterval;
                    break;
                }
            }
        }

        private static void UpdatePhase(State s, Level values, in SkillTickContext context)
        {
            if (!s.Started)
            {
                s.Started = true;
                s.Active = true;
                s.PhaseEndTime = context.RunTime + values.ActiveSeconds;
            }
            else if (values.InactiveSeconds <= 0f)
            {
                s.Active = true;
            }
            else if (context.RunTime >= s.PhaseEndTime)
            {
                s.Active = !s.Active;
                s.PhaseEndTime = context.RunTime + (s.Active ? values.ActiveSeconds : values.InactiveSeconds * context.CooldownMultiplier);
            }
        }

        [Serializable]
        private sealed class State : SkillBehaviourState
        {
            public bool Started;
            public bool Active;
            public float PhaseEndTime;
            public float Angle;
            public int Count;
            public float Radius;
            public float BladeRadius;

            [NonSerialized] public readonly Vector2[] Positions = new Vector2[k_MaxBlades];

            // Keys are pooled enemy instances, so the dictionary is bounded by the pool and never needs pruning. A
            // recycled enemy may inherit a next-hit time under one interval old, which is harmless.
            [NonSerialized] public readonly Dictionary<Enemy, float> NextHit = new Dictionary<Enemy, float>(128);
        }
    }
}
