using System;
using System.Collections.Generic;

namespace MaviKirmizi
{
    /// <summary>Invented viewers for testing without a stream. Never on by default.</summary>
    public sealed class FakeLiveEventSource : ILiveEventSource
    {
        private readonly Random _random;
        private readonly int _viewers;
        private readonly float _interval;
        private readonly HashSet<int> _joined = new HashSet<int>();
        private readonly Queue<LiveEvent> _manual = new Queue<LiveEvent>();
        private readonly int _blueViewers;
        private float _timer;

        /// <param name="blueViewers">The first this many viewers always pick blue and the rest red; negative lets everyone pick at random.</param>
        public FakeLiveEventSource(int seed, int viewers = 40, float intervalSeconds = 0.45f, int blueViewers = -1)
        {
            _blueViewers = blueViewers;
            _random = new Random(seed);
            _viewers = viewers;
            _interval = intervalSeconds;
        }

        public bool AudienceOn { get; set; }

        /// <summary>What the viewers write for the bottom and the top side.</summary>
        public string BlueWord { get; set; } = "mavi";
        public string RedWord { get; set; } = "KIRMIZI";

        public string Status => AudienceOn ? "Sahte izleyiciler: açık" : "Sahte izleyiciler: kapalı";

        /// <summary>Adds one hand-made event, used by the test buttons.</summary>
        public void Push(LiveEvent e) => _manual.Enqueue(e);

        /// <summary>Everyone writes a side again, as real viewers do when a round starts.</summary>
        public void ForgetSides() => _joined.Clear();

        public void Poll(float deltaSeconds, List<LiveEvent> into)
        {
            while (_manual.Count > 0) into.Add(_manual.Dequeue());
            if (!AudienceOn) return;
            _timer += deltaSeconds;
            while (_timer >= _interval)
            {
                _timer -= _interval;
                Act(into);
            }
        }

        private void Act(List<LiveEvent> into)
        {
            int i = _random.Next(_viewers);
            string user = "bot" + i, name = "izleyici" + i;
            double roll = _random.NextDouble();
            if (_joined.Add(i))
                into.Add(LiveEvent.Chat(user, name, (_blueViewers < 0 ? _random.NextDouble() < 0.5 : i < _blueViewers) ? BlueWord : RedWord));
            else if (roll < 0.6)
                Streak(into, user, name, 1 + _random.Next(5));
            else if (roll < 0.8)
                into.Add(LiveEvent.Gift(user, name, "5 jeton", 5, 1));
            else if (roll < 0.93)
                into.Add(LiveEvent.Gift(user, name, "20 jeton", 20, 1));
            else if (roll < 0.96)
                into.Add(LiveEvent.Gift(user, name, "100 jeton", 100, 1));
            else
                into.Add(LiveEvent.Like(user, name, 50));
        }

        // Same shape as a real streak: growing counts, then one final report.
        private static void Streak(List<LiveEvent> into, string user, string name, int count)
        {
            for (int n = 1; n <= count; n++) into.Add(LiveEvent.Gift(user, name, "Gül", 1, n, streak: true, streakEnd: false));
            into.Add(LiveEvent.Gift(user, name, "Gül", 1, count, streak: true, streakEnd: true));
        }
    }
}
