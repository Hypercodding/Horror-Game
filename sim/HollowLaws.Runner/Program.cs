using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
using HollowLaws.Sim.Model;

// Headless match runner and balance sweep for Hollow Laws.
//
//   run_match --seed 42 --laws law.a,law.b,law.c --bots 4 --log out.jsonl
//   run_match --sweep --seeds 20 --bots 4 --out reports/balance.csv
//
// The sim always runs as fast as the CPU allows (there is no real-time wait), so
// "--speed" is accepted for compatibility but has no effect.

var argsMap = ParseArgs(args);
var content = ContentLoader.Load(argsMap.TryGetValue("data", out var dataDir) ? dataDir : null);

if (argsMap.ContainsKey("tomorrow")) return TomorrowRuns.Run(content, argsMap);
if (argsMap.ContainsKey("sweep")) return Sweep(content, argsMap);
if (argsMap.ContainsKey("fingerprint"))
{
    // run_match --fingerprint --seed 7 --seconds 300 : the reference value Unity's determinism test compares against
    var fm = new Match(content, BuildOptions(argsMap, ulong.Parse(argsMap.GetValueOrDefault("seed", "7"))));
    fm.Run(SimTime.Seconds(float.Parse(argsMap.GetValueOrDefault("seconds", "300"), CultureInfo.InvariantCulture)));
    var inv = CultureInfo.InvariantCulture;
    // "<event fingerprint> <entity x> <entity y>": Unity compares events exactly and positions within a tolerance
    Console.WriteLine($"{fm.EventFingerprint()} {fm.Entity.Pos.X.ToString("R", inv)} {fm.Entity.Pos.Y.ToString("R", inv)}");
    return 0;
}
return Single(content, argsMap);

static int Single(Content content, Dictionary<string, string> a)
{
    var opts = BuildOptions(a, ulong.Parse(a.GetValueOrDefault("seed", "1")));
    var sw = Stopwatch.StartNew();
    var m = new Match(content, opts);
    int total = SimTime.Seconds(float.Parse(a.GetValueOrDefault("seconds", "1100"), CultureInfo.InvariantCulture));
    a.TryGetValue("trace", out var traceId);
    int every = SimTime.Seconds(float.Parse(a.GetValueOrDefault("trace-every", "10"), CultureInfo.InvariantCulture));
    for (int i = 0; i < total && m.Outcome == MatchOutcome.Running; i++)
    {
        m.Step();
        if (traceId != null && m.Tick % every == 0)
        {
            var p = m.PlayerById(traceId);
            if (p != null)
                Console.WriteLine($"[trace {m.Time,6:0.0}s] {p.Id} {p.Life} room={m.RoomOf(p.Pos).Id} pos={p.Pos} hidden={p.HiddenIn} stamina={p.Stamina:0.0} " +
                                  $"carry={string.Join("/", m.Components.Where(c => c.CarriedBy == p.Id).Select(c => c.ItemId))} entity={m.Entity.State}@{m.RoomOf(m.Entity.Pos).Id} target={m.Entity.TargetId}");
        }
    }
    sw.Stop();
    var s = Summarise(m);

    if (a.TryGetValue("log", out var logPath))
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(logPath))!);
        using var w = new StreamWriter(logPath);
        foreach (var e in m.Events)
            w.WriteLine($"{{\"t\":{e.Tick},\"s\":{(e.Tick * SimTime.Dt).ToString("0.00", CultureInfo.InvariantCulture)},\"kind\":\"{Esc(e.Kind)}\",\"actor\":\"{Esc(e.Actor)}\",\"detail\":\"{Esc(e.Detail)}\"}}");
    }

    Console.WriteLine($"seed {opts.Seed}  laws [{string.Join(", ", m.Laws.Select(l => l.Def.Id + (l.IsHidden ? " (hidden)" : "")))}]");
    Console.WriteLine($"outcome {s.Outcome} at {s.EndS:0}s  escapes {s.Escapes}/{m.Players.Count}  downs {s.Downs}  echoes {s.Echoes}");
    Console.WriteLine($"threat uptime {s.ThreatUptime:P0} (share of her active time she could reach an exposed Warden)");
    Console.WriteLine($"second Law marked at {(s.SecondMarkS < 0 ? "never" : s.SecondMarkS.ToString("0") + "s")}");
    Console.WriteLine($"clues {s.CluesFound}/{m.Clues.Count}  marked {m.MarkedLaws.Count}  wrong marks {m.WrongMarks}  peaks {s.Peaks}  chases {s.Chases}");
    Console.WriteLine($"abilities {string.Join(" ", m.AbilityCounts.Select(kv => kv.Key + "=" + kv.Value))}");
    Console.WriteLine($"simulated {m.Time:0}s in {sw.ElapsedMilliseconds} ms ({m.Time * 1000 / Math.Max(1, sw.ElapsedMilliseconds):0}x real time)");
    return 0;
}

static int Sweep(Content content, Dictionary<string, string> a)
{
    int seeds = int.Parse(a.GetValueOrDefault("seeds", "20"));
    string combosCsv = a.GetValueOrDefault("combos", FindRepoFile("reports/combos.csv"));
    var sets = new List<string[]>();
    foreach (var line in File.ReadAllLines(combosCsv).Skip(1))
    {
        var cols = line.Split(',');
        if (cols.Length >= 4 && cols[3] == "pass") sets.Add(new[] { cols[0], cols[1], cols[2] });
    }
    var outPath = a.GetValueOrDefault("out", FindRepoFile("reports/balance.csv"));
    Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath))!);
    var sb = new StringBuilder("law_a,law_b,law_c,runs,win_rate,wipe_rate,timeout_rate,mean_end_s,mean_downs,mean_escapes,mean_peaks,mean_wrong_marks,two_laws_by_8min,median_second_mark_s,threat_uptime\n");
    var sw = Stopwatch.StartNew();
    var rows = new List<(string[] set, double win, double wipe, double timeout, double end, double downs)>();
    var perSet = new Summary[sets.Count][];
    System.Threading.Tasks.Parallel.For(0, sets.Count * seeds, job =>
    {
        int si = job / seeds, i = job % seeds;
        // order the set so a hideable Law ends up last when possible (forced sets hide the last one)
        var ordered = OrderForHidden(content, sets[si]);
        var opts = BuildOptions(a, (ulong)(1000 + i));
        opts.Laws = ordered.ToList();
        opts.LogTransitions = false;
        var m = new Match(content, opts);
        m.Run(SimTime.Seconds(1100));
        lock (perSet) { (perSet[si] ??= new Summary[seeds])[i] = Summarise(m); }
    });
    for (int si = 0; si < sets.Count; si++)
    {
        var set = sets[si];
        var results = perSet[si].ToList();
        double win = results.Count(r => r.Outcome == MatchOutcome.Bound) / (double)seeds;
        double wipe = results.Count(r => r.Outcome == MatchOutcome.Wiped) / (double)seeds;
        double to = results.Count(r => r.Outcome == MatchOutcome.TimedOut) / (double)seeds;
        double end = results.Average(r => r.EndS), downs = results.Average(r => r.Downs);
        rows.Add((set, win, wipe, to, end, downs));
        sb.AppendLine(string.Join(",", set) + "," + string.Join(",", new[]
        {
            seeds.ToString(), F(win), F(wipe), F(to), F(end), F(downs),
            F(results.Average(r => r.Escapes)), F(results.Average(r => r.Peaks)), F(results.Average(r => r.WrongMarks)),
            F(results.Count(r => r.SecondMarkS >= 0 && r.SecondMarkS <= 480) / (double)seeds), F(Median(results.Select(r => r.SecondMarkS < 0 ? 9999f : r.SecondMarkS))),
            F(results.Average(r => r.ThreatUptime)),
        }));
    }
    File.WriteAllText(outPath, sb.ToString());
    sw.Stop();
    double all = rows.Count == 0 ? 0 : rows.Average(r => r.win);
    int low = rows.Count(r => r.win < 0.25), high = rows.Count(r => r.win > 0.90);
    var all2 = perSet.SelectMany(x => x).ToList();
    Console.WriteLine($"threat uptime: mean {all2.Average(r => r.ThreatUptime):P0}, lowest set {perSet.Min(x => x.Average(r => r.ThreatUptime)):P0}");
    Console.WriteLine($"F4 (2 Laws correct by 8 min): {all2.Count(r => r.SecondMarkS >= 0 && r.SecondMarkS <= 480) / (double)Math.Max(1, all2.Count):P0} of matches; median second mark {Median(all2.Select(r => r.SecondMarkS < 0 ? 9999f : r.SecondMarkS)):0}s");
    Console.WriteLine($"{rows.Count} sets x {seeds} seeds = {rows.Count * seeds} matches in {sw.Elapsed.TotalSeconds:0}s");
    Console.WriteLine($"mean win rate {all:P0}; outliers: {low} below 25%, {high} above 90%. Written to {outPath}");
    return 0;
}

static string[] OrderForHidden(Content c, string[] set)
{
    var hideable = set.FirstOrDefault(id => c.Laws[id].CanBeHidden && set.Where(o => o != id).All(o => c.Laws[o].CanBeVisible));
    return hideable == null ? set : set.Where(id => id != hideable).Append(hideable).ToArray();
}

static MatchOptions BuildOptions(Dictionary<string, string> a, ulong seed)
{
    var o = new MatchOptions { Seed = seed, Bots = int.Parse(a.GetValueOrDefault("bots", "4")) };
    if (a.TryGetValue("laws", out var laws)) o.Laws = laws.Split(',').Select(s => s.Trim()).ToList();
    if (a.TryGetValue("map", out var map)) o.MapId = map;
    if (a.TryGetValue("body", out var body)) o.BodyId = body;
    return o;
}

static Summary Summarise(Match m) => new Summary
{
    Outcome = m.Outcome,
    EndS = m.Time,
    Escapes = m.Escapes,
    Downs = m.Players.Sum(p => p.Downs),
    Echoes = m.Players.Count(p => p.Life == LifeState.Echo),
    CluesFound = m.Clues.Count(c => c.Found),
    Peaks = m.Director.Peaks,
    Chases = m.Events.Count(e => e.Kind == "transition" && e.Detail != null && e.Detail.Contains("->Chase")),
    WrongMarks = m.WrongMarks,
    ThreatUptime = m.ThreatUptime,
    SecondMarkS = m.Events.Where(e => e.Kind == "law_marked").Skip(1).Select(e => e.Tick * SimTime.Dt).DefaultIfEmpty(-1).First(),
};

static double Median(IEnumerable<float> xs)
{
    var a = xs.OrderBy(x => x).ToArray();
    return a.Length == 0 ? 0 : a.Length % 2 == 1 ? a[a.Length / 2] : (a[a.Length / 2 - 1] + a[a.Length / 2]) / 2.0;
}

static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
static string Esc(string? s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");

static string FindRepoFile(string rel)
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "data", "laws"))) dir = dir.Parent;
    return Path.Combine(dir?.FullName ?? ".", rel);
}

static Dictionary<string, string> ParseArgs(string[] args)
{
    var d = new Dictionary<string, string>();
    for (int i = 0; i < args.Length; i++)
    {
        if (!args[i].StartsWith("--")) continue;
        var key = args[i].Substring(2);
        if (i + 1 < args.Length && !args[i + 1].StartsWith("--")) d[key] = args[++i];
        else d[key] = "true";
    }
    return d;
}

sealed class Summary
{
    public MatchOutcome Outcome;
    public float EndS;
    public int Escapes, Downs, Echoes, CluesFound, Peaks, Chases, WrongMarks;
    /// <summary>Seconds until the team had marked two Laws correctly (-1 if it never did).</summary>
    public float SecondMarkS = -1;
    public float ThreatUptime;
}
