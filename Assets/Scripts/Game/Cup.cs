using System;
using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>A knockout tournament: who takes part and how they look. Each match gets its own theme, made from the two contestants.</summary>
    [CreateAssetMenu(menuName = "Mavi Kirmizi/Cup")]
    public sealed class Cup : ScriptableObject
    {
        [Serializable]
        public sealed class Contestant
        {
            public string name;
            [Tooltip("Words viewers write in the chat. The first one is shown on screen.")]
            public string[] words = new string[0];
            public int look;
        }

        /// <summary>One colour with its units, drawn for both castles. Names and words of the sides stay empty here.</summary>
        [Serializable]
        public sealed class Look
        {
            public Theme.SideLook bottom = new Theme.SideLook(), top = new Theme.SideLook();
        }

        public string title;
        public Sprite background;
        [Tooltip("In the order of the colour wheel when contestants share looks.")]
        public Look[] looks = new Look[0];
        public Contestant[] contestants = new Contestant[0];
        [Tooltip("Looks are only colours: when two alike would meet, the top side gets the opposite one.")]
        public bool sharedLooks;

        public Theme MakeTheme(Tournament t)
        {
            Contestant bottom = contestants[t.Current.Bottom], top = contestants[t.Current.Top];
            int b = bottom.look, a = sharedLooks ? Apart(b, top.look, looks.Length) : top.look;
            var theme = CreateInstance<Theme>();
            theme.hideFlags = HideFlags.DontSave;
            theme.name = name + " match";
            theme.title = bottom.name + " - " + top.name;
            theme.bottom = Dress(looks[b].bottom, bottom);
            theme.top = Dress(looks[a].top, top);
            theme.background = background;
            theme.cupLine = Line(t);
            return theme;
        }

        /// <summary>For example "Son 64, maç 5/32 · Sıradaki: Ankara - İzmir".</summary>
        public string Line(Tournament t)
        {
            if (t.StageSize == 2) return "FİNAL";
            string line = $"{t.StageName}, maç {t.MatchInStage}/{t.MatchesInStage}";
            if (t.TryGetNext(out Pairing next)) return line + $" · Sıradaki: {contestants[next.Bottom].name} - {contestants[next.Top].name}";
            return t.StageSize == 4 ? line + " · Sıradaki: final" : line;
        }

        /// <summary>The look for the second side: its own, or the opposite of the first one when the two are neighbours on the wheel.</summary>
        public static int Apart(int first, int second, int count)
        {
            int d = Mathf.Abs(first - second);
            return Mathf.Min(d, count - d) < 2 ? (first + count / 2) % count : second;
        }

        private static Theme.SideLook Dress(Theme.SideLook look, Contestant c) => new Theme.SideLook
        {
            name = c.name, words = c.words, color = look.color,
            soldier = look.soldier, archer = look.archer, knight = look.knight, giant = look.giant,
            guard = look.guard, castle = look.castle
        };
    }
}
