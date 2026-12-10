using System.Diagnostics;
using System.Globalization;
using Game.Core;
using Debug = UnityEngine.Debug;

namespace Game.Runtime
{
    /// <summary>
    /// Looks up player-facing text by key (TECHNICAL_DESIGN.md, Section 12). Created by <see cref="AppRoot"/> and passed by
    /// roots to screens; there is no static facade. English only until the Turkish phase.
    /// </summary>
    public sealed class LocalizationService
    {
        private readonly LocalizationTable m_Table;

        public LocalizationService(LocalizationTable table)
        {
            m_Table = table;
        }

        /// <summary>The text for a key; a missing key shows "#key#" and logs a warning in Editor and Dev builds.</summary>
        public string Get(string key)
        {
            if (m_Table.TryGetEnglish(key, out string text) && text.Length > 0)
                return text;

            WarnMissing(key);
            return "#" + key + "#";
        }

        public string Format(string key, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, Get(key), args);
        }

        [Conditional("UNITY_EDITOR"), Conditional("GAME_DEVTOOLS")]
        private static void WarnMissing(string key)
        {
            Debug.LogWarning($"[Localization] Missing key '{key}'.");
        }
    }
}
