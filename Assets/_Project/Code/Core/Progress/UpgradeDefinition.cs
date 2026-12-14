using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// What one level of a permanent upgrade gives (GAME_DESIGN_OVERVIEW.md, Permanent upgrades). Percentages are
    /// fractions: 0.1 is 10%. Assets store the order, so add new values at the end.
    /// </summary>
    public enum UpgradeEffect
    {
        MaxHealth,
        MaxHealthPercent,

        /// <summary>Added to the fraction of maximum health that a health pickup restores.</summary>
        HealthPickupPercent,

        /// <summary>Health per second.</summary>
        Regeneration,
        RegenerationPercent,

        /// <summary>Extra regeneration while health is low; 1 doubles it.</summary>
        LowHealthRegenerationPercent,
        Defence,
        DefencePercent,
        PickupRadiusPercent,
        XpPercent,
        DamagePercent,

        /// <summary>Extra damage to bosses and elites.</summary>
        StrongEnemyDamagePercent,
        AreaPercent,

        /// <summary>Taken off skill cooldowns.</summary>
        CooldownPercent,
    }

    /// <summary>The tab an upgrade belongs to, and so whom it applies to: every character or one.</summary>
    public enum UpgradeGroup
    {
        General,
        Warrior,
    }

    [Serializable]
    public struct UpgradeLevel
    {
        public UpgradeEffect Effect;
        [Tooltip("A fraction for percentages: 0.1 is 10%.")] public float Amount;
        [Min(0), Tooltip("Gold.")] public int Price;
    }

    /// <summary>A permanent upgrade: levels bought one after the other, each with its own effect and price.</summary>
    [CreateAssetMenu(menuName = "Game/Upgrade Definition", fileName = "UpgradeDefinition")]
    public sealed class UpgradeDefinition : ScriptableObject
    {
        [SerializeField]
        [Tooltip("Stable ID; the save keeps the bought level under it. Never change it once released.")]
        private string m_Id;

        [SerializeField]
        [Tooltip("Text key of the upgrade's name.")]
        private string m_NameKey;

        [SerializeField] private Sprite m_Icon;
        [SerializeField] private UpgradeGroup m_Group;
        [SerializeField] private UpgradeLevel[] m_Levels = new UpgradeLevel[0];

        public string Id => m_Id;
        public string NameKey => m_NameKey;
        public Sprite Icon => m_Icon;
        public UpgradeGroup Group => m_Group;

        /// <summary>Level 1 first.</summary>
        public IReadOnlyList<UpgradeLevel> Levels => m_Levels;
    }
}
