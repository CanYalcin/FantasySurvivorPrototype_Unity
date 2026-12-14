using System;
using System.IO;
using System.Text;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Reads and writes the profile file with its backup (TECHNICAL_DESIGN.md, Section 10).
    /// </summary>
    /// <remarks>
    /// A save is written completely to a temporary file first; then the old file becomes the backup and the temporary one
    /// takes its place. Whenever the game is killed, the main file or the backup is whole.
    /// </remarks>
    public sealed class SaveService
    {
        private readonly string m_Main;
        private readonly string m_Backup;
        private readonly string m_Temporary;
        private readonly string m_Unreadable;
        private bool m_MainIsUnreadable;

        /// <param name="folder">An existing folder; the game uses <c>Application.persistentDataPath</c>.</param>
        public SaveService(string folder)
        {
            m_Main = Path.Combine(folder, "profile.json");
            m_Backup = m_Main + ".bak";
            m_Temporary = m_Main + ".tmp";
            m_Unreadable = m_Main + ".unreadable";
        }

        /// <summary>The saved profile, or the backup when the main file is missing or broken. Null when neither is usable.</summary>
        public ProfileData LoadProfile()
        {
            try
            {
                if (File.Exists(m_Main))
                {
                    ProfileData profile = ProfileData.Parse(File.ReadAllText(m_Main));
                    if (profile != null)
                        return profile;

                    File.Delete(m_Main); // broken: the next save must not turn it into the backup
                }
            }
            catch (Exception exception) when (IsFileError(exception))
            {
                // Perhaps whole, so it is kept, but aside: the next save must not turn it into the backup either.
                m_MainIsUnreadable = true;
                Debug.LogWarning($"[SaveService] The profile could not be read: {exception.Message}");
            }

            try
            {
                return File.Exists(m_Backup) ? ProfileData.Parse(File.ReadAllText(m_Backup)) : null;
            }
            catch (Exception exception) when (IsFileError(exception))
            {
                Debug.LogWarning($"[SaveService] The backup could not be read: {exception.Message}");
                return null;
            }
        }

        /// <summary>Returns false, leaving the saved files usable, when the profile could not be written.</summary>
        public bool SaveProfile(ProfileData profile)
        {
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(profile.ToJson());
                using (var stream = new FileStream(m_Temporary, FileMode.Create, FileAccess.Write))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true); // on the disk before it replaces anything
                }

                if (File.Exists(m_Main))
                {
                    string previous = m_MainIsUnreadable ? m_Unreadable : m_Backup;
                    File.Delete(previous);
                    File.Move(m_Main, previous);
                    m_MainIsUnreadable = false;
                }

                File.Move(m_Temporary, m_Main);
                return true;
            }
            catch (Exception exception) when (IsFileError(exception))
            {
                Debug.LogWarning($"[SaveService] The profile could not be written: {exception.Message}");
                return false;
            }
        }

        private static bool IsFileError(Exception exception) => exception is IOException || exception is UnauthorizedAccessException;
    }
}
