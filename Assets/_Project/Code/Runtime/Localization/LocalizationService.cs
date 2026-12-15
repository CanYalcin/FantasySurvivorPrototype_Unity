using System;
using System.Diagnostics;
using System.Globalization;
using Game.Core;
using Debug = UnityEngine.Debug;

namespace Game.Runtime
{
    /// <summary>
    /// Looks up player-facing text by key (TECHNICAL_DESIGN.md, Section 12). Created by <see cref="AppRoot"/> and passed by
    /// roots to screens; there is no static facade. <see cref="SettingsService"/> sets the language.
    /// </summary>
    public sealed class LocalizationService
    {
        private readonly LocalizationTable m_Table;

        public LocalizationService(LocalizationTable table)
        {
            m_Table = table;
        }

        public Language Language { get; private set; }

        /// <summary>Raised after the language changed. The service outlives the scenes, so listeners must unsubscribe.</summary>
        public event Action LanguageChanged;

        public void SetLanguage(Language language)
        {
            if (language == Language)
                return;

            Language = language;
            LanguageChanged?.Invoke();
        }

        /// <summary>
        /// The text for a key. A missing Turkish text shows the English one and a missing key "#key#"; both log a warning in
        /// Editor and Dev builds.
        /// </summary>
        public string Get(string key)
        {
            if (Language == Language.Turkish && m_Table.TryGetTurkish(key, out string turkish))
            {
                if (turkish.Length > 0)
                    return turkish;
                Warn($"No Turkish text for '{key}'.");
            }

            if (m_Table.TryGetEnglish(key, out string text) && text.Length > 0)
                return text;

            Warn($"Missing key '{key}'.");
            return "#" + key + "#";
        }

        public string Format(string key, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, Get(key), args);
        }

        /// <summary>A formatted value such as "30% (2/s, 3 s)" in the form of the active language.</summary>
        public string Value(string english) => Language == Language.Turkish ? TurkishValues.From(english) : english;

        [Conditional("UNITY_EDITOR"), Conditional("GAME_DEVTOOLS")]
        private static void Warn(string message)
        {
            Debug.LogWarning("[Localization] " + message);
        }
    }
}
