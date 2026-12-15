using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>A TextMeshPro text whose content comes from a localization key and follows the language (TECHNICAL_DESIGN.md, Section 12).</summary>
    [DisallowMultipleComponent]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text m_Text;

        [SerializeField]
        private string m_Key;

        private LocalizationService m_Localization;

        /// <summary>Shows the text. May be called again by another owner of the same screen.</summary>
        public void Initialize(LocalizationService localization)
        {
            if (m_Localization != null)
                m_Localization.LanguageChanged -= Refresh;
            m_Localization = localization;
            if (m_Text == null)
                m_Text = GetComponent<TMP_Text>();
            Refresh();
            if (isActiveAndEnabled)
                OnEnable();
        }

        // Only while shown: the service outlives the scene, and Unity calls no OnDestroy on an object that was never active.
        private void OnEnable()
        {
            if (m_Localization == null)
                return;

            m_Localization.LanguageChanged -= Refresh;
            m_Localization.LanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (m_Localization != null)
                m_Localization.LanguageChanged -= Refresh;
        }

        private void Refresh()
        {
            if (m_Text != null)
                m_Text.text = m_Localization.Get(m_Key);
        }
    }
}
