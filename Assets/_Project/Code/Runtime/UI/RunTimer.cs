using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The run timer: counts down to the stage boss as <c>mm:ss</c> and stays red at 00:00 once the boss time is reached
    /// (GAME_DESIGN_OVERVIEW.md, Gameplay HUD; TECHNICAL_DESIGN.md, Section 7.9).
    /// </summary>
    /// <remarks>
    /// Reads the run time each frame but changes its text only when the whole second changes, with the allocation-free
    /// TextMeshPro <c>SetText</c>. It stops while paused because the run tick stops.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class RunTimer : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text m_Text;

        [SerializeField]
        private Color m_NormalColor = Color.white;

        [SerializeField]
        private Color m_ExpiredColor = new Color(1f, 0.25f, 0.25f, 1f);

        private RunSession m_Run;
        private float m_BossTime;
        private int m_ShownSeconds = -1;

        /// <summary>Whole seconds left until <paramref name="bossTime"/>, rounded up and never below zero.</summary>
        public static int SecondsRemaining(float bossTime, float runTime)
        {
            return Mathf.Max(0, Mathf.CeilToInt(bossTime - runTime));
        }

        public void Initialize(RunSession run, float bossTime)
        {
            m_Run = run;
            SetBossTime(bossTime);
            Refresh(run.RunTime);
        }

        public void SetBossTime(float bossTime)
        {
            m_BossTime = bossTime;
            m_ShownSeconds = -1;
        }

        /// <summary>Shows the time left at <paramref name="runTime"/>; does nothing if the whole second is unchanged.</summary>
        public void Refresh(float runTime)
        {
            int seconds = SecondsRemaining(m_BossTime, runTime);
            if (seconds == m_ShownSeconds || m_Text == null)
                return;

            m_ShownSeconds = seconds;
            m_Text.SetText("{0:00}:{1:00}", seconds / 60, seconds % 60);
            m_Text.color = seconds == 0 ? m_ExpiredColor : m_NormalColor;
        }

        private void LateUpdate()
        {
            if (m_Run != null)
                Refresh(m_Run.RunTime);
        }
    }
}
