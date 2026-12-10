using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// The parsed text table: one row per key with English and Turkish columns (TECHNICAL_DESIGN.md, Section 12).
    /// </summary>
    /// <remarks>Tab-separated; the first row is the header; empty lines and lines starting with '#' are ignored.</remarks>
    public sealed class LocalizationTable
    {
        private readonly Dictionary<string, string> m_English = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> m_Turkish = new Dictionary<string, string>(StringComparer.Ordinal);

        public int Count => m_English.Count;

        public static LocalizationTable Parse(string tsv)
        {
            var table = new LocalizationTable();
            string[] lines = tsv.Replace("\r\n", "\n").Split('\n');
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.Length == 0 || line[0] == '#')
                    continue;

                string[] cells = line.Split('\t');
                string key = cells[0].Trim();
                if (key.Length == 0)
                    continue;

                table.m_English[key] = cells.Length > 1 ? cells[1] : string.Empty;
                table.m_Turkish[key] = cells.Length > 2 ? cells[2] : string.Empty;
            }

            return table;
        }

        public bool TryGetEnglish(string key, out string text) => m_English.TryGetValue(key, out text);

        public bool TryGetTurkish(string key, out string text) => m_Turkish.TryGetValue(key, out text);
    }
}
