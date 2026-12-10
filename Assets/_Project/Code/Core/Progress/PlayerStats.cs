using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// The player's derived stats: base values scaled by passive levels (TECHNICAL_DESIGN.md, Section 7.2).
    /// </summary>
    /// <remarks>
    /// Deliberately minimal, not a modifier framework: four explicit stats, each <c>base × (1 + Σ bonus × level)</c>,
    /// recomputed when a passive level changes. Shop upgrades join as a source in phase 5.
    /// </remarks>
    public sealed class PlayerStats
    {
        private readonly float m_BaseMaxHealth;
        private readonly float m_BaseMoveSpeed;
        private readonly float m_BasePickupRadius;
        private readonly Dictionary<PassiveDefinition, int> m_Levels = new Dictionary<PassiveDefinition, int>();

        public PlayerStats(float baseMaxHealth, float baseMoveSpeed, float basePickupRadius)
        {
            m_BaseMaxHealth = baseMaxHealth;
            m_BaseMoveSpeed = baseMoveSpeed;
            m_BasePickupRadius = basePickupRadius;
            Recompute();
        }

        public float MaxHealth { get; private set; }
        public float MoveSpeed { get; private set; }
        public float DamageMultiplier { get; private set; }

        /// <summary>What skills multiply their cooldowns by (Haste): 1 minus the bonus.</summary>
        public float CooldownMultiplier { get; private set; }

        /// <summary>What skills multiply their hit areas by (Expanse); never targeting or shot ranges.</summary>
        public float AreaMultiplier { get; private set; }
        public float PickupRadius { get; private set; }

        public event Action Changed;

        public void SetPassiveLevel(PassiveDefinition passive, int level)
        {
            m_Levels.TryGetValue(passive, out int current);
            if (current == level)
                return;

            m_Levels[passive] = level;
            Recompute();
            Changed?.Invoke();
        }

        private void Recompute()
        {
            float health = 0f, speed = 0f, damage = 0f, radius = 0f, cooldown = 0f, area = 0f;
            foreach (KeyValuePair<PassiveDefinition, int> entry in m_Levels)
            {
                float bonus = entry.Key.BonusPerLevel * entry.Value;
                switch (entry.Key.Stat)
                {
                    case PassiveStat.MaxHealth: health += bonus; break;
                    case PassiveStat.MoveSpeed: speed += bonus; break;
                    case PassiveStat.Damage: damage += bonus; break;
                    case PassiveStat.PickupRadius: radius += bonus; break;
                    case PassiveStat.Cooldown: cooldown += bonus; break;
                    case PassiveStat.Area: area += bonus; break;
                }
            }

            MaxHealth = m_BaseMaxHealth * (1f + health);
            MoveSpeed = m_BaseMoveSpeed * (1f + speed);
            DamageMultiplier = 1f + damage;
            // shortcut: no floor below 0.7 is reachable with one Haste at level 5; clamp if cooldown sources stack.
            CooldownMultiplier = 1f - cooldown;
            AreaMultiplier = 1f + area;
            PickupRadius = m_BasePickupRadius * (1f + radius);
        }
    }
}
