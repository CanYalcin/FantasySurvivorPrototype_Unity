using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>One saved text file with its backup (TECHNICAL_DESIGN.md, Section 10).</summary>
    /// <remarks>
    /// A save is written completely to a temporary file first; then the old file becomes the backup and the temporary one
    /// takes its place. Whenever the game is killed, the main file or the backup is whole.
    /// </remarks>
    internal sealed class SaveFile
    {
        private readonly string m_Label;
        private readonly string m_Main;
        private readonly string m_Backup;
        private readonly string m_Temporary;
        private readonly string m_Unreadable;
        private bool m_MainIsUnreadable;

        /// <param name="label">The name in warnings, for example "profile".</param>
        public SaveFile(string folder, string label)
        {
            m_Label = label;
            m_Main = Path.Combine(folder, label + ".json");
            m_Backup = m_Main + ".bak";
            m_Temporary = m_Main + ".tmp";
            m_Unreadable = m_Main + ".unreadable";
        }

        /// <summary>The saved data, or the backup when the main file is missing or broken. Null when neither is usable.</summary>
        /// <param name="parse">Returns null for text that is not usable.</param>
        public T Load<T>(Func<string, T> parse) where T : class
        {
            try
            {
                if (File.Exists(m_Main))
                {
                    T data = parse(File.ReadAllText(m_Main));
                    if (data != null)
                        return data;

                    File.Delete(m_Main); // broken: the next save must not turn it into the backup
                }
            }
            catch (Exception exception) when (IsFileError(exception))
            {
                // Perhaps whole, so it is kept, but aside: the next save must not turn it into the backup either.
                m_MainIsUnreadable = true;
                Debug.LogWarning($"[SaveService] The {m_Label} could not be read: {exception.Message}");
            }

            try
            {
                return File.Exists(m_Backup) ? parse(File.ReadAllText(m_Backup)) : null;
            }
            catch (Exception exception) when (IsFileError(exception))
            {
                Debug.LogWarning($"[SaveService] The backup could not be read: {exception.Message}");
                return null;
            }
        }

        /// <summary>Returns false, leaving the saved files usable, when the data could not be written.</summary>
        public bool Save(string json)
        {
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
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
                Debug.LogWarning($"[SaveService] The {m_Label} could not be written: {exception.Message}");
                return false;
            }
        }

        private static bool IsFileError(Exception exception) => exception is IOException || exception is UnauthorizedAccessException;
    }
}
