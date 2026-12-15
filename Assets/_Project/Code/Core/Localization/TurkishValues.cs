using System.Text.RegularExpressions;

namespace Game.Core
{
    /// <summary>
    /// Rewrites a shown value the Turkish way: "30% (2.5/s, 3 s)" becomes "%30 (2,5/sn, 3 sn)" (TECHNICAL_DESIGN.md,
    /// Section 12). Skills and upgrades describe themselves in the English form only.
    /// </summary>
    public static class TurkishValues
    {
        private static readonly Regex s_Percent = new Regex(@"(\d+(?:\.\d+)?)%", RegexOptions.CultureInvariant);
        private static readonly Regex s_DecimalPoint = new Regex(@"(?<=\d)\.(?=\d)", RegexOptions.CultureInvariant);
        private static readonly Regex s_Seconds = new Regex(@"(?<=\d /|\d/|\d )s\b", RegexOptions.CultureInvariant);

        public static string From(string english)
        {
            string text = s_Percent.Replace(english, "%$1");
            text = s_DecimalPoint.Replace(text, ",");
            return s_Seconds.Replace(text, "sn");
        }
    }
}
