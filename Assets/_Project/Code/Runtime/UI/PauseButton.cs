using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The HUD pause button (GAME_DESIGN_OVERVIEW.md, Pause menu; TECHNICAL_DESIGN.md, Sections 6 and 7.9). Shown only
    /// while the run is playing and not paused; pressing it opens the pause menu.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PauseButton : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("The visible button; hidden while paused and after the run ends.")]
        private GameObject m_Root;

        private PauseController m_Pause;
        private RunController m_Run;

        public void Initialize(PauseController pause, RunController run)
        {
            m_Pause = pause;
            m_Run = run;
            m_Pause.Changed += Refresh;
            m_Run.Ended += OnEnded;
            Refresh();
        }

        /// <summary>Called by the button's click event.</summary>
        public void Press()
        {
            m_Pause?.Add(PauseReason.PauseMenu);
        }

        private void OnDestroy()
        {
            if (m_Pause != null)
                m_Pause.Changed -= Refresh;
            if (m_Run != null)
                m_Run.Ended -= OnEnded;
        }

        private void OnEnded(RunOutcome outcome) => Refresh();

        private void Refresh()
        {
            if (m_Root != null)
                m_Root.SetActive(m_Run.Phase == RunPhase.Playing && !m_Pause.IsPaused);
        }
    }
}
