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

        [SerializeField]
        [Tooltip("Optional visual created when the skill joins the run; its root carries an ISkillView. A GameObject, because Core cannot reference Runtime components.")]
        private GameObject m_ViewPrefab;

        [SerializeField]
        [Tooltip("Shown on level-up cards and in the HUD slot rows.")]
        private Sprite m_Icon;

        public string Id => m_Id;
        public SkillBehaviour Behaviour => m_Behaviour;
        public GameObject ViewPrefab => m_ViewPrefab;
        public Sprite Icon => m_Icon;
    }
}
