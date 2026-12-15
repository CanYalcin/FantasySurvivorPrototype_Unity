using System;
using Game.Core;

namespace Game.Runtime
{
    /// <summary>
    /// Keeps the player's settings. The language is their choice, else the phone's at every start; a choice is saved at once
    /// (TECHNICAL_DESIGN.md, Sections 10 and 12).
    /// </summary>
    public sealed class SettingsService
    {
        private readonly SaveService m_Save;
        private readonly LocalizationService m_Localization;
        private readonly Language m_Device;
        private SettingsData m_Settings;
        private bool m_HasUnsavedChanges;

        /// <param name="device">The phone's language; English for one the game does not have.</param>
        public SettingsService(SaveService save, LocalizationService localization, Language device)
        {
            m_Save = save ?? throw new ArgumentNullException(nameof(save));
            m_Localization = localization ?? throw new ArgumentNullException(nameof(localization));
            m_Device = device;
            m_Settings = save.LoadSettings() ?? SettingsData.Fresh();
            Apply();
        }

        /// <summary>Raised after a volume changed; the audio follows it.</summary>
        public event Action VolumesChanged;

        public float Volume(AudioGroup group) => m_Settings.Volume(group);

        /// <summary>Applies a volume without saving: a slider calls this for every step, and <see cref="SaveIfNeeded"/> when released.</summary>
        public void SetVolume(AudioGroup group, float volume)
        {
            m_Settings.SetVolume(group, volume);
            m_HasUnsavedChanges = true;
            VolumesChanged?.Invoke();
        }

        public void Choose(Language language)
        {
            m_Settings.Choice = language;
            Commit();
        }

        /// <summary>Saves a changed volume, or tries again after a failed save; does nothing otherwise.</summary>
        public void SaveIfNeeded()
        {
            if (m_HasUnsavedChanges)
                Commit();
        }

        /// <summary>A new player's settings (developer reset).</summary>
        public void StartOver()
        {
            m_Settings = SettingsData.Fresh();
            Commit();
            VolumesChanged?.Invoke();
        }

        private void Commit()
        {
            m_HasUnsavedChanges = !m_Save.SaveSettings(m_Settings);
            Apply();
        }

        private void Apply() => m_Localization.SetLanguage(m_Settings.Choice ?? m_Device);
    }
}
