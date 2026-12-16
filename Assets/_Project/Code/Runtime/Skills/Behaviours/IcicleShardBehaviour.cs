using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Icicle Shard: fires shards at distinct random enemies in range, repeating targets only when there are fewer
    /// enemies than shards; each hit slows, and one shard of a Frost Storm volley leaves an ice pit (TECHNICAL_DESIGN.md, Section 7.6; phase 3b-1 design).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Skills/Icicle Shard", fileName = "IcicleShardBehaviour")]
    public sealed class IcicleShardBehaviour : ProjectileSkillBehaviour
    {
        /// <summary>One level's values. Prototype values, not balance decisions.</summary>
        [Serializable]
        public struct Level
        {
            [Min(0f)] public float Damage;
            [Min(0.05f), Tooltip("Seconds between volleys.")] public float Cooldown;
            [Min(1)] public int Count;
            [Range(0f, 1f), Tooltip("Fraction of move speed removed.")] public float SlowFactor;
            [Min(0f), Tooltip("Seconds.")] public float SlowDuration;
        }

        // Candidate targets of the current volley; shared, because skills tick one at a time on the main thread.
        private static readonly List<Enemy> s_Targets = new List<Enemy>(64);

        [SerializeField, Min(0.1f)] private float m_Speed = 11f;
        [SerializeField, Min(0.01f)] private float m_Radius = 0.2f;
        [SerializeField, Min(0.1f), Tooltip("Enemies farther than this are not targeted.")] private float m_TargetRange = 9f;
        [SerializeField, Min(0.1f), Tooltip("A shot that misses despawns after this distance.")] private float m_ShotRange = 10f;
        [SerializeField] private Sprite m_Sprite;
        [SerializeField] private Color m_Color = new Color(0.7f, 0.9f, 1f);
        [SerializeField] private Vector2 m_Size = new Vector2(0.5f, 0.25f);

        [Header("Ice pits (Frost Storm evolution)")]
        [SerializeField, Min(0f), Tooltip("World units; 0 for no pits. One shard of a volley leaves one.")] private float m_PitRadius;
        [SerializeField, Min(0.1f)] private float m_PitSeconds = 2.5f;

        [SerializeField]
        [Tooltip("Levels 1 to 5.")]
        private Level[] m_Levels =
        {
            new Level { Damage = 6f, Cooldown = 1.6f, Count = 2, SlowFactor = 0.3f, SlowDuration = 1.5f },
            new Level { Damage = 6f, Cooldown = 1.6f, Count = 3, SlowFactor = 0.3f, SlowDuration = 1.5f },
            new Level { Damage = 6f, Cooldown = 1.6f, Count = 3, SlowFactor = 0.4f, SlowDuration = 2f },
            new Level { Damage = 9f, Cooldown = 1.6f, Count = 3, SlowFactor = 0.4f, SlowDuration = 2f },
            new Level { Damage = 9f, Cooldown = 1.6f, Count = 4, SlowFactor = 0.4f, SlowDuration = 2f },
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
            lines.Add(new StatLine("stat.slow", string.Format(c, "{0:0}% ({1:0.#} s)", values.SlowFactor * 100f, values.SlowDuration)));
            if (m_PitRadius > 0f)
                lines.Add(new StatLine("stat.ice_pit", string.Format(c, "{0:0.#} ({1:0.#} s)", m_PitRadius, m_PitSeconds)));
        }

        protected override float Cooldown(int level) => GetLevel(level).Cooldown;

        protected override bool Fire(int level, in SkillTickContext context)
        {
            int available = SkillTargeting.InRange(context.Enemies.ActiveEnemies, context.PlayerPosition, m_TargetRange, s_Targets);
            if (available == 0)
                return false;

            Level values = GetLevel(level);
            System.Random random = context.Random;
            int count = values.Count + Mathf.RoundToInt(context.Upgrades[UpgradeEffect.ExtraProjectiles]);
            for (int i = 0; i < count; i++)
            {
                Enemy target;
                if (i < available)
                {
                    // Partial Fisher–Yates: the first picks are distinct.
                    int j = random.Next(i, available);
                    (s_Targets[i], s_Targets[j]) = (s_Targets[j], s_Targets[i]);
                    target = s_Targets[i];
                }
                else
                {
                    target = s_Targets[random.Next(available)];
                }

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
                    SlowFactor = values.SlowFactor + context.Upgrades[UpgradeEffect.SlowPercent],
                    SlowDuration = values.SlowDuration + context.Upgrades[UpgradeEffect.SlowSeconds],
                    PitRadius = i == 0 ? m_PitRadius * context.AreaMultiplier : 0f, // a pit per shard covered half the screen
                    PitSeconds = m_PitSeconds,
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
