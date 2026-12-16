using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Gale Blade: on its cooldown, always fires a wind blade along the facing direction that pierces several enemies and
    /// widens as it flies; from level 4 a second blade flies backwards, and the Tempest evolution fires all four ways (TECHNICAL_DESIGN.md, Section 7.6; phase 3b-1 design).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Skills/Gale Blade", fileName = "GaleBladeBehaviour")]
    public sealed class GaleBladeBehaviour : ProjectileSkillBehaviour
    {
        /// <summary>One level's values. Prototype values, not balance decisions.</summary>
        [Serializable]
        public struct Level
        {
            [Min(0f)] public float Damage;
            [Min(0.05f), Tooltip("Seconds between blades.")] public float Cooldown;
            [Min(1), Tooltip("Enemies each blade hits in total.")] public int Pierce;
            [Range(1, 4), Tooltip("1 forward, 2 forward and backward, 4 all four ways (Tempest).")] public int Directions;
        }

        [SerializeField, Min(0.1f)] private float m_Speed = 10f;
        [SerializeField, Min(0.01f)] private float m_Radius = 0.5f;
        [SerializeField, Min(0.1f)] private float m_Range = 8f;
        [SerializeField, Min(0f), Tooltip("How much wider the blade is at the end of its range: 0.5 is half again as wide.")] private float m_Growth = 0.5f;
        [SerializeField] private Sprite m_Sprite;
        [SerializeField] private Color m_Color = new Color(1f, 1f, 1f, 0.85f);
        [SerializeField, Tooltip("x along the direction of travel; a thin, wide crescent.")] private Vector2 m_Size = new Vector2(0.35f, 1.2f);

        [SerializeField]
        [Tooltip("Levels 1 to 5.")]
        private Level[] m_Levels =
        {
            new Level { Damage = 10f, Cooldown = 1.5f, Pierce = 3, Directions = 1 },
            new Level { Damage = 10f, Cooldown = 1.5f, Pierce = 5, Directions = 1 },
            new Level { Damage = 14f, Cooldown = 1.5f, Pierce = 5, Directions = 1 },
            new Level { Damage = 14f, Cooldown = 1.5f, Pierce = 5, Directions = 2 },
            new Level { Damage = 18f, Cooldown = 1.5f, Pierce = 8, Directions = 2 },
        };

        public Level GetLevel(int level) => m_Levels[Mathf.Clamp(level, 1, m_Levels.Length) - 1];

        public override void DescribeLevel(int level, List<StatLine> lines)
        {
            Level values = GetLevel(level);
            CultureInfo c = CultureInfo.InvariantCulture;
            lines.Clear();
            lines.Add(new StatLine("stat.damage", values.Damage.ToString("0.#", c)));
            lines.Add(new StatLine("stat.cooldown", values.Cooldown.ToString("0.0#", c) + " s"));
            lines.Add(new StatLine("stat.pierce", values.Pierce.ToString(c)));
            lines.Add(new StatLine("stat.projectiles", values.Directions.ToString(c)));
            lines.Add(new StatLine("stat.range", m_Range.ToString("0.#", c)));
        }

        protected override float Cooldown(int level) => GetLevel(level).Cooldown;

        protected override bool Fire(int level, in SkillTickContext context)
        {
            Level values = GetLevel(level);
            Vector2 facing = context.Facing.sqrMagnitude > 1e-8f ? context.Facing.normalized : Vector2.right;
            Launch(values, facing, context);
            if (values.Directions >= 2)
                Launch(values, -facing, context);
            if (values.Directions >= 4)
            {
                var side = new Vector2(-facing.y, facing.x);
                Launch(values, side, context);
                Launch(values, -side, context);
            }
            return true;
        }

        private void Launch(Level values, Vector2 direction, in SkillTickContext context)
        {
            context.Projectiles.Spawn(new ProjectileSpec
            {
                Source = context.Record,
                Position = context.PlayerPosition,
                Velocity = direction * m_Speed,
                Radius = m_Radius * context.AreaMultiplier,
                Damage = values.Damage * context.DamageMultiplier,
                Range = m_Range * (1f + context.Upgrades[UpgradeEffect.RangePercent]),
                Growth = m_Growth,
                MaxHits = values.Pierce + Mathf.RoundToInt(context.Upgrades[UpgradeEffect.Pierce]),
                Returns = context.Upgrades[UpgradeEffect.Boomerang] > 0f,
                Sprite = m_Sprite,
                Color = m_Color,
                Size = m_Size * context.AreaMultiplier,
            });
        }
    }
}
