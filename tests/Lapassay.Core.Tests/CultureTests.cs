using System.Globalization;
using Lapassay.Core.Models;
using Lapassay.Core.Reporting;

namespace Lapassay.Core.Tests;

/// <summary>Files and reports must look the same on every Windows language.</summary>
public class CultureTests
{
    static T In<T>(string culture, Func<T> action)
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(culture);
        try { return action(); }
        finally { CultureInfo.CurrentCulture = before; }
    }

    [Theory]
    [InlineData("th-TH")]   // Buddhist calendar
    [InlineData("ar-SA")]   // Umm al-Qura calendar
    [InlineData("fi-FI")]   // '.' as time separator
    public void DefaultFileNameUsesTheGregorianYear(string culture)
    {
        var year = DateTime.UtcNow.Year;
        var name = Path.GetFileName(In(culture, () => JsonReport.DefaultPath()));

        // Allow for a test that runs across New Year.
        Assert.True(name.StartsWith($"{year}") || name.StartsWith($"{year + 1}"), name);
    }

    [Theory]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    [InlineData("fi-FI")]
    public void RunIdIsTheSameInEveryCulture(string culture)
    {
        var time = new DateTimeOffset(2026, 4, 23, 14, 32, 0, TimeSpan.Zero);

        var id = In(culture, () => RunNaming.RunId(time, "MY-PC", "sustained"));

        Assert.StartsWith("2026-04-23T14:32:00Z-my-pc-sustained-", id);
    }

    [Fact]
    public void SustainedReportUsesTheSameDecimalPointAsTheRestOfTheReport()
    {
        var html = In("de-DE", () => HtmlReport.Generate(new SustainedRun(
            "1.0", "lapassay", "0.7.0", "2026-04-23T14:32:00Z-host-sustained-abcdef12",
            new EnvironmentInfo(new CpuInfo("CPU", 8, 16, 2400, 0, 24), new List<GpuInfo>(),
                new RamInfo(16, 5600, 2), new OsInfo("26200", "B", "Balanced", false), DateTimeOffset.UnixEpoch),
            300, 100, new ThrottleVerdict(true, 12.5, 3.5, 100.5, 88.5, 900.5, 868.5),
            new List<SustainedSample>())));

        Assert.Contains("100.5", html);
        Assert.Contains("12.5% drop", html);
        Assert.DoesNotContain("100,5", html);
        Assert.DoesNotContain("12,5", html);
    }
}
