using Lapassay.Core.Models;
using Lapassay.Core.Reporting;

namespace Lapassay.Core.Tests;

public class SavedRunReportTests
{
    static readonly EnvironmentInfo Env = new(
        new CpuInfo("CPU", 8, 16, 2400, 0, 24),
        new List<GpuInfo> { new("GPU", 8192, "1.0") },
        new RamInfo(16, 5600, 2),
        new OsInfo("26200", "BIOS", "Quiet plan of Jane", false),
        new DateTimeOffset(2026, 4, 23, 14, 32, 0, TimeSpan.Zero));

    static readonly BenchmarkRun Run = new(
        "1.3", "lapassay", "0.7.0", "2026-04-23T14:32:00Z-janes-pc-abcdef12", Env,
        new Scores(1000, 0, 1000, new List<CategoryScore>()), new List<BenchmarkResult>());

    static string Save(string content)
    {
        var dir = Directory.CreateTempSubdirectory("lapassay-test-").FullName;
        var path = Path.Combine(dir, "20260423T143200Z-janes-pc.json");
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void AnonymizedReportDoesNotCarryTheComputerNameInItsFileName()
    {
        var json = Save(JsonReport.Serialize(Run));

        var full = SavedRunReport.Write(json);
        var anonymized = SavedRunReport.Write(json, anonymize: true);

        Assert.EndsWith("20260423T143200Z-janes-pc.html", full);
        Assert.Equal("lapassay-20260423T143200Z-anonymized.html", Path.GetFileName(anonymized));
        Assert.Contains("janes-pc", File.ReadAllText(full));       // not overwritten
        Assert.DoesNotContain("janes-pc", File.ReadAllText(anonymized));
    }

    [Fact]
    public void AnonymizedReportLeavesOutThePowerPlanName()
    {
        // Power plans can be renamed by the user, so the name is free text.
        var html = HtmlReport.Generate(Run, anonymize: true);

        Assert.DoesNotContain("Jane", html);
        Assert.Contains("Windows (AC)", html);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"scores\": { \"cpu\": 10")]   // cut off, as after a full disk
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{ \"verdict\": {} }")]
    public void DamagedFilesGiveAClearError(string content)
    {
        var json = Save(content);

        var ex = Assert.Throws<InvalidDataException>(() => SavedRunReport.Write(json));

        Assert.Contains("is damaged or is not a Lapassay result file", ex.Message);
    }

    [Fact]
    public void SustainedFilesAreRecognized()
    {
        var json = Save(JsonReport.Serialize(new SustainedRun(
            "1.0", "lapassay", "0.7.0", "2026-04-23T14:32:00Z-janes-pc-sustained-abcdef12", Env, 300, 1,
            new ThrottleVerdict(false, 0, 0, 100, 100, 100, 100), new List<SustainedSample>())));

        Assert.Contains("Sustained throttle test", File.ReadAllText(SavedRunReport.Write(json)));
    }
}
