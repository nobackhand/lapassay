using System.Globalization;

namespace Lapassay.Core;

/// <summary>
/// Builds run ids and time stamps for file names. Always uses the invariant culture:
/// with the user's own culture a Thai or Saudi Windows would write its local calendar
/// year, and a Finnish one would write "14.32.00" instead of "14:32:00".
/// </summary>
public static class RunNaming
{
    /// <summary>"&lt;ISO timestamp&gt;Z-&lt;host&gt;[-suffix]-&lt;8 characters&gt;".</summary>
    public static string RunId(DateTimeOffset now, string machineName, string suffix = "")
    {
        var stamp = now.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        var middle = string.IsNullOrEmpty(suffix) ? "" : $"-{suffix}";
        return $"{stamp}-{machineName.ToLowerInvariant()}{middle}-{Guid.NewGuid().ToString()[..8]}";
    }

    /// <summary>"20260423T143200Z" — sorts by time and is safe in a file name.</summary>
    public static string FileStamp(DateTimeOffset time) =>
        time.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
}
