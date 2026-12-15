using Game.Core;

namespace Game.Runtime
{
    /// <summary>Reads and writes the profile and the settings, a <see cref="SaveFile"/> each (TECHNICAL_DESIGN.md, Section 10).</summary>
    public sealed class SaveService
    {
        private readonly SaveFile m_Profile;
        private readonly SaveFile m_Settings;

        /// <param name="folder">An existing folder; the game uses <c>Application.persistentDataPath</c>.</param>
        public SaveService(string folder)
        {
            m_Profile = new SaveFile(folder, "profile");
            m_Settings = new SaveFile(folder, "settings");
        }

        /// <summary>The saved profile, or its backup. Null when neither is usable.</summary>
        public ProfileData LoadProfile() => m_Profile.Load(ProfileData.Parse);

        /// <summary>Returns false, leaving the saved files usable, when the profile could not be written.</summary>
        public bool SaveProfile(ProfileData profile) => m_Profile.Save(profile.ToJson());

        /// <summary>The saved settings, or their backup. Null when neither is usable.</summary>
        public SettingsData LoadSettings() => m_Settings.Load(SettingsData.Parse);

        /// <summary>Returns false, leaving the saved files usable, when the settings could not be written.</summary>
        public bool SaveSettings(SettingsData settings) => m_Settings.Save(settings.ToJson());
    }
}
