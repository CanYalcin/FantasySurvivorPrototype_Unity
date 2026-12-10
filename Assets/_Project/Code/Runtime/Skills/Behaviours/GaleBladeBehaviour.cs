using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Gale Blade: on its cooldown, always fires a wind blade along the facing direction that pierces several enemies;
    /// from level 4 a second blade flies backwards (TECHNICAL_DESIGN.md, Section 7.6; phase 3b-1 design).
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
            [Tooltip("Also fire a blade backwards.")] public bool Backward;
        }

        [SerializeField, Min(0.1f)] private float m_Speed = 10f;
        [SerializeField, Min(0.01f)] private float m_Radius = 0.5f;
        [SerializeField, Min(0.1f)] private float m_Range = 8f;
        [SerializeField] private Sprite m_Sprite;
        [SerializeField] private Color m_Color = new Color(1f, 1f, 1f, 0.85f);
        [SerializeField, Tooltip("x along the direction of travel; a thin, wide crescent.")] private Vector2 m_Size = new Vector2(0.35f, 1.2f);

        [SerializeField]
        [Tooltip("Levels 1 to 5.")]
        private Level[] m_Levels =
        {
            new Level { Damage = 10f, Cooldown = 1.5f, Pierce = 3 },
            new Level { Damage = 10f, Cooldown = 1.5f, Pierce = 5 },
            new Level { Damage = 14f, Cooldown = 1.5f, Pierce = 5 },
            new Level { Damage = 14f, Cooldown = 1.5f, Pierce = 5, Backward = true },
            new Level { Damage = 18f, Cooldown = 1.5f, Pierce = 8, Backward = true },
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
            lines.Add(new StatLine("stat.projectiles", values.Backward ? "2" : "1"));
            lines.Add(new StatLine("stat.range", m_Range.ToString("0.#", c)));
        }

        protected override float Cooldown(int level) => GetLevel(level).Cooldown;

        protected override bool Fire(int level, in SkillTickContext context)
        {
            Level values = GetLevel(level);
            Vector2 facing = context.Facing.sqrMagnitude > 1e-8f ? context.Facing.normalized : Vector2.right;
            Launch(values, facing, context);
            if (values.Backward)
                Launch(values, -facing, context);
            return true;
        }

        private void Launch(Level values, Vector2 direction, in SkillTickContext context)
        {
            context.Projectiles.Spawn(new ProjectileSpec
            {
                Position = context.PlayerPosition,
                Velocity = direction * m_Speed,
                Radius = m_Radius * context.AreaMultiplier,
                Damage = values.Damage * context.DamageMultiplier,
                Range = m_Range,
                MaxHits = values.Pierce,
                Sprite = m_Sprite,
                Color = m_Color,
                Size = m_Size * context.AreaMultiplier,
            });
        }
    }
}
