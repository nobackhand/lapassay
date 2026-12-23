using System.Runtime.CompilerServices;

namespace Lapassay.Core.Tests;

/// <summary>
/// The window itself needs Windows. These tests only read its source, to keep one thing from
/// coming back: errors that were written to a log which no part of the window shows.
/// </summary>
public class WindowSourceTests
{
    static string Source(string file, [CallerFilePath] string here = "") =>
        File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "Lapassay.Gui", file));

    [Fact]
    public void TheWindowShowsTheNotice() =>
        Assert.Contains("Text=\"{Binding Notice}\"", Source("MainWindow.axaml"));

    [Theory]
    [InlineData("The run could not be finished")]
    [InlineData("Could not open report")]
    [InlineData("Compare failed")]
    public void ErrorsGoToTheNoticeAndNotOnlyToTheLog(string message)
    {
        var code = Source("MainWindow.axaml.cs");

        Assert.Contains($"ShowNotice($\"{message}", code);
        Assert.DoesNotContain($"AppendLog($\"{message}", code);
    }
}
