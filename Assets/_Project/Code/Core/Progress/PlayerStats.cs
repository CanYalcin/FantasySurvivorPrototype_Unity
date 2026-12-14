using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// The player's derived stats: base values raised by the permanent upgrades and scaled by the run's passives
    /// (TECHNICAL_DESIGN.md, Section 7.2).
    /// </summary>
    /// <remarks>
    /// Deliberately minimal, not a modifier framework: explicit stats, each
    /// <c>(base + flat) × (1 + permanent %) × (1 + Σ passive bonus × level)</c>, recomputed when a passive level changes.
    /// Bonuses within a group add; the groups multiply. The upgrades do not change during a run.
    /// </remarks>
    public sealed class PlayerStats
    {
        private readonly float m_BaseMaxHealth;
        private readonly float m_BaseMoveSpeed;
        private readonly float m_BasePickupRadius;
        private readonly UpgradeTotals m_Upgrades;
        private readonly Dictionary<PassiveDefinition, int> m_Levels = new Dictionary<PassiveDefinition, int>();

        /// <param name="upgrades">The permanent upgrades; null for none.</param>
        public PlayerStats(float baseMaxHealth, float baseMoveSpeed, float basePickupRadius, UpgradeTotals upgrades = null)
        {
            m_Upgrades = upgrades ?? UpgradeTotals.None;
            m_BaseMaxHealth = baseMaxHealth;
            m_BaseMoveSpeed = baseMoveSpeed;
            m_BasePickupRadius = basePickupRadius;
            Recompute();
        }

        public float MaxHealth { get; private set; }
        public float MoveSpeed { get; private set; }
        public float DamageMultiplier { get; private set; }

        /// <summary>What skills multiply their cooldowns by (Haste, Attack Speed).</summary>
        public float CooldownMultiplier { get; private set; }

        /// <summary>What skills multiply their hit areas by (Expanse, Area); never targeting or shot ranges.</summary>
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

            MaxHealth = m_Upgrades.Apply(m_BaseMaxHealth, UpgradeEffect.MaxHealth, UpgradeEffect.MaxHealthPercent) * (1f + health);
            MoveSpeed = m_BaseMoveSpeed * (1f + speed);
            DamageMultiplier = (1f + m_Upgrades[UpgradeEffect.DamagePercent]) * (1f + damage);
            // shortcut: 0.63 is the lowest with Haste and Attack Speed at their maximum; clamp if more sources come.
            CooldownMultiplier = (1f - m_Upgrades[UpgradeEffect.CooldownPercent]) * (1f - cooldown);
            AreaMultiplier = (1f + m_Upgrades[UpgradeEffect.AreaPercent]) * (1f + area);
            PickupRadius = m_BasePickupRadius * (1f + m_Upgrades[UpgradeEffect.PickupRadiusPercent]) * (1f + radius);
        }
    }
}
