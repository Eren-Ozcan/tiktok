using System.Text;

namespace MaviKirmizi
{
    /// <summary>Compares comments with side words regardless of letter case and Turkish letters: "SELCUKLU" equals "selçuklu".</summary>
    public static class SideParser
    {
        /// <summary>Lower case letters and digits without accents; everything else becomes one space between words.</summary>
        public static string Fold(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var folded = new StringBuilder(text.Length);
            bool gap = false;
            foreach (char c in text)
            {
                // Accents of decomposed letters (such as a two-part İ) and emoji joiners do not split a word.
                if ((c >= '\u0300' && c <= '\u036f') || c == '\u200d' || c == '\ufe0f') continue;
                if (!char.IsLetterOrDigit(c))
                {
                    gap = folded.Length > 0;
                    continue;
                }
                if (gap) folded.Append(' ');
                gap = false;
                folded.Append(FoldLetter(c));
            }
            return folded.ToString();
        }

        /// <summary>True when the folded comment begins with the folded word and the word ends there.</summary>
        public static bool StartsWithWord(string foldedComment, string foldedWord) =>
            foldedWord.Length > 0 && foldedComment.StartsWith(foldedWord, System.StringComparison.Ordinal) &&
            (foldedComment.Length == foldedWord.Length || foldedComment[foldedWord.Length] == ' ');

        // Listed by hand, so the streamer's Windows language cannot change the result.
        private static char FoldLetter(char c)
        {
            switch (c)
            {
                case 'I': case 'ı': case 'İ': case 'î': case 'Î': return 'i';
                case 'ş': case 'Ş': return 's';
                case 'ç': case 'Ç': return 'c';
                case 'ğ': case 'Ğ': return 'g';
                case 'ü': case 'Ü': case 'û': case 'Û': return 'u';
                case 'ö': case 'Ö': return 'o';
                case 'â': case 'Â': return 'a';
                default: return char.ToLowerInvariant(c);
            }
        }
    }
}
