using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>The player's settings in <c>settings.json</c> (TECHNICAL_DESIGN.md, Section 10).</summary>
    /// <remarks>Public fields because <see cref="JsonUtility"/> writes them. Only SettingsService changes them.</remarks>
    [Serializable]
    public sealed class SettingsData
    {
        public const int k_CurrentVersion = 1;
        private const string k_Turkish = "tr";
        private const string k_English = "en";

        // No initializer: text that is not a settings file, such as "{}", reads as version 0 and is rejected.
        public int Version;

        /// <summary>"tr", "en", or empty until the player chooses.</summary>
        public string Language;

        public static SettingsData Fresh() => new SettingsData { Version = k_CurrentVersion, Language = string.Empty };

        /// <summary>Returns null when the text is not a usable settings file.</summary>
        public static SettingsData Parse(string json)
        {
            try
            {
                SettingsData settings = JsonUtility.FromJson<SettingsData>(json);
                return settings != null && settings.Version > 0 ? settings : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public string ToJson() => JsonUtility.ToJson(this, true);

        /// <summary>The chosen language; null without a choice.</summary>
        public Language? Choice
        {
            get => Language == k_Turkish ? Core.Language.Turkish : Language == k_English ? Core.Language.English : (Language?)null;
            set => Language = value == null ? string.Empty : value == Core.Language.Turkish ? k_Turkish : k_English;
        }
    }
}
