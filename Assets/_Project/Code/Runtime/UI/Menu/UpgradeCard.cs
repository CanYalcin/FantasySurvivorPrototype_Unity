using System;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// <summary>One upgrade in the Upgrades screen: icon, name and a pip per level (TECHNICAL_DESIGN.md, Section 11).</summary>
    [DisallowMultipleComponent]
    public sealed class UpgradeCard : MonoBehaviour
    {
        private static readonly Color s_PipOn = new Color(1f, 0.8f, 0.25f);
        private static readonly Color s_PipOff = new Color(1f, 1f, 1f, 0.15f);

        [SerializeField] private Button m_Button;
        [SerializeField, Tooltip("Shown while this upgrade is selected.")] private GameObject m_Selected;
        [SerializeField] private Image m_Icon;
        [SerializeField] private TMP_Text m_Title;
        [SerializeField] private Image[] m_Pips = new Image[0];

        private LocalizationService m_Localization;

        public UpgradeDefinition Upgrade { get; private set; }

        public int FilledPips { get; private set; }

        public bool IsSelected
        {
            get => m_Selected.activeSelf;
            set => m_Selected.SetActive(value);
        }

        public void Initialize(UpgradeDefinition upgrade, LocalizationService localization, Action<UpgradeDefinition> onSelected)
        {
            Upgrade = upgrade;
            m_Icon.sprite = upgrade.Icon;
            m_Localization = localization;
            m_Button.onClick.AddListener(() => onSelected(upgrade));
        }

        public void ShowLevel(int level)
        {
            m_Title.text = m_Localization.Get(Upgrade.NameKey); // here, because the language may have changed
            FilledPips = level;
            for (int i = 0; i < m_Pips.Length; i++)
                m_Pips[i].color = i < level ? s_PipOn : s_PipOff;
        }
    }
}
