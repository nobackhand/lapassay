using Lapassay.Core.Models;

namespace Lapassay.Core.Sustained;

/// <summary>The one-line answer of a sustained run, worded the same in the window, the report and the command line.</summary>
public static class SustainedVerdict
{
    /// <summary>
    /// A run that was stopped within the first 30 seconds has nothing to compare: all windows
    /// are zero. That must not read as "no throttling".
    /// </summary>
    public static bool HasEnoughData(ThrottleVerdict v) =>
        v.FirstWindowCpuGflops > 0 || v.FirstWindowGpuGflops > 0;

    public static string Headline(ThrottleVerdict v) =>
        !HasEnoughData(v) ? "Stopped too early to tell"
        : v.Throttled ? "Throttle detected"
        : "No significant throttling";

    public const string TooShortDetail =
        "The test compares the first 30 seconds with the end of the run, so it has to run for more than 30 seconds. A few minutes are better.";
}
