using System;
using System.Collections.Generic;
using System.Diagnostics;
using MaviKirmizi;

// Feeds the battle rules far more than a normal stream and measures one tick (1/60 s). Usage: dotnet run -c Release --project Tools/LoadTest
internal static class Program
{
    private const float Tick = 1f / 60f;

    private static void Main(string[] args)
    {
        // A number picks one scenario, so they can run side by side.
        int only = args.Length > 0 ? int.Parse(args[0]) : 0, n = 0;
        Console.WriteLine($"{"scenario",-44}{"events",10}{"p50 ms",9}{"p99 ms",9}{"max ms",9}{">4 ms",8}{"memory MB",11}{"queue",9}{"rounds",8}");
        void Run(string name, int viewers, double perSecond, int seconds, int burst) { if (++n == only || only == 0) Measure(name, viewers, perSecond, seconds, burst); }
        Run("busy: 500 viewers, 20 events/s, 30 min", 500, 20, 1800, 0);
        Run("big: 5,000 viewers, 200 events/s, 10 min", 5000, 200, 600, 0);
        Run("extreme: 20,000 viewers, 1,000 events/s, 3 min", 20000, 1000, 180, 0);
        Run("burst: 5,000 events in one tick, every 60 s", 5000, 20, 600, 5000);
        Run("long: 50,000 viewers, 50 events/s, 6 hours", 50000, 50, 21600, 0);
    }

    private static void Measure(string name, int viewers, double perSecond, int seconds, int burst)
    {
        var random = new Random(7);
        var match = new Match(new GameRules(), 7);
        int rounds = 0;
        match.RoundEnded += _ => rounds++;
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
            match.Step(Tick);
            int queue = match.Waiting(Team.Blue) + match.Waiting(Team.Red); // the screen asks this every frame
            ms.Add((float)watch.Elapsed.TotalMilliseconds);
            maxQueue = Math.Max(maxQueue, queue);
        }
        float max = 0; int slow = 0;
        foreach (float m in ms) { max = Math.Max(max, m); if (m > 4f) slow++; }
        ms.Sort();
        double memory = GC.GetTotalMemory(true) / 1048576.0;
        GC.KeepAlive(match);
        Console.WriteLine($"{name,-44}{events,10:N0}{ms[ms.Count / 2],9:0.000}{ms[(int)(ms.Count * .99)],9:0.000}{max,9:0.0}{slow,8}{memory,11:0.0}{maxQueue,9:N0}{rounds,8}");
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
