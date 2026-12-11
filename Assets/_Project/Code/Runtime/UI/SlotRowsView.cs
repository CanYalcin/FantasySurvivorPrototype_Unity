using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>
    /// The HUD's two slot rows under the XP bar: four active skill slots and four passive slots (TECHNICAL_DESIGN.md,
    /// Section 7.9). A filled slot shows its icon and one pip per level; an empty slot shows only its frame.
    /// </summary>
    /// <remarks>Items without an icon show a coloured square. Updates on loadout changes only.</remarks>
    [DisallowMultipleComponent]
    public sealed class SlotRowsView : MonoBehaviour
    {
        private const int k_PipsPerSlot = Loadout.MaxLevel;

        [SerializeField] private Image[] m_ActiveIcons = new Image[0];
        [SerializeField] private Image[] m_PassiveIcons = new Image[0];

        [SerializeField]
        [Tooltip("Five pips per active slot, slot by slot.")]
        private Image[] m_ActivePips = new Image[0];

        [SerializeField]
        [Tooltip("Five pips per passive slot, slot by slot.")]
        private Image[] m_PassivePips = new Image[0];

        [SerializeField] private Color m_SkillColor = new Color(0.95f, 0.75f, 0.3f);
        [SerializeField] private Color m_PassiveColor = new Color(0.55f, 0.75f, 1f);
        [SerializeField] private Color m_PipColor = Color.white;
        [SerializeField, Tooltip("An evolved skill's pips turn this colour.")] private Color m_EvolvedPipColor = new Color(1f, 0.8f, 0.25f);

        private Loadout m_Loadout;

        public void Initialize(Loadout loadout)
        {
            m_Loadout = loadout;
            m_Loadout.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (m_Loadout != null)
                m_Loadout.Changed -= Refresh;
        }

        private void Refresh()
        {
            var skills = m_Loadout.Skills;
            for (int slot = 0; slot < m_ActiveIcons.Length; slot++)
            {
                int level = slot < skills.Count ? m_Loadout.SkillLevel(skills[slot]) : 0;
                ShowSlot(m_ActiveIcons[slot], m_ActivePips, slot, level, m_SkillColor, slot < skills.Count ? skills[slot].Icon : null);
            }

            var passives = m_Loadout.Passives;
            for (int slot = 0; slot < m_PassiveIcons.Length; slot++)
            {
                int level = slot < passives.Count ? m_Loadout.PassiveLevel(passives[slot]) : 0;
                ShowSlot(m_PassiveIcons[slot], m_PassivePips, slot, level, m_PassiveColor, slot < passives.Count ? passives[slot].Icon : null);
            }
        }

        private void ShowSlot(Image icon, Image[] pips, int slot, int level, Color color, Sprite sprite)
        {
            Color pipColor = level == Loadout.EvolvedLevel ? m_EvolvedPipColor : m_PipColor;
            icon.enabled = level > 0;
            icon.sprite = sprite;
            icon.color = sprite != null ? Color.white : color;
            for (int i = 0; i < k_PipsPerSlot; i++)
            {
                int index = slot * k_PipsPerSlot + i;
                if (index < pips.Length)
                {
                    pips[index].enabled = i < level;
                    pips[index].color = pipColor;
                }
            }
        }
    }
}
