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

        [SerializeField]
        [Tooltip("Played at every activation; empty for a silent skill.")]
        private SoundDefinition m_Sound;

        [Header("Evolution")]
        [SerializeField]
        [Tooltip("The passive that, owned at any level, lets this skill evolve at level 5. Empty for skills that do not evolve.")]
        private PassiveDefinition m_EvolutionPassive;

        [SerializeField]
        [Tooltip("The skill this one becomes when evolved; it replaces this one in the same slot.")]
        private SkillDefinition m_EvolvedForm;

        public string Id => m_Id;
        public SkillBehaviour Behaviour => m_Behaviour;
        public GameObject ViewPrefab => m_ViewPrefab;
        public Sprite Icon => m_Icon;
        public SoundDefinition Sound => m_Sound;
        public PassiveDefinition EvolutionPassive => m_EvolutionPassive;
        public SkillDefinition EvolvedForm => m_EvolvedForm;
    }
}
