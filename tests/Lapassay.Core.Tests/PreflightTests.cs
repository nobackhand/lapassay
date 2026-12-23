using System.Runtime.Versioning;

namespace Lapassay.Core.Tests;

[SupportedOSPlatform("windows")]
public class PreflightTests
{
    [Fact]
    public void TheAdministratorHintDoesNotPromisePowerReadingsWithoutTheDriver()
    {
        var text = string.Join("\n", Preflight.MessagesFor(isAdmin: false, devMode: true));

        Assert.Contains("PawnIO", text);
        Assert.Contains("Scores are not affected", text);
    }

    [Fact]
    public void NothingToSayWhenBothAreSet() =>
        Assert.Empty(Preflight.MessagesFor(isAdmin: true, devMode: true));
}
