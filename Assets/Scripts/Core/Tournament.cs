using System;
using System.Collections.Generic;

namespace MaviKirmizi
{
    /// <summary>What is written to disk: the draw and the winners so far, in playing order.</summary>
    [Serializable]
    public sealed class TournamentState
    {
        /// <summary>First-stage places from top to bottom; -1 is a bye.</summary>
        public int[] draw = new int[0];
        public List<int> winners = new List<int>();
    }

    public readonly struct Pairing
    {
        public readonly int Bottom, Top;
        public Pairing(int bottom, int top) { Bottom = bottom; Top = top; }
    }

    /// <summary>
    /// Knockout table for any number of contestants, who are plain indices here. When their number is not a power of two,
    /// some skip the first stage. Everything follows from the draw and the list of winners, so only those are stored.
    /// </summary>
    public sealed class Tournament
    {
        private const int Bye = -1, Unknown = -2;
        private readonly TournamentState _state;
        private readonly int _contestants;
        private readonly List<int[]> _stages = new List<int[]>(); // contestants still in at each stage, two neighbours meet
        private int _stage, _pair, _played;

        /// <summary>A new draw.</summary>
        public Tournament(int contestants, Random random) : this(contestants, new TournamentState { draw = Draw(contestants, random) }) { }

        /// <summary>Continues a stored tournament. Throws ArgumentException when the state does not fit.</summary>
        public Tournament(int contestants, TournamentState state)
        {
            _contestants = contestants;
            _state = state;
            Check();
            for (int size = state.draw.Length; size >= 1; size /= 2)
            {
                var stage = new int[size];
                for (int i = 0; i < size; i++) stage[i] = size == state.draw.Length ? state.draw[i] : Unknown;
                _stages.Add(stage);
            }
            SkipByes();
            foreach (int winner in state.winners) Advance(winner);
        }

        public TournamentState State => _state;
        public bool IsOver => _stages[_stage].Length == 1;
        /// <summary>Only when it is over.</summary>
        public int Champion => IsOver ? _stages[_stage][0] : throw new InvalidOperationException("The tournament is not over.");
        /// <summary>Only while it is not over.</summary>
        public Pairing Current => IsOver ? throw new InvalidOperationException("The tournament is over.") : PairAt(_stage, _pair);
        /// <summary>1 for the first match of the stage.</summary>
        public int MatchInStage => _played + 1;

        /// <summary>Teams still in at this stage; 2 means the final. Teams with a bye do not count in the first stage's matches.</summary>
        public int StageSize => _stages[_stage].Length;

        public int MatchesInStage
        {
            get
            {
                int n = 0;
                for (int p = 0; p < StageSize / 2; p++) if (!HasBye(_stage, p)) n++;
                return n;
            }
        }

        public string StageName
        {
            get
            {
                switch (StageSize)
                {
                    case 1: return "Şampiyon";
                    case 2: return "Final";
                    case 4: return "Yarı final";
                    case 8: return "Çeyrek final";
                    default: return MatchesInStage < StageSize / 2 ? "Ön eleme" : "Son " + StageSize;
                }
            }
        }

        /// <summary>The match after this one. False when it is the final, or when one side of it is not known yet.</summary>
        public bool TryGetNext(out Pairing next)
        {
            next = default;
            if (IsOver) return false;
            int stage = _stage, pair = _pair + 1;
            while (pair < _stages[stage].Length / 2 && HasBye(stage, pair)) pair++;
            if (pair >= _stages[stage].Length / 2)
            {
                stage++;
                pair = 0;
                if (_stages[stage].Length < 2) return false;
            }
            next = PairAt(stage, pair);
            return next.Bottom >= 0 && next.Top >= 0;
        }

        /// <summary>Ends the current match. A draw is not reported: the same two simply play again.</summary>
        public void Report(int winner)
        {
            Advance(winner);
            _state.winners.Add(winner);
        }

        /// <summary>Matches of the current stage in playing order, with the winner or -1.</summary>
        public IEnumerable<(Pairing Pair, int Winner)> Stage()
        {
            for (int p = 0; p < StageSize / 2; p++)
                if (!HasBye(_stage, p)) yield return (PairAt(_stage, p), Math.Max(-1, _stages[_stage + 1][p]));
        }

        private Pairing PairAt(int stage, int pair) => new Pairing(_stages[stage][2 * pair], _stages[stage][2 * pair + 1]);
        private bool HasBye(int stage, int pair) => _stages[stage][2 * pair] == Bye || _stages[stage][2 * pair + 1] == Bye;

        private void Advance(int winner)
        {
            if (IsOver) throw new ArgumentException("There is no match left.");
            Pairing p = Current;
            if (winner != p.Bottom && winner != p.Top) throw new ArgumentException("The winner did not play this match.");
            _stages[_stage + 1][_pair] = winner;
            _pair++;
            _played++;
            SkipByes();
        }

        private void SkipByes()
        {
            while (true)
            {
                if (IsOver) return;
                if (_pair == StageSize / 2)
                {
                    _stage++;
                    _pair = _played = 0;
                    continue;
                }
                if (!HasBye(_stage, _pair)) return;
                Pairing p = PairAt(_stage, _pair);
                _stages[_stage + 1][_pair] = p.Bottom == Bye ? p.Top : p.Bottom;
                _pair++;
            }
        }

        // Byes are spread at random and never meet each other, so everybody has a real match in the second stage.
        private static int[] Draw(int contestants, Random random)
        {
            if (contestants < 2) throw new ArgumentException("A tournament needs two contestants.");
            int size = 1;
            while (size < contestants) size *= 2;
            int pairs = size / 2, byes = size - contestants;
            int[] order = Shuffled(contestants, random), pairOrder = Shuffled(pairs, random);
            var draw = new int[size];
            int next = 0;
            for (int i = 0; i < pairs; i++)
            {
                int p = pairOrder[i];
                draw[2 * p] = order[next++];
                draw[2 * p + 1] = i < byes ? Bye : order[next++];
            }
            return draw;
        }

        private static int[] Shuffled(int n, Random random)
        {
            var a = new int[n];
            for (int i = 0; i < n; i++)
            {
                int j = random.Next(i + 1);
                a[i] = a[j];
                a[j] = i;
            }
            return a;
        }

        private void Check()
        {
            if (_state?.draw == null || _state.winners == null) throw new ArgumentException("Empty state.");
            int size = 1;
            while (size < _contestants) size *= 2;
            if (_contestants < 2 || _state.draw.Length != size) throw new ArgumentException("The draw has the wrong size.");
            var seen = new bool[_contestants];
            for (int i = 0; i < size; i++)
            {
                int c = _state.draw[i];
                if (c == Bye)
                {
                    if (_state.draw[i ^ 1] == Bye) throw new ArgumentException("Two byes meet.");
                    continue;
                }
                if (c < 0 || c >= _contestants || seen[c]) throw new ArgumentException("The draw is damaged.");
                seen[c] = true;
            }
            foreach (bool s in seen) if (!s) throw new ArgumentException("A contestant is missing.");
        }
    }
}
