using System;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The pause screen: shown while the pause menu reason is active (GAME_DESIGN_OVERVIEW.md, Pause menu;
    /// TECHNICAL_DESIGN.md, Section 6). Resume and Abandon Run, which asks first; Settings arrives in phase 6.
    /// </summary>
    /// <remarks>Its texts come from the localization table. Buttons work at <c>Time.timeScale</c> 0.</remarks>
    [DisallowMultipleComponent]
    public sealed class PauseScreen : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Inactive root holding the dim overlay, the menu and the confirmation.")]
        private GameObject m_Root;

        [SerializeField]
        [Tooltip("The title, Resume and Abandon Run.")]
        private GameObject m_Menu;

        [SerializeField]
        [Tooltip("The question with Abandon and Keep Playing. Keep Playing sits where Abandon Run is, so a double tap does not abandon.")]
        private GameObject m_Confirm;

        private PauseController m_Pause;
        private Action m_Abandon;

        public void Initialize(PauseController pause, LocalizationService localization = null, Action abandon = null)
        {
            m_Pause = pause;
            m_Abandon = abandon;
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

        /// <summary>Called by the Abandon Run button's click event.</summary>
        public void AskAbandon() => ShowConfirmation(true);

        /// <summary>Called by the Keep Playing button's click event; returns to the pause menu.</summary>
        public void KeepPlaying() => ShowConfirmation(false);

        /// <summary>Called by the confirmation's Abandon button's click event.</summary>
        public void ConfirmAbandon()
        {
            if (!m_Confirm.activeSelf)
                return;

            m_Pause.Remove(PauseReason.PauseMenu);
            m_Abandon?.Invoke();
        }

        /// <summary>The back action: closes the confirmation. Returns false when there was none to close.</summary>
        public bool HandleBack()
        {
            if (!m_Confirm.activeSelf)
                return false;

            ShowConfirmation(false);
            return true;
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
            ShowConfirmation(false); // any pause change, such as leaving the app, brings the plain menu back
        }

        private void ShowConfirmation(bool confirming)
        {
            m_Confirm.SetActive(confirming);
            m_Menu.SetActive(!confirming);
        }
    }
}
