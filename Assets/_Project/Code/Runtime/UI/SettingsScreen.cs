using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The Settings screen, one prefab for the Main Menu and the pause menu (GAME_DESIGN_OVERVIEW.md, Settings, audio, and
    /// localization; TECHNICAL_DESIGN.md, Section 12).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SettingsScreen : MonoBehaviour
    {
        [SerializeField, Tooltip("Marks Turkish as the active language.")] private GameObject m_TurkishMark;
        [SerializeField, Tooltip("Marks English as the active language.")] private GameObject m_EnglishMark;

        private SettingsService m_Settings;
        private LocalizationService m_Localization;
        private Action m_Close;

        /// <param name="close">Returns to the screen Settings was opened from.</param>
        public void Initialize(SettingsService settings, LocalizationService localization, Action close)
        {
            m_Settings = settings;
            m_Localization = localization;
            m_Close = close;
            foreach (LocalizedText text in GetComponentsInChildren<LocalizedText>(true))
                text.Initialize(localization);
            ShowActive();
        }

        /// <summary>Called by the Türkçe button's click event.</summary>
        public void ChooseTurkish() => Choose(Language.Turkish);

        /// <summary>Called by the English button's click event.</summary>
        public void ChooseEnglish() => Choose(Language.English);

        /// <summary>Called by the back button's click event.</summary>
        public void Close() => m_Close();

        private void Choose(Language language)
        {
            m_Settings.Choose(language);
            ShowActive();
        }

        private void ShowActive()
        {
            m_TurkishMark.SetActive(m_Localization.Language == Language.Turkish);
            m_EnglishMark.SetActive(m_Localization.Language == Language.English);
        }
    }
}
