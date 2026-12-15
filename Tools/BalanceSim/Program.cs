using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using MaviKirmizi;

// Plays many rounds without Unity to try balance numbers.
//   dotnet run -c Release -- [rounds=200] [every=0.45,1,2] [sides=23-17,20-20] [giants=0] [field=value ...]
// "every" is the pause between two viewer actions, "field" any GameRules number, unit stats as giant.health.
// "giants" are extra gifts for the first side, one every 20 seconds, to see what a big gift is still worth.
// The first side is blue in half of the matches and red in the other half.
internal static class Program
{
    private const float Tick = 1f / 60f;
    private const int RoundsPerMatch = 10;

    private sealed class Tally
    {
        public int Large, Small, Draw, Blue, Timeouts, LastStand, Comeback;
        public readonly List<float> Seconds = new List<float>();
    }

    private static void Main(string[] args)
    {
        int rounds = 200, giants = 0;
        string[] every = { "0.45" }, sides = { "23-17", "20-20" };
        var overrides = new List<string>();
        foreach (string a in args)
        {
            string value = a.Substring(a.IndexOf('=') + 1);
            if (a.StartsWith("rounds=")) rounds = int.Parse(value);
            else if (a.StartsWith("giants=")) giants = int.Parse(value);
            else if (a.StartsWith("every=")) every = value.Split(',');
            else if (a.StartsWith("sides=")) sides = value.Split(',');
            else overrides.Add(a);
        }

        Console.WriteLine("sides   every | larger wins  blue | avg s  p10  p90 timeout | last stand  saved by it");
        foreach (string side in sides)
        foreach (string e in every)
        {
            int[] n = side.Split('-').Select(int.Parse).ToArray();
            float interval = float.Parse(e, CultureInfo.InvariantCulture);
            Tally t = Run(overrides, n[0], n[1], interval, rounds, giants);
            int all = t.Seconds.Count;
            t.Seconds.Sort();
            string Pct(int x, int of) => of == 0 ? "   -" : (100.0 * x / of).ToString("0", CultureInfo.InvariantCulture).PadLeft(3) + "%";
            Console.WriteLine($"{side,-7} {e,5} | {Pct(t.Large, all - t.Draw),11}  {Pct(t.Blue, all - t.Draw)} | {t.Seconds.Average(),5:0} {t.Seconds[all / 10],4:0} {t.Seconds[all * 9 / 10],4:0} {Pct(t.Timeouts, all),7} | {Pct(t.LastStand, all),10}  {Pct(t.Comeback, t.LastStand),11}");
        }
    }

    private static Tally Run(List<string> overrides, int large, int small, float interval, int rounds, int giants)
    {
        var total = new Tally();
        int matches = Math.Max(2, rounds / RoundsPerMatch);
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i =>
        {
            var rules = new GameRules();
            foreach (string o in overrides) Set(rules, o);
            Team largeTeam = i % 2 == 0 ? Team.Blue : Team.Red;
            var match = new Match(rules, 1000 + i);
            var fake = new FakeLiveEventSource(5000 + i, large + small, interval, largeTeam == Team.Blue ? large : small) { AudienceOn = true };
            var events = new List<LiveEvent>();
            var stood = new bool[2];
            int ended = 0, given = 0;
            match.RoundEnded += result =>
            {
                ended++;
                fake.ForgetSides();
                given = 0;
                lock (total)
                {
                    total.Seconds.Add(rules.roundSeconds - match.Battle.TimeLeft);
                    if (match.Battle.TimeLeft <= 0f) total.Timeouts++;
                    if (result == RoundResult.Draw) total.Draw++;
                    else
                    {
                        Team winner = result == RoundResult.BlueWins ? Team.Blue : Team.Red;
                        if (winner == Team.Blue) total.Blue++;
                        if (winner == largeTeam) total.Large++; else total.Small++;
                        if (stood[0] || stood[1]) total.LastStand++;
                        if (stood[(int)winner]) total.Comeback++;
                    }
                }
                stood[0] = stood[1] = false;
            };
            while (ended < RoundsPerMatch)
            {
                events.Clear();
                fake.Poll(Tick, events);
                foreach (LiveEvent e in events) match.Handle(e);
                if (given < giants && !match.InIntermission && rules.roundSeconds - match.Battle.TimeLeft >= (given + 1) * 20f)
                {
                    given++;
                    match.Handle(LiveEvent.Gift(largeTeam == Team.Blue ? "bot0" : "bot" + (large + small - 1), "gift", "Dev", 100, 1));
                }
                match.Step(Tick);
                if (match.Battle.InLastStand(Team.Blue)) stood[0] = true;
                if (match.Battle.InLastStand(Team.Red)) stood[1] = true;
            }
        });
        return total;
    }

    private static void Set(object target, string assignment)
    {
        string[] kv = assignment.Split('=');
        string[] path = kv[0].Split('.');
        for (int i = 0; i < path.Length; i++)
        {
            var field = target.GetType().GetField(path[i]) ?? throw new ArgumentException("No such rule: " + kv[0]);
            if (i < path.Length - 1) target = field.GetValue(target);
            else field.SetValue(target, Convert.ChangeType(kv[1], field.FieldType, CultureInfo.InvariantCulture));
        }
    }
}
