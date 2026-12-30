using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace GmodAddonInstaller.Core
{
    /// <summary>Parses Workshop input and builds folder names.</summary>
    public static class Naming
    {
        /// <summary>Returns the item ID from a numeric ID or a Workshop link.</summary>
        public static string ParseId(string text)
        {
            var match = Regex.Match(text.Trim(),
                @"^(?:(\d{1,20})|https?://steamcommunity\.com/\S*[?&]id=(\d{1,20})(?:&\S*)?)$");
            if (!match.Success)
                throw new FormatException("Not a Workshop ID or link: " + text);
            return match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
        }

        /// <summary>Turns an addon title into a safe lowercase folder name.</summary>
        public static string FolderName(string title, string id)
        {
            var plain = new string((title ?? "").Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                .ToArray()).ToLowerInvariant();
            var name = Regex.Replace(plain, "[^a-z0-9]+", "_").Trim('_');
            if (name.Length > 80) name = name.Substring(0, 80).TrimEnd('_');
            // Windows reserves these device names.
            if (Regex.IsMatch(name, @"^(con|prn|aux|nul|com\d|lpt\d)$")) name += "_addon";
            return name.Length == 0 ? id : name;
        }
    }
}
