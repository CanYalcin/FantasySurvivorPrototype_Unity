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
    /// With outer blades configured (the Blade Halo evolution), a second ring turns at its own orbit and speed.
    /// The permanent upgrade throws a copy of every blade of the outermost ring outward now and then.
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
            public BladeSnapshot(bool active, int count, float angleRadians, float radius, float bladeRadius,
                int outerCount = 0, float outerAngleRadians = 0f, float outerRadius = 0f, float outerBladeRadius = 0f)
            {
                Active = active;
                Count = count;
                AngleRadians = angleRadians;
                Radius = radius;
                BladeRadius = bladeRadius;
                OuterCount = outerCount;
                OuterAngleRadians = outerAngleRadians;
                OuterRadius = outerRadius;
                OuterBladeRadius = outerBladeRadius;
            }

            public bool Active { get; }
            public int Count { get; }

            /// <summary>The angle of blade 0; the others follow evenly spaced.</summary>
            public float AngleRadians { get; }

            public float Radius { get; }
            public float BladeRadius { get; }

            /// <summary>The outer ring's blades (Blade Halo); 0 when there is none.</summary>
            public int OuterCount { get; }

            public float OuterAngleRadians { get; }
            public float OuterRadius { get; }
            public float OuterBladeRadius { get; }
        }

        [SerializeField, Min(0.05f), Tooltip("Seconds before the blades can hit the same enemy again.")]
        private float m_HitInterval = 0.5f;

        [Header("Thrown blades (permanent upgrade)")]
        [SerializeField, Min(0.1f), Tooltip("Seconds from one throw to the next, before Haste.")] private float m_ThrowInterval = 3f;
        [SerializeField, Min(0.1f)] private float m_ThrowSpeed = 10f;
        [SerializeField, Min(0.1f)] private float m_ThrowRange = 6f;
        [SerializeField, Min(1), Tooltip("Enemies each thrown blade hits in total.")] private int m_ThrowPierce = 3;
        [SerializeField, Min(0.01f)] private float m_ThrowRadius = 0.4f;
        [SerializeField, Min(0.1f), Tooltip("World size of a thrown blade, like the ones that orbit.")] private float m_ThrowDiameter = 0.6f;
        [SerializeField] private Sprite m_ThrowSprite;
        [SerializeField] private Color m_ThrowColor = new Color(0.85f, 0.88f, 0.95f);

        [Header("Outer ring (Blade Halo evolution)")]
        [SerializeField, Range(0, k_MaxBlades), Tooltip("Blades in a second, outer ring; 0 for none.")]
        private int m_OuterBlades;

        [SerializeField, Min(0f)] private float m_OuterDamage;
        [SerializeField, Min(0.1f), Tooltip("Orbit radius in world units.")] private float m_OuterRadius = 2.8f;
        [SerializeField, Min(0.01f), Tooltip("Each outer blade's hit radius in world units.")] private float m_OuterBladeRadius = 0.6f;
        [SerializeField, Tooltip("Negative turns the outer ring the opposite way.")] private float m_OuterDegreesPerSecond = -200f;

        [SerializeField]
        [Tooltip("Levels 1 to 5.")]
        private Level[] m_Levels =
        {
            new Level { Damage = 6f, Blades = 2, ActiveSeconds = 3f, InactiveSeconds = 2f, Radius = 1.2f, BladeRadius = 0.5f, DegreesPerSecond = 180f },
            new Level { Damage = 6f, Blades = 3, ActiveSeconds = 3f, InactiveSeconds = 2f, Radius = 1.2f, BladeRadius = 0.5f, DegreesPerSecond = 180f },
            new Level { Damage = 8f, Blades = 3, ActiveSeconds = 4f, InactiveSeconds = 1f, Radius = 1.2f, BladeRadius = 0.5f, DegreesPerSecond = 180f },
            new Level { Damage = 8f, Blades = 4, ActiveSeconds = 4f, InactiveSeconds = 1f, Radius = 1.2f, BladeRadius = 0.5f, DegreesPerSecond = 240f },
            new Level { Damage = 10f, Blades = 4, ActiveSeconds = 4f, InactiveSeconds = 0f, Radius = 1.6f, BladeRadius = 0.8f, DegreesPerSecond = 240f },
        };

        public Level GetLevel(int level) => m_Levels[Mathf.Clamp(level, 1, m_Levels.Length) - 1];

        public BladeSnapshot Snapshot(SkillInstance skill)
        {
            var s = (State)skill.State;
            return new BladeSnapshot(s.Active, s.Count, s.Angle, s.Radius, s.BladeRadius,
                s.OuterCount, s.OuterAngle, s.OuterRadius, s.OuterBladeRadius);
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
            if (m_OuterBlades > 0)
                lines.Add(new StatLine("stat.outer_ring", string.Format(c, "{0} × {1:0.#}", m_OuterBlades, m_OuterDamage)));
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
            float size = context.AreaMultiplier * (1f + context.Upgrades[UpgradeEffect.BladeSizePercent]);
            s.Radius = values.Radius * context.AreaMultiplier;
            s.BladeRadius = values.BladeRadius * size;
            s.OuterAngle = Mathf.Repeat(s.OuterAngle + m_OuterDegreesPerSecond * Mathf.Deg2Rad * deltaTime, 2f * Mathf.PI);
            s.OuterCount = m_OuterBlades;
            s.OuterRadius = m_OuterRadius * context.AreaMultiplier;
            s.OuterBladeRadius = m_OuterBladeRadius * size;
            if (!s.Active)
                return;

            Place(s.Positions, s.Count, s.Angle, s.Radius, context.PlayerPosition);
            Place(s.OuterPositions, s.OuterCount, s.OuterAngle, s.OuterRadius, context.PlayerPosition);

            float damage = values.Damage * context.DamageMultiplier;
            float outerDamage = m_OuterDamage * context.DamageMultiplier;
            if (context.Upgrades[UpgradeEffect.BladeThrow] > 0f && context.RunTime >= s.NextThrow)
            {
                s.NextThrow = context.RunTime + m_ThrowInterval * context.CooldownMultiplier;
                if (s.OuterCount > 0)
                    Throw(s.OuterPositions, s.OuterCount, outerDamage, size, skill.Record, context);
                else
                    Throw(s.Positions, s.Count, damage, size, skill.Record, context);
            }

            EnemySystem enemies = context.Enemies;
            IReadOnlyList<Enemy> active = enemies.ActiveEnemies;
            for (int e = 0; e < active.Count; e++)
            {
                Enemy enemy = active[e];
                if (!enemy.IsTargetable || (s.NextHit.TryGetValue(enemy, out float next) && context.RunTime < next))
                    continue;

                // The inner ring first: an enemy touching both rings takes the inner ring's damage, once per interval.
                float collision = enemy.CollisionRadius;
                float hit = Touches(enemy.Position, s.Positions, s.Count, s.BladeRadius + collision) ? damage
                    : Touches(enemy.Position, s.OuterPositions, s.OuterCount, s.OuterBladeRadius + collision) ? outerDamage
                    : -1f;
                if (hit < 0f)
                    continue;

                enemies.ApplyDamage(enemy, hit, context.RunTime, skill.Record);
                s.NextHit[enemy] = context.RunTime + m_HitInterval * (1f - context.Upgrades[UpgradeEffect.HitIntervalPercent]);
            }
        }

        // A copy of each blade flies straight outward; the blades themselves keep orbiting.
        private void Throw(Vector2[] blades, int count, float damage, float size, SkillRecord record, in SkillTickContext context)
        {
            float width = m_ThrowSprite != null ? m_ThrowSprite.bounds.size.x : 1f;
            for (int i = 0; i < count; i++)
            {
                context.Projectiles.Spawn(new ProjectileSpec
                {
                    Source = record,
                    Position = blades[i],
                    Velocity = (blades[i] - context.PlayerPosition).normalized * m_ThrowSpeed,
                    Radius = m_ThrowRadius * size,
                    Damage = damage,
                    Range = m_ThrowRange,
                    MaxHits = m_ThrowPierce,
                    Sprite = m_ThrowSprite,
                    Color = m_ThrowColor,
                    Size = Vector2.one * (m_ThrowDiameter * size / width),
                });
            }
        }

        private static void Place(Vector2[] positions, int count, float angle, float radius, Vector2 centre)
        {
            for (int i = 0; i < count; i++)
            {
                float a = angle + i * 2f * Mathf.PI / count;
                positions[i] = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            }
        }

        private static bool Touches(Vector2 point, Vector2[] blades, int count, float reach)
        {
            for (int i = 0; i < count; i++)
            {
                if ((point - blades[i]).sqrMagnitude <= reach * reach)
                    return true;
            }

            return false;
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
            public float NextThrow;
            public float Angle;
            public int Count;
            public float Radius;
            public float BladeRadius;
            public float OuterAngle;
            public int OuterCount;
            public float OuterRadius;
            public float OuterBladeRadius;

            [NonSerialized] public readonly Vector2[] Positions = new Vector2[k_MaxBlades];
            [NonSerialized] public readonly Vector2[] OuterPositions = new Vector2[k_MaxBlades];

            // Keys are pooled enemy instances, so the dictionary is bounded by the pool and never needs pruning. A
            // recycled enemy may inherit a next-hit time under one interval old, which is harmless.
            [NonSerialized] public readonly Dictionary<Enemy, float> NextHit = new Dictionary<Enemy, float>(128);
        }
    }
}
