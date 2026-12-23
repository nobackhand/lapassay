using Lapassay.Core.Models;

namespace Lapassay.Core.Reporting;

public record BenchmarkDelta(
    string Id,
    string Kind,
    string Metric,
    double ValueA,
    double ValueB,
    int ScoreA,
    int ScoreB,
    bool HigherIsBetter)
{
    public double DeltaAbs => ValueB - ValueA;
    public double DeltaPct => ValueA != 0 ? (ValueB - ValueA) / ValueA * 100 : 0;
    public int ScoreDelta => ScoreB - ScoreA;

    /// <summary>+1 = B improved, -1 = B regressed, 0 = no meaningful change (&lt;1%).</summary>
    public int Direction
    {
        get
        {
            if (Math.Abs(DeltaPct) < 1.0) return 0;
            var improved = HigherIsBetter ? DeltaPct > 0 : DeltaPct < 0;
            return improved ? +1 : -1;
        }
    }
}

public record RunComparison(
    string LabelA,
    string LabelB,
    BenchmarkRun RunA,
    BenchmarkRun RunB,
    IReadOnlyList<BenchmarkDelta> PerBenchmark,
    int OverallScoreDelta,
    int CpuScoreDelta,
    int GpuScoreDelta)
{
    /// <summary>Reasons why the scores (not the measured values) of these two runs do not match up.</summary>
    public IReadOnlyList<string> Notes
    {
        get
        {
            var notes = new List<string>();
            if (RunA.ToolVersion != RunB.ToolVersion)
                notes.Add($"These runs were made with different versions of Lapassay ({RunA.ToolVersion} and {RunB.ToolVersion}). " +
                          "A version can change how a test is measured or scored, so a difference may not come from the laptop.");
            if ((RunA.Scores.Gpu > 0) != (RunB.Scores.Gpu > 0) || (RunA.Scores.Cpu > 0) != (RunB.Scores.Cpu > 0))
                notes.Add("These runs do not contain the same tests (processor, graphics), so the overall scores cannot be compared.");
            return notes;
        }
    }
}

public static class Compare
{
    /// <summary>Lower-is-better metric ids. Anything not in this set is treated as higher-is-better.</summary>
    static readonly HashSet<string> LowerIsBetter = new(StringComparer.OrdinalIgnoreCase)
    {
        "cpu.latency.pointerchase",
    };

    /// <summary>Map a legacy benchmark id to its current canonical id so cross-version diffs
    /// still pair up. v1.2 renamed <c>gpu.matmul.fp16.N</c> → <c>gpu.matmul.fp16alu.N</c>.</summary>
    static string Canonical(string id) =>
        id.StartsWith("gpu.matmul.fp16.", StringComparison.Ordinal)
            ? "gpu.matmul.fp16alu." + id["gpu.matmul.fp16.".Length..]
            : id;

    public static RunComparison Diff(BenchmarkRun a, BenchmarkRun b, string? labelA = null, string? labelB = null)
    {
        // Pair benchmarks by id; only include those present in both.
        var byIdA = a.Benchmarks.ToDictionary(x => Canonical(x.Id));
        var byIdB = b.Benchmarks.ToDictionary(x => Canonical(x.Id));
        var sharedIds = byIdA.Keys.Intersect(byIdB.Keys).ToList();

        // Order: kind (cpu before gpu), then by id alphabetically — stable, scannable.
        sharedIds.Sort((x, y) =>
        {
            var ka = byIdA[x].Kind;
            var kb = byIdA[y].Kind;
            if (ka != kb) return string.Compare(ka, kb, StringComparison.Ordinal);
            return string.Compare(x, y, StringComparison.Ordinal);
        });

        var deltas = sharedIds.Select(id =>
        {
            var ra = byIdA[id];
            var rb = byIdB[id];
            return new BenchmarkDelta(
                Id: id,
                Kind: ra.Kind,
                Metric: ra.Metric,
                ValueA: ra.Value,
                ValueB: rb.Value,
                ScoreA: ra.Score,
                ScoreB: rb.Score,
                HigherIsBetter: !LowerIsBetter.Contains(id));
        }).ToList();

        return new RunComparison(
            LabelA: labelA ?? "A",
            LabelB: labelB ?? "B",
            RunA: a,
            RunB: b,
            PerBenchmark: deltas,
            OverallScoreDelta: b.Scores.Overall - a.Scores.Overall,
            CpuScoreDelta: b.Scores.Cpu - a.Scores.Cpu,
            GpuScoreDelta: b.Scores.Gpu - a.Scores.Gpu);
    }
}
