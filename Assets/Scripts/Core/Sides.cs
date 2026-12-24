using System;
using System.Collections.Generic;

namespace MaviKirmizi
{
    /// <summary>What a theme calls one side. Names and words only; every side plays by the same numbers.</summary>
    public sealed class Side
    {
        private readonly string[] _units;
        private readonly string[] _words;

        /// <param name="units">Names of the soldier, archer, knight and giant, in this order.</param>
        public Side(string name, string[] words, string[] units)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A side needs a name.");
            if (units == null || units.Length != 4) throw new ArgumentException(name + " needs four unit names.");
            Name = name;
            UpperName = Upper(name);
            _units = units;
            var folded = new List<string>();
            foreach (string w in words ?? Array.Empty<string>())
            {
                string f = SideParser.Fold(w);
                if (f.Length > 0) folded.Add(f);
            }
            if (folded.Count == 0) throw new ArgumentException(name + " needs a word for the chat.");
            folded.Add(SideParser.Fold(name)); // what stands on the castle works too
            _words = folded.ToArray();
            MainWord = words[0];
        }

        public string Name { get; }
        public string UpperName { get; }
        /// <summary>The word shown to viewers.</summary>
        public string MainWord { get; }

        public string UnitName(UnitKind kind) => kind == UnitKind.Guard ? "Muhafız" : _units[UnitIndex(kind)];

        /// <summary>0 to 3 for the four units that viewers send.</summary>
        public static int UnitIndex(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Soldier: return 0;
                case UnitKind.Archer: return 1;
                case UnitKind.Knight: return 2;
                case UnitKind.Giant: return 3;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>Length of the matching word, 0 when the comment does not begin with one.</summary>
        internal int Matches(string foldedComment)
        {
            int best = 0;
            foreach (string w in _words)
                if (w.Length > best && SideParser.StartsWithWord(foldedComment, w)) best = w.Length;
            return best;
        }

        private static string Upper(string s)
        {
            // A small i before a capital is a brand name such as iPhone, not a Turkish word.
            var letters = s.ToCharArray();
            for (int i = 0; i < letters.Length; i++)
                if (letters[i] == 'i') letters[i] = i + 1 < letters.Length && char.IsUpper(letters[i + 1]) ? 'I' : 'İ';
                else if (letters[i] == 'ı') letters[i] = 'I';
            return new string(letters).ToUpperInvariant();
        }
    }

    /// <summary>The two sides of a match. Blue is the castle at the bottom and red the one at the top, whatever a theme calls them.</summary>
    public sealed class Sides
    {
        private static readonly string[] ClassicUnits = { "Asker", "Okçu", "Şövalye", "Dev" };

        public static readonly Sides Classic = new Sides(
            new Side("Mavi", new[] { "mavi", "blue" }, ClassicUnits),
            new Side("Kırmızı", new[] { "kırmızı", "red" }, ClassicUnits));

        private readonly Side _blue, _red;

        public Sides(Side blue, Side red)
        {
            _blue = blue ?? throw new ArgumentNullException(nameof(blue));
            _red = red ?? throw new ArgumentNullException(nameof(red));
        }

        public Side this[Team team] => team == Team.Blue ? _blue : _red;

        /// <summary>Reads a side from the beginning of a comment.</summary>
        public bool TryParse(string comment, out Team team)
        {
            string folded = SideParser.Fold(comment);
            int blue = _blue.Matches(folded), red = _red.Matches(folded);
            team = red > blue ? Team.Red : Team.Blue;
            return blue != red;
        }
    }
}
