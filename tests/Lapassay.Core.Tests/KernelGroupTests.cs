using Lapassay.Core.Models;

namespace Lapassay.Core.Tests;

public class KernelGroupTests
{
    static BenchmarkResult Ok(string id) => new(id, "gpu", "gflops", 1, 1,
        new BenchmarkStats(1, 1, 0, 1, 1), 1, new TelemetrySummary(null, null, null, null, null, null, null, null));

    static BenchmarkResult Fail() => throw new InvalidOperationException("No D3D12-capable adapter found");

    [Fact]
    public void AFailedGraphicsTestLeavesTheGroupOutAndSaysWhy()
    {
        var log = new List<string>();

        var results = KernelGroup.Run("graphics", mayBeSkipped: true, log.Add, () => Ok("a"), Fail);

        Assert.Empty(results);
        Assert.Contains("No D3D12-capable adapter found", Assert.Single(log));
    }

    [Fact]
    public void AllResultsComeBackInOrder()
    {
        var results = KernelGroup.Run("graphics", true, _ => { }, () => Ok("a"), () => Ok("b"));

        Assert.Equal(new[] { "a", "b" }, results.Select(r => r.Id));
    }

    [Fact]
    public void WithNothingElseToShowTheErrorIsPassedOn() =>
        Assert.Throws<InvalidOperationException>(() => KernelGroup.Run("graphics", false, _ => { }, Fail));

    [Fact]
    public void ACancelledRunIsNeverTurnedIntoAPartialResult() =>
        Assert.Throws<OperationCanceledException>(() =>
            KernelGroup.Run("graphics", true, _ => { }, () => throw new OperationCanceledException()));
}
