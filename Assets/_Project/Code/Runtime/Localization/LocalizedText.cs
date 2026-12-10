using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>A TextMeshPro text whose content comes from a localization key (TECHNICAL_DESIGN.md, Section 12).</summary>
    [DisallowMultipleComponent]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text m_Text;

        [SerializeField]
        private string m_Key;

        public void Initialize(LocalizationService localization)
        {
            if (m_Text == null)
                m_Text = GetComponent<TMP_Text>();
            if (m_Text != null)
                m_Text.text = localization.Get(m_Key);
        }
    }
}
