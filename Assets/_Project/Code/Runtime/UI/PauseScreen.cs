using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The pause screen: shown while the pause menu reason is active (GAME_DESIGN_OVERVIEW.md, Pause menu;
    /// TECHNICAL_DESIGN.md, Section 6). Resume only for now; Settings and Abandon Run arrive in phases 6 and 4.
    /// </summary>
    /// <remarks>Its texts come from the localization table. Buttons work at <c>Time.timeScale</c> 0.</remarks>
    [DisallowMultipleComponent]
    public sealed class PauseScreen : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Inactive root holding the dim overlay, the title and the Resume button.")]
        private GameObject m_Root;

        private PauseController m_Pause;

        public void Initialize(PauseController pause, LocalizationService localization = null)
        {
            m_Pause = pause;
            if (localization != null)
                foreach (LocalizedText text in GetComponentsInChildren<LocalizedText>(true))
                    text.Initialize(localization);

            m_Pause.Changed += Refresh;
            Refresh();
        }

        /// <summary>Called by the Resume button's click event.</summary>
        public void Resume()
        {
            m_Pause?.Remove(PauseReason.PauseMenu);
        }

        private void OnDestroy()
        {
            if (m_Pause != null)
                m_Pause.Changed -= Refresh;
        }

        private void Refresh()
        {
            if (m_Root != null)
                m_Root.SetActive(m_Pause.Has(PauseReason.PauseMenu));
        }
    }
}
