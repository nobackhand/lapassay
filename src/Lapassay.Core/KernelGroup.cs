using Lapassay.Core.Models;

namespace Lapassay.Core;

/// <summary>
/// Runs a set of tests that only make sense together. The graphics tests use it: when one of
/// them fails (no usable graphics card, driver trouble), the processor results that were
/// already measured are kept instead of being thrown away with the whole run.
/// </summary>
public static class KernelGroup
{
    /// <summary>
    /// Returns the results of all tests, or an empty list when one failed and
    /// <paramref name="mayBeSkipped"/> is true. Never returns a part of the group: a graphics
    /// score made from one or two of the three tests could not be compared with a full one.
    /// A cancelled run is always passed on.
    /// </summary>
    public static List<BenchmarkResult> Run(
        string name, bool mayBeSkipped, Action<string> log, params Func<BenchmarkResult>[] kernels)
    {
        var results = new List<BenchmarkResult>(kernels.Length);
        try
        {
            foreach (var kernel in kernels) results.Add(kernel());
            return results;
        }
        catch (Exception ex) when (mayBeSkipped && ex is not OperationCanceledException)
        {
            log($"  The {name} tests could not run and are left out: {ex.Message}");
            return new List<BenchmarkResult>();
        }
    }
}
