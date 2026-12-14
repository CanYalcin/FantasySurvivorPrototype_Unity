using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// The read-only collection of all authored game definitions (TECHNICAL_DESIGN.md, Section 8).
    /// </summary>
    /// <remarks>
    /// A single catalog asset is referenced by the AppRoot prefab and passed through the composition roots.
    /// It holds no runtime state and is never modified at runtime.
    /// Definition collections are added here as each definition type is implemented.
    /// </remarks>
    public sealed class ContentCatalog : ScriptableObject
    {
        [SerializeField]
        private EnemyDefinition[] m_Enemies = new EnemyDefinition[0];

        [SerializeField]
        [Tooltip("The acquirable skills offered on level-up.")]
        private SkillDefinition[] m_Skills = new SkillDefinition[0];

        [SerializeField]
        [Tooltip("The passives offered on level-up.")]
        private PassiveDefinition[] m_Passives = new PassiveDefinition[0];

        [SerializeField]
        [Tooltip("The stages of Stage Selection, in order.")]
        private StageDefinition[] m_Stages = new StageDefinition[0];

        [SerializeField]
        [Tooltip("The permanent upgrades, in display order.")]
        private UpgradeDefinition[] m_Upgrades = new UpgradeDefinition[0];

        public IReadOnlyList<StageDefinition> Stages => m_Stages;
        public IReadOnlyList<UpgradeDefinition> Upgrades => m_Upgrades;
        public IReadOnlyList<EnemyDefinition> Enemies => m_Enemies;
        public IReadOnlyList<SkillDefinition> Skills => m_Skills;
        public IReadOnlyList<PassiveDefinition> Passives => m_Passives;
    }
}
