using System;
using System.Collections.Generic;
using System.Diagnostics;
using MaviKirmizi;

// Feeds the battle rules far more than a normal stream and measures one tick (1/60 s). Usage: dotnet run -c Release --project Tools/LoadTest
internal static class Program
{
    private const float Tick = 1f / 60f;
    private static int mergeLimit = new GameRules().mergeLimit, mergeAbove = new GameRules().mergeAboveWaiting;

    private static void Main(string[] args)
    {
        // A number picks one scenario, so they can run side by side.
        int only = args.Length > 0 ? int.Parse(args[0]) : 0, n = 0;
        if (args.Length > 1) mergeLimit = int.Parse(args[1]); // 0 turns merging off
        if (args.Length > 2) mergeAbove = int.Parse(args[2]);
        Console.WriteLine($"{"scenario",-44}{"events",10}{"p50 ms",9}{"p99 ms",9}{"max ms",9}{">4 ms",8}{"memory MB",11}{"queue",9}{"rounds",8}{"avg s",7}{"blue",6}{"wait p50",10}{"p95 s",8}{"max unit",9}");
        void Run(string name, int viewers, double perSecond, int seconds, int burst) { if (++n == only || only == 0) Measure(name, viewers, perSecond, seconds, burst); }
        Run("busy: 500 viewers, 20 events/s, 30 min", 500, 20, 1800, 0);
        Run("big: 5,000 viewers, 200 events/s, 10 min", 5000, 200, 600, 0);
        Run("extreme: 20,000 viewers, 1,000 events/s, 3 min", 20000, 1000, 180, 0);
        Run("burst: 5,000 events in one tick, every 60 s", 5000, 20, 600, 5000);
        if (only == 6) Whale();
        Run("long: 50,000 viewers, 50 events/s, 6 hours", 50000, 50, 21600, 0);
    }

    // One viewer sends a huge gift against 20 viewers with small ones: does merging decide the round?
    private static void Whale()
    {
        foreach (int coins in new[] { 1, 5, 20 })
            foreach (int limit in new[] { 0, mergeLimit })
            {
                double seconds = 0; int whaleWins = 0; const int Rounds = 30;
                for (int seed = 0; seed < Rounds; seed++)
                {
                    var m = new Match(new GameRules { mergeLimit = limit, mergeAboveWaiting = limit > 0 ? mergeAbove : 0 }, seed);
                    m.Handle(LiveEvent.Chat("whale", "whale", "mavi"));
                    for (int i = 0; i < 20; i++) m.Handle(LiveEvent.Chat("v" + i, "v" + i, "kırmızı"));
                    m.Handle(LiveEvent.Gift("whale", "whale", "x", coins, 500));
                    int tick = 0;
                    for (; !m.InIntermission; tick++)
                    {
                        if (tick % 30 == 0) { int i = tick / 30 % 20; m.Handle(LiveEvent.Gift("v" + i, "v" + i, "x", 5, 5)); }
                        m.Step(Tick);
                    }
                    seconds += tick * Tick;
                    if (m.Battle.Result == RoundResult.BlueWins) whaleWins++;
                }
                Console.WriteLine($"500 units of {coins} coins against 20 viewers, limit {limit}: {seconds / Rounds:0} s, big sender wins {whaleWins}/{Rounds}");
            }
    }

    private static void Measure(string name, int viewers, double perSecond, int seconds, int burst)
    {
        var random = new Random(7);
        var match = new Match(new GameRules { mergeLimit = mergeLimit, mergeAboveWaiting = mergeLimit > 0 ? mergeAbove : 0 }, 7);
        int rounds = 0, blue = 0, biggest = 0;
        double now60 = 0, fought = 0;
        match.RoundEnded += r =>
        {
            rounds++;
            if (r == RoundResult.BlueWins) blue++;
            fought += new GameRules().roundSeconds - match.Battle.TimeLeft;
        };
        // How long each sent unit waited, first in first out per viewer, side and kind. Units still waiting at the end count too.
        var sentAt = new Dictionary<(string, Team, UnitKind), Queue<(double At, int Count)>>();
        var waits = new List<float>();
        void Came((string, Team, UnitKind) key, int size)
        {
            if (!sentAt.TryGetValue(key, out var q)) return; // a free soldier
            while (size > 0 && q.Count > 0)
            {
                (double at, int count) = q.Dequeue();
                int took = Math.Min(size, count);
                for (int i = 0; i < took; i++) waits.Add((float)(now60 - at));
                size -= took;
                if (count > took) { var rest = new List<(double, int)>(q); q.Clear(); q.Enqueue((at, count - took)); foreach (var x in rest) q.Enqueue(x); }
            }
        }
        match.Battle.Spawned += u => { if (u.Owner != null) { Came((u.Owner, u.Team, u.Kind), u.Size); biggest = Math.Max(biggest, u.Size); } };
        match.Announced += (text, team) => { };
        var ms = new List<float>(seconds * 60);
        long events = 0, maxQueue = 0;
        double due = 0;
        var watch = new Stopwatch();
        for (int tick = 0; tick < seconds * 60; tick++)
        {
            due += perSecond * Tick;
            int now = (int)due;
            due -= now;
            if (burst > 0 && tick % 3600 == 1800) now += burst;
            var batch = new LiveEvent[now];
            for (int i = 0; i < now; i++) batch[i] = Invent(random, viewers);
            events += now;

            watch.Restart();
            foreach (LiveEvent e in batch) match.Handle(e);
            watch.Stop();
            now60 += Tick;
            foreach (LiveEvent e in batch)
                if (e.Kind == LiveEventKind.Gift && match.TryGetTeam(e.UserId, out Team side))
                {
                    var key = (e.Nickname, side, new GameRules().KindForCoins(e.Coins));
                    if (!sentAt.TryGetValue(key, out var q)) sentAt[key] = q = new Queue<(double, int)>();
                    q.Enqueue((now60, e.RepeatCount));
                }
            watch.Start();
            match.Step(Tick);
            int queue = match.Waiting(Team.Blue) + match.Waiting(Team.Red); // the screen asks this every frame
            ms.Add((float)watch.Elapsed.TotalMilliseconds);
            maxQueue = Math.Max(maxQueue, queue);
        }
        float max = 0; int slow = 0;
        foreach (float m in ms) { max = Math.Max(max, m); if (m > 4f) slow++; }
        ms.Sort();
        foreach (var q in sentAt.Values) foreach (var x in q) for (int i = 0; i < x.Count; i++) waits.Add((float)(now60 - x.At));
        waits.Sort();
        double memory = GC.GetTotalMemory(true) / 1048576.0;
        GC.KeepAlive(match);
        Console.WriteLine($"{name,-44}{events,10:N0}{ms[ms.Count / 2],9:0.000}{ms[(int)(ms.Count * .99)],9:0.000}{max,9:0.0}{slow,8}{memory,11:0.0}{maxQueue,9:N0}{rounds,8}{fought / Math.Max(1, rounds),7:0}{(double)blue / Math.Max(1, rounds),6:0%}{waits[waits.Count / 2],10:0.0}{waits[(int)(waits.Count * .95)],8:0.0}{biggest,9}");
    }

    // Mostly likes and chat, some gifts: a rough guess, no real stream was recorded yet.
    private static LiveEvent Invent(Random r, int viewers)
    {
        int i = r.Next(viewers);
        string id = "v" + i, name = "izleyici" + i;
        double roll = r.NextDouble();
        if (roll < .45) return LiveEvent.Like(id, name, 1 + r.Next(15));
        if (roll < .70) return LiveEvent.Chat(id, name, r.Next(2) == 0 ? "mavi" : "KIRMIZI");
        if (roll < .85) return LiveEvent.Chat(id, name, "selam nasılsınız");
        if (roll < .96) return LiveEvent.Gift(id, name, "Gül", 1, 1 + r.Next(5));
        if (roll < .985) return LiveEvent.Gift(id, name, "5 jeton", 5, 1);
        return roll < .997 ? LiveEvent.Gift(id, name, "20 jeton", 20, 1) : LiveEvent.Gift(id, name, "100 jeton", 100, 1);
    }
}
