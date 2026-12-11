using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// A passive that raises one player stat by a fixed fraction per level (TECHNICAL_DESIGN.md, Sections 7.2 and 7.6).
    /// The phase 3a passives are temporary placeholders; 3b replaces them with the real passives.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Passive Definition", fileName = "PassiveDefinition")]
    public sealed class PassiveDefinition : ScriptableObject
    {
        [SerializeField]
        [Tooltip("Shown on level-up cards and in the HUD slot rows.")]
        private Sprite m_Icon;

        public Sprite Icon => m_Icon;

        [SerializeField]
        [Tooltip("Stable identifier; never change it once content references it.")]
        private string m_Id;

        [SerializeField]
        [Tooltip("Localization key of the passive's name.")]
        private string m_NameKey;

        [SerializeField]
        private PassiveStat m_Stat;

        [SerializeField, Min(0f)]
        [Tooltip("Fraction added to the stat per level, for example 0.2 for +20%. Value [Open].")]
        private float m_BonusPerLevel = 0.1f;

        public string Id => m_Id;
        public string NameKey => m_NameKey;
        public PassiveStat Stat => m_Stat;
        public float BonusPerLevel => m_BonusPerLevel;
    }
}
