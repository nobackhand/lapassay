using Lapassay.Core.Models;
using Lapassay.Core.Reporting;

namespace Lapassay.Core.Tests;

/// <summary>
/// Covers the self-contained HTML report. <see cref="HtmlReport.Generate(BenchmarkRun, bool)"/>
/// is pure string generation with no Windows dependencies, so these run on any platform
/// (matching <see cref="JsonReportTests"/>). They lock in the report's contract: the score
/// renders, environment strings are HTML-escaped (no markup injection from a CPU/host name),
/// anonymize actually redacts, category labels are the shared ones, and the markup is the
/// mobile-safe variant.
/// </summary>
public class HtmlReportTests
{
    static BenchmarkRun SampleRun(string cpuModel = "Test CPU", string runId = "2026-04-23T14:32:00Z-testhost-abcdef12") => new(
        SchemaVersion: "1.0",
        Tool: "lapassay",
        ToolVersion: "0.6.0",
        RunId: runId,
        Environment: new EnvironmentInfo(
            Cpu: new CpuInfo(cpuModel, 8, 16, 2400, 4800, 24),
            Gpu: new List<GpuInfo> { new("Test GPU", 8192, "1.2.3") },
            Ram: new RamInfo(32, 4800, 2),
            Os: new OsInfo("26200.1", "BIOS-1.0", "Balanced", false),
            CapturedAt: new DateTimeOffset(2026, 4, 23, 14, 32, 0, TimeSpan.Zero)),
        Scores: new Scores(900, 1100, 996, new List<CategoryScore>
        {
            new("cpu.integer", 850, 3),
            new("gpu.compute", 1200, 2),
        }),
        Benchmarks: new List<BenchmarkResult>
        {
            new("cpu.aes128cbc", "cpu", "mb/s", 3120.0, 1040,
                new BenchmarkStats(15, 3120.0, 12.0, 3100.0, 3140.0), 1.2,
                new TelemetrySummary(38.2, 42.5, null, null, 78, null, 3200, 4200)),
        });

    [Fact]
    public void RendersOverallScoreAndIsAFullHtmlDocument()
    {
        var html = HtmlReport.Generate(SampleRun());

        Assert.StartsWith("<!DOCTYPE html>", html);
        Assert.Contains("<meta name=\"viewport\"", html);
        Assert.Contains("996", html);   // overall score
        Assert.Contains("</html>", html);
    }

    [Fact]
    public void UsesSharedCategoryLabels()
    {
        var html = HtmlReport.Generate(SampleRun());

        // "cpu.integer" should surface as the shared human label, never the raw id.
        Assert.Contains("CPU integer", html);
        Assert.Contains("GPU compute", html);
        Assert.DoesNotContain("cpu.integer", html);
    }

    [Fact]
    public void EscapesEnvironmentStringsToPreventMarkupInjection()
    {
        var html = HtmlReport.Generate(SampleRun(cpuModel: "<script>alert('x')</script>"));

        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html);
    }

    [Fact]
    public void AnonymizeRedactsTheCpuModel()
    {
        var html = HtmlReport.Generate(SampleRun(cpuModel: "Ryzen 7 7840U"), anonymize: true);

        Assert.DoesNotContain("Ryzen 7 7840U", html);
        Assert.Contains("laptop CPU", html);
    }

    [Fact]
    public void TablesAreWrappedForHorizontalScrollOnNarrowScreens()
    {
        var html = HtmlReport.Generate(SampleRun());

        Assert.Contains("table-wrap", html);
        Assert.Contains("@media (max-width: 560px)", html);
    }

    [Fact]
    public void OffersAnOptInDarkScheme()
    {
        var html = HtmlReport.Generate(SampleRun());

        Assert.Contains("<meta name=\"color-scheme\" content=\"light dark\">", html);
        Assert.Contains("@media (prefers-color-scheme: dark)", html);
    }

    [Fact]
    public void TitleKeepsHyphenatedHostnamesIntact()
    {
        // Windows hostnames can contain '-'. The title is derived from the runId; the
        // hostname must not be truncated at its first dash.
        var html = HtmlReport.Generate(SampleRun(runId: "2026-04-23T14:32:00Z-my-laptop-abcdef12"));

        Assert.Contains("my-laptop</title>", html);
    }

    [Fact]
    public void HeroShowsConfidenceWhenContextIsPresentAndOmitsItOtherwise()
    {
        var withContext = SampleRun() with
        {
            Context = new RunContext(IsAdmin: true, DeveloperMode: true, OnBattery: false, RepeatCount: 3),
        };

        var html = HtmlReport.Generate(withContext);
        Assert.Contains("Confidence", html);
        Assert.Contains("HIGH", html);
        Assert.Contains("GPU clocks locked", html);

        // Old files (no context) must not render a misleading judgment.
        var withoutContext = HtmlReport.Generate(SampleRun());
        Assert.DoesNotContain("Confidence", withoutContext);
    }

    [Fact]
    public void SustainedSvgIsDecimatedForVeryLongRuns()
    {
        var samples = new List<SustainedSample>();
        for (var t = 0.0; t < 3600; t += 0.3) // ~12k samples, like a 60-min run
            samples.Add(new SustainedSample(t, 100.0, 100.0, 30.0, 20.0, 80.0, 70.0, 3000));

        var run = new SustainedRun(
            SchemaVersion: "1.0", Tool: "lapassay", ToolVersion: "0.6.0",
            RunId: "2026-01-01T00:00:00Z-host-sustained-deadbeef",
            Environment: SampleRun().Environment,
            DurationSec: 3600, IterationCount: samples.Count,
            Verdict: new ThrottleVerdict(false, 0, 0, 100, 100, 100, 100),
            Samples: samples);

        var html = HtmlReport.Generate(run);

        // Four series × 12k points would be well over a megabyte of path data; the chart
        // caps each series at ~1200 points so the file stays shareable.
        Assert.True(html.Length < 400_000,
            $"sustained report should be decimated, got {html.Length} chars");
        Assert.Contains("<svg", html);
    }

    [Fact]
    public void BarsHaveASizeSoThatTheyAreVisible()
    {
        var html = HtmlReport.Generate(SampleRun());

        // The fill is a <span>: without display:block its width and height are ignored.
        Assert.Contains(".score-bar .fill { display: block;", html);
        Assert.Contains(".diff-bar { display: inline-block; width: 100px;", html);
    }

    [Theory]
    [InlineData(true, "class=\"hero sustained\"")]
    [InlineData(false, "class=\"hero sustained ok\"")]
    public void OnlyAThrottledRunGetsTheRedBanner(bool throttled, string expected)
    {
        var html = HtmlReport.Generate(new SustainedRun(
            "1.0", "lapassay", "0.7.0", "2026-01-01T00:00:00Z-host-sustained-deadbeef",
            SampleRun().Environment, 300, 1,
            new ThrottleVerdict(throttled, 0, 0, 100, 100, 100, 100), new List<SustainedSample>()));

        Assert.Contains(expected, html);
    }

    [Fact]
    public void FooterLinksBackToTheProject()
    {
        var html = HtmlReport.Generate(SampleRun());

        Assert.Contains("github.com/nobackhand/lapassay", html);
    }

    [Fact]
    public void BenchmarkRowsIncludePlainEnglishDescriptions()
    {
        var html = HtmlReport.Generate(SampleRun());

        // The shared catalog description, not just the raw id.
        Assert.Contains("AES-128 encryption throughput", html);
    }

    [Fact]
    public void GpuRowsDiscloseTheAdapterAndAnonymizeRedactsIt()
    {
        var run = SampleRun() with
        {
            Benchmarks = new List<BenchmarkResult>
            {
                new("gpu.matmul.fp32.2048", "gpu", "gflops", 5000.0, 5000,
                    new BenchmarkStats(10, 5000.0, 0, 5000.0, 5000.0), 1.0,
                    new TelemetrySummary(null, null, null, null, null, null, null, null),
                    Adapter: "NVIDIA GeForce RTX 4070 Laptop GPU"),
            },
        };

        var html = HtmlReport.Generate(run);
        Assert.Contains("on NVIDIA GeForce RTX 4070 Laptop GPU", html);

        var anon = HtmlReport.Generate(run, anonymize: true);
        Assert.DoesNotContain("RTX 4070", anon);
        Assert.Contains("on NVIDIA GPU", anon);
    }

    [Fact]
    public void ShowsMedianAndIqrWhenRepeatsArePresent()
    {
        var run = SampleRun() with
        {
            Benchmarks = new List<BenchmarkResult>
            {
                new("cpu.aes128cbc", "cpu", "mb/s", 3120.0, 1040,
                    new BenchmarkStats(15, 3120.0, 12.0, 3100.0, 3140.0), 1.2,
                    new TelemetrySummary(null, null, null, null, null, null, null, null),
                    new Repeats(new[] { 3000.0, 3120.0, 3200.0 }, 3120.0, 3050.0, 3180.0)),
            },
        };

        var html = HtmlReport.Generate(run);

        Assert.Contains("Median of 3 runs", html);
        Assert.Contains("3050.0&ndash;3180.0", html);
    }
}
