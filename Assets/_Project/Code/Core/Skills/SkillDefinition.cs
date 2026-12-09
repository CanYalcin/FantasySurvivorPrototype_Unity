using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Static data of one skill (TECHNICAL_DESIGN.md, Section 7.6). Display name, icon, element and evolution data
    /// arrive with phase 3.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Skill Definition", fileName = "SkillDefinition")]
    public sealed class SkillDefinition : ScriptableObject
    {
        [SerializeField]
        [Tooltip("Stable identifier; never change it once content references it.")]
        private string m_Id;

        [SerializeField]
        private SkillBehaviour m_Behaviour;

        public string Id => m_Id;
        public SkillBehaviour Behaviour => m_Behaviour;
    }
}
