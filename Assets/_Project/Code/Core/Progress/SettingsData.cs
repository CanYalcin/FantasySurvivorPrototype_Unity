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

        // 0 to 1. A file from before the sound keeps these.
        public float Master = 1f;
        public float Music = 0.6f;
        public float Effects = 0.8f;

        public static SettingsData Fresh() => new SettingsData { Version = k_CurrentVersion, Language = string.Empty };

        /// <summary>Returns null when the text is not a usable settings file.</summary>
        public static SettingsData Parse(string json)
        {
            try
            {
                SettingsData settings = JsonUtility.FromJson<SettingsData>(json);
                if (settings == null || settings.Version <= 0)
                    return null;

                settings.Master = Mathf.Clamp01(settings.Master);
                settings.Music = Mathf.Clamp01(settings.Music);
                settings.Effects = Mathf.Clamp01(settings.Effects);
                return settings;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public float Volume(AudioGroup group) => group == AudioGroup.Master ? Master : group == AudioGroup.Music ? Music : Effects;

        public void SetVolume(AudioGroup group, float volume)
        {
            volume = Mathf.Clamp01(volume);
            if (group == AudioGroup.Master)
                Master = volume;
            else if (group == AudioGroup.Music)
                Music = volume;
            else
                Effects = volume;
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
