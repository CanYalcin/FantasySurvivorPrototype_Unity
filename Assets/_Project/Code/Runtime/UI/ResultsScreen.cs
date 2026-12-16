using System;
using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Shown once when a run ends: the outcome, the time, enemies defeated, the Gold earned and the build
    /// (TECHNICAL_DESIGN.md, Sections 6 and 11). The frozen battle stays visible behind it.
    /// </summary>
    /// <remarks>
    /// It fades in, and Continue works only once the fade is done, so a finger that was steering does not press it by
    /// accident. The component is enabled only while the screen is shown.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class ResultsScreen : MonoBehaviour
    {
        public const float k_FadeSeconds = 0.5f;

        [SerializeField]
        [Tooltip("Inactive root holding the dark layer and the content.")]
        private GameObject m_Root;

        [SerializeField] private CanvasGroup m_Group;
        [SerializeField] private GameObject m_DefeatTitle;
        [SerializeField] private GameObject m_VictoryTitle;
        [SerializeField] private GameObject m_NewBest;
        [SerializeField] private GameObject m_SaveFailed;
        [SerializeField] private TMP_Text m_Time;
        [SerializeField] private TMP_Text m_Kills;
        [SerializeField] private TMP_Text m_Gold;

        [SerializeField]
        [Tooltip("The same slot rows as the HUD's.")]
        private SlotRowsView m_Build;

        [SerializeField]
        [Tooltip("Covers the results while open.")]
        private StatisticsPanel m_Statistics;

        private Loadout m_Loadout;
        private LocalizationService m_Localization;
        private Action m_OnContinue;
        private float m_ShownSeconds;

        public void Initialize(Loadout loadout, Action onContinue, LocalizationService localization = null)
        {
            m_Loadout = loadout;
            m_OnContinue = onContinue;
            m_Localization = localization;
            if (localization != null)
                foreach (LocalizedText text in GetComponentsInChildren<LocalizedText>(true))
                    text.Initialize(localization);

            m_Root.SetActive(false);
            enabled = false;
        }

        /// <param name="newBest">The run beat the stage's best result.</param>
        /// <param name="saveFailed">The run's Gold is only in memory; the player is told.</param>
        /// <param name="skills">For the statistics; null in tests.</param>
        public void Show(in RunSummary summary, bool newBest = false, bool saveFailed = false, IReadOnlyList<SkillDamage> skills = null)
        {
            m_Statistics.gameObject.SetActive(false);
            if (skills != null)
                m_Statistics.Fill(skills, m_Localization);
            m_DefeatTitle.SetActive(!summary.Won);
            m_VictoryTitle.SetActive(summary.Won);
            m_NewBest.SetActive(newBest);
            m_SaveFailed.SetActive(saveFailed);
            m_Time.text = summary.EndedBeforeBoss ? $"{Clock(summary.Seconds)} / {Clock(summary.BossSeconds)}" : Clock(summary.Seconds);
            m_Kills.text = summary.Kills.ToString();
            m_Gold.text = "+" + summary.Gold;
            m_Build.Initialize(m_Loadout); // the build cannot change any more
            m_ShownSeconds = 0f;
            m_Group.alpha = 0f;
            m_Group.blocksRaycasts = false; // a button clicks on release, so presses must not land during the fade either
            m_Root.SetActive(true);
            enabled = true;
        }

        public void Tick(float unscaledDeltaTime)
        {
            m_ShownSeconds += unscaledDeltaTime;
            m_Group.alpha = Mathf.Clamp01(m_ShownSeconds / k_FadeSeconds);
            m_Group.blocksRaycasts = m_ShownSeconds >= k_FadeSeconds;
        }

        /// <summary>Called by the Statistics button's click event.</summary>
        public void OpenStatistics() => m_Statistics.gameObject.SetActive(true);

        /// <summary>Called by the statistics' back button.</summary>
        public void CloseStatistics() => m_Statistics.gameObject.SetActive(false);

        /// <summary>The back action: closes the statistics, or continues.</summary>
        public void HandleBack()
        {
            if (m_Statistics.gameObject.activeSelf)
                CloseStatistics();
            else
                Continue();
        }

        /// <summary>Called by the Continue button's click event. Works once.</summary>
        public void Continue()
        {
            if (!enabled || m_ShownSeconds < k_FadeSeconds)
                return;

            enabled = false;
            m_OnContinue?.Invoke();
        }

        private void Update() => Tick(Time.unscaledDeltaTime);

        /// <summary>Minutes and seconds, as every screen shows a run's time.</summary>
        public static string Clock(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";
    }
}
