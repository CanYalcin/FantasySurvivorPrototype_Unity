using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Temporary placeholder shown when the run ends in defeat (TECHNICAL_DESIGN.md, Section 6). The Results screen
    /// replaces it in phase 4; its text comes from the localization table.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DefeatOverlay : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Inactive root holding the centred \"Defeated\" text.")]
        private GameObject m_Root;

        private RunController m_Controller;

        public void Initialize(RunController controller, LocalizationService localization = null)
        {
            m_Controller = controller;
            if (localization != null)
                foreach (LocalizedText text in GetComponentsInChildren<LocalizedText>(true))
                    text.Initialize(localization);

            m_Controller.Ended += OnEnded;
        }

        private void OnDestroy()
        {
            if (m_Controller != null)
                m_Controller.Ended -= OnEnded;
        }

        private void OnEnded(RunOutcome outcome)
        {
            if (outcome == RunOutcome.Defeat && m_Root != null)
                m_Root.SetActive(true);
        }
    }
}
