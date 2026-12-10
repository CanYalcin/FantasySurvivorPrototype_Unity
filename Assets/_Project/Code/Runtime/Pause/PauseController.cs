using System;

namespace Game.Runtime
{
    /// <summary>
    /// The set of active pause reasons and the background and back-action flows (TECHNICAL_DESIGN.md, Section 6,
    /// Pause model). The game is paused while any reason is active.
    /// </summary>
    /// <remarks>
    /// Plain C# so its rules are covered by EditMode tests; <see cref="StageRoot"/> applies it to
    /// <c>Time.timeScale</c>, gates the tick and forwards the application callbacks.
    /// </remarks>
    public sealed class PauseController
    {
        private readonly bool[] m_Active = new bool[3];
        private bool m_ShowMenuOnReturn;

        public bool IsPaused => m_Active[0] || m_Active[1] || m_Active[2];

        /// <summary>Raised only when <see cref="IsPaused"/> changes.</summary>
        public event Action<bool> PausedChanged;

        /// <summary>Raised whenever the set of reasons changes, for views that show one reason.</summary>
        public event Action Changed;

        public bool Has(PauseReason reason) => m_Active[(int)reason];

        public void Add(PauseReason reason) => Set(reason, true);

        public void Remove(PauseReason reason) => Set(reason, false);

        /// <summary>The app lost focus or went to the background. Repeated calls act as one.</summary>
        public void EnterBackground()
        {
            m_ShowMenuOnReturn = true;
            Add(PauseReason.AppBackground);
        }

        /// <summary>
        /// The app is back. The pause menu opens before the background reason is removed, so no gameplay frame runs
        /// unpaused; an open level-up keeps its place instead. Repeated calls act as one.
        /// </summary>
        public void ReturnFromBackground()
        {
            if (!m_ShowMenuOnReturn)
                return;

            m_ShowMenuOnReturn = false;
            if (!Has(PauseReason.LevelUp))
                Add(PauseReason.PauseMenu);

            Remove(PauseReason.AppBackground);
        }

        /// <summary>The back action: resumes from the pause menu, opens it otherwise, does nothing during a level-up.</summary>
        public bool HandleBack()
        {
            if (Has(PauseReason.LevelUp))
                return false;

            if (Has(PauseReason.PauseMenu))
                Remove(PauseReason.PauseMenu);
            else
                Add(PauseReason.PauseMenu);

            return true;
        }

        private void Set(PauseReason reason, bool active)
        {
            if (m_Active[(int)reason] == active)
                return;

            bool wasPaused = IsPaused;
            m_Active[(int)reason] = active;
            Changed?.Invoke();
            if (IsPaused != wasPaused)
                PausedChanged?.Invoke(IsPaused);
        }
    }
}
