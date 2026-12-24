using System.Globalization;
using System.Text;

namespace MaviKirmizi
{
    /// <summary>Nicknames come from strangers: this keeps emoji and every script, and drops what cannot be seen or breaks a line.</summary>
    public static class Nicknames
    {
        /// <summary>The nickname on one line, or the fallback when nothing visible is left of it.</summary>
        public static string Clean(string nickname, string fallback)
        {
            if (string.IsNullOrEmpty(nickname)) return fallback;
            var clean = new StringBuilder(nickname.Length);
            bool visible = false, gap = false;
            foreach (char c in nickname)
            {
                if (char.IsWhiteSpace(c) || c == '\u2800') { gap = clean.Length > 0; continue; }
                bool joiner = c == '\u200d' || c == '\ufe0f'; // hold emoji together
                if (!joiner && IsHidden(c)) continue;
                if (gap) clean.Append(' ');
                gap = false;
                clean.Append(c);
                visible |= !joiner;
            }
            return visible ? clean.ToString() : fallback;
        }

        private static bool IsHidden(char c)
        {
            if (c == '\u3164' || c == '\u115f' || c == '\u1160' || c == '\uffa0') return true; // Hangul fillers count as letters
            UnicodeCategory kind = CharUnicodeInfo.GetUnicodeCategory(c);
            return kind == UnicodeCategory.Control || kind == UnicodeCategory.Format;
        }
    }
}
