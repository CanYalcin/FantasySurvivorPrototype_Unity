using UnityEngine;
using UnityEngine.Serialization;

namespace Game.Runtime
{
    /// <summary>
    /// Temporary placeholder shown when the run ends, with one text per outcome (TECHNICAL_DESIGN.md, Section 6). The
    /// Results screen replaces it in phase 4d; its texts come from the localization table.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RunEndOverlay : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("m_Root")]
        [Tooltip("Inactive root holding the centred \"Defeated\" text.")]
        private GameObject m_DefeatRoot;

        [SerializeField]
        [Tooltip("Inactive root holding the centred \"Victory\" text.")]
        private GameObject m_VictoryRoot;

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
            GameObject root = outcome == RunOutcome.Victory ? m_VictoryRoot : m_DefeatRoot;
            if (root != null)
                root.SetActive(true);
        }
    }
}
