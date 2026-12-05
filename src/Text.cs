using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace HunkLoadoutDetails
{
    internal static class Text
    {
        internal const string Marker = "<color=#8BD5CA>HUNK Loadout Details</color>";
        internal static string Number(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
        internal static string Line(string label, string value) => label + ": <style=cIsUtility>" + value + "</style>\n";
        internal static string Append(string original, string details, bool pt)
        {
            if (string.IsNullOrWhiteSpace(details) || original.Contains(Marker)) return original;
            // Preserve corrected values (e.g. SSG 250 vs old 200), omit identical damage already in original text.
            string firstLine = details.Split('\n')[0];
            string clean = Regex.Replace(firstLine, "<[^>]+>", "");
            var damage = Regex.Match(clean, @"(?:\d+\s*×\s*)?\d+(?:\.\d+)?%");
            string normalizedOriginal = Regex.Replace(original, "<[^>]+>", "").Replace("x", "×").Replace(" ", "");
            if (damage.Success && normalizedOriginal.Contains(damage.Value.Replace(" ", "")))
                details = details.Substring(firstLine.Length).TrimStart('\n');
            return original + "\n\n" + Marker + (pt ? " (base)\n" : " (base)\n") + details.TrimEnd();
        }
        internal static string RemoveProcLine(string text) => string.Join("\n", text.Split('\n').Where(line => !line.StartsWith("Proc coefficient:", StringComparison.Ordinal)));
    }
}
