using System.Globalization;
using System.Text;

namespace Game.Core
{
    /// <summary>
    /// How an upgrade level reads: a text key with one number, for example "+10% damage" (TECHNICAL_DESIGN.md, Section 11).
    /// Both follow from the effect's name.
    /// </summary>
    public static class UpgradeText
    {
        /// <summary><c>DamagePercent</c> reads "effect.damage_percent".</summary>
        public static string Key(UpgradeEffect effect)
        {
            var key = new StringBuilder("effect.");
            foreach (char letter in effect.ToString())
            {
                if (char.IsUpper(letter) && key[key.Length - 1] != '.')
                    key.Append('_');
                key.Append(char.ToLowerInvariant(letter));
            }

            return key.ToString();
        }

        public static string Amount(in UpgradeLevel level)
        {
            return level.Effect.ToString().EndsWith("Percent", System.StringComparison.Ordinal)
                ? (level.Amount * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%"
                : level.Amount.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
