using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Fireball: fires at the nearest enemy in range; each hit may burn. Higher levels add balls for the next nearest
    /// enemies and make the impact explode (TECHNICAL_DESIGN.md, Section 7.6; phase 3b-1 design).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Skills/Fireball", fileName = "FireballBehaviour")]
    public sealed class FireballBehaviour : ProjectileSkillBehaviour
    {
        /// <summary>One level's values. Prototype values, not balance decisions.</summary>
        [Serializable]
        public struct Level
        {
            [Min(0f)] public float Damage;
            [Min(0.05f), Tooltip("Seconds between volleys.")] public float Cooldown;
            [Min(1)] public int Count;
            [Range(0f, 1f), Tooltip("Chance to burn each enemy hit.")] public float BurnChance;
            [Min(0f), Tooltip("Burn damage per second.")] public float BurnDps;
            [Min(0f), Tooltip("Seconds.")] public float BurnDuration;
            [Min(0f), Tooltip("World units; 0 for no explosion.")] public float ExplosionRadius;
        }

        // The targets of the current volley; shared, because skills tick one at a time on the main thread.
        private static readonly List<Enemy> s_Targets = new List<Enemy>(8);

        [SerializeField, Min(0.1f)] private float m_Speed = 9f;
        [SerializeField, Min(0.01f)] private float m_Radius = 0.3f;
        [SerializeField, Min(0.1f), Tooltip("Enemies farther than this are not targeted.")] private float m_TargetRange = 9f;
        [SerializeField, Min(0.1f), Tooltip("A shot that misses despawns after this distance.")] private float m_ShotRange = 10f;
        [SerializeField] private Sprite m_Sprite;
        [SerializeField] private Color m_Color = new Color(1f, 0.5f, 0.15f);
        [SerializeField] private Vector2 m_Size = new Vector2(0.6f, 0.6f);

        [SerializeField]
        [Tooltip("Levels 1 to 5.")]
        private Level[] m_Levels =
        {
            new Level { Damage = 12f, Cooldown = 1.4f, Count = 1, BurnChance = 0.3f, BurnDps = 2f, BurnDuration = 3f },
            new Level { Damage = 15f, Cooldown = 1.4f, Count = 1, BurnChance = 0.3f, BurnDps = 2f, BurnDuration = 3f },
            new Level { Damage = 15f, Cooldown = 1.4f, Count = 2, BurnChance = 0.3f, BurnDps = 2f, BurnDuration = 3f },
            new Level { Damage = 15f, Cooldown = 1.4f, Count = 2, BurnChance = 0.45f, BurnDps = 3f, BurnDuration = 3f },
            new Level { Damage = 15f, Cooldown = 1.4f, Count = 2, BurnChance = 0.45f, BurnDps = 3f, BurnDuration = 3f, ExplosionRadius = 0.8f },
        };

        public Level GetLevel(int level) => m_Levels[Mathf.Clamp(level, 1, m_Levels.Length) - 1];

        public override void DescribeLevel(int level, List<StatLine> lines)
        {
            Level values = GetLevel(level);
            CultureInfo c = CultureInfo.InvariantCulture;
            lines.Clear();
            lines.Add(new StatLine("stat.damage", values.Damage.ToString("0.#", c)));
            lines.Add(new StatLine("stat.cooldown", values.Cooldown.ToString("0.0#", c) + " s"));
            lines.Add(new StatLine("stat.projectiles", values.Count.ToString(c)));
            lines.Add(new StatLine("stat.burn", string.Format(c, "{0:0}% ({1:0.#}/s, {2:0.#} s)", values.BurnChance * 100f, values.BurnDps, values.BurnDuration)));
            if (values.ExplosionRadius > 0f)
                lines.Add(new StatLine("stat.explosion", values.ExplosionRadius.ToString("0.#", c)));
        }

        protected override float Cooldown(int level) => GetLevel(level).Cooldown;

        protected override bool Fire(int level, in SkillTickContext context)
        {
            IReadOnlyList<Enemy> enemies = context.Enemies.ActiveEnemies;
            Enemy first = SkillTargeting.Nearest(enemies, context.PlayerPosition, m_TargetRange);
            if (first == null)
                return false;

            Level values = GetLevel(level);
            for (int i = 0; i < values.Count; i++)
            {
                // Each ball takes the nearest enemy left; with fewer enemies than balls, the rest go at the nearest.
                Enemy target = SkillTargeting.Nearest(enemies, context.PlayerPosition, m_TargetRange, s_Targets) ?? first;
                s_Targets.Add(target);
                Vector2 direction = DirectionTo(context.PlayerPosition, target.Position, context.Facing);
                context.Projectiles.Spawn(new ProjectileSpec
                {
                    Source = context.Record,
                    Position = context.PlayerPosition,
                    Velocity = direction * m_Speed,
                    Radius = m_Radius * context.AreaMultiplier,
                    Damage = values.Damage * context.DamageMultiplier,
                    Range = m_ShotRange,
                    MaxHits = 1,
                    BurnChance = values.BurnChance + context.Upgrades[UpgradeEffect.BurnChancePercent],
                    BurnDps = values.BurnDps * context.DamageMultiplier * (1f + context.Upgrades[UpgradeEffect.BurnDamagePercent]),
                    BurnDuration = values.BurnDuration,
                    ExplosionRadius = (values.ExplosionRadius + context.Upgrades[UpgradeEffect.BlastRadius]) * context.AreaMultiplier,
                    Sprite = m_Sprite,
                    Color = m_Color,
                    Size = m_Size * context.AreaMultiplier,
                });
            }

            s_Targets.Clear();
            return true;
        }
    }
}
