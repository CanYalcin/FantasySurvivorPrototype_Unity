using System.Collections.Generic;
using System.Globalization;

namespace Game.Core
{
    /// <summary>Builds the stat lines shown on level-up cards (TECHNICAL_DESIGN.md, Section 7.7).</summary>
    public static class StatLines
    {
        public const int MaxLines = 5;

        /// <summary>
        /// Lines for moving from <paramref name="from"/> to <paramref name="to"/>: only the lines that change, as
        /// "a → b"; every line when <paramref name="from"/> is empty (a new item). At most five lines.
        /// </summary>
        public static void Diff(List<StatLine> from, List<StatLine> to, List<StatLine> result)
        {
            result.Clear();
            for (int i = 0; i < to.Count && result.Count < MaxLines; i++)
            {
                StatLine target = to[i];
                string previous = null;
                for (int j = 0; j < from.Count; j++)
                {
                    if (from[j].LabelKey == target.LabelKey)
                    {
                        previous = from[j].Value;
                        break;
                    }
                }

                if (previous == null)
                    result.Add(target);
                else if (previous != target.Value)
                    result.Add(new StatLine(target.LabelKey, previous + " → " + target.Value));
            }
        }

        /// <summary>The single line of a passive at a level, for example "Max health +40%".</summary>
        public static void ForPassive(PassiveDefinition passive, int level, List<StatLine> result)
        {
            result.Clear();
            if (level <= 0)
                return;

            float percent = passive.BonusPerLevel * level * 100f;
            // Haste lowers cooldowns; an ASCII hyphen, because the font lacks the minus sign.
            string sign = passive.Stat == PassiveStat.Cooldown ? "-" : "+";
            result.Add(new StatLine(LabelKey(passive.Stat), sign + percent.ToString("0.#", CultureInfo.InvariantCulture) + "%"));
        }

        private static string LabelKey(PassiveStat stat)
        {
            switch (stat)
            {
                case PassiveStat.MaxHealth: return "stat.max_health";
                case PassiveStat.MoveSpeed: return "stat.move_speed";
                case PassiveStat.Damage: return "stat.might";
                case PassiveStat.Cooldown: return "stat.cooldown";
                case PassiveStat.Area: return "stat.area";
                default: return "stat.pickup_radius";
            }
        }
    }
}
