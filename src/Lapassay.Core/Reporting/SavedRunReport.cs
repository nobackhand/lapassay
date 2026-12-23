using System.Text.Json;
using Lapassay.Core.Models;

namespace Lapassay.Core.Reporting;

/// <summary>
/// Turns a saved result file (single run or sustained run) into an HTML report.
/// Shared by the command line and the window.
/// </summary>
public static class SavedRunReport
{
    /// <summary>
    /// Writes the report and returns its path. Without <paramref name="outPath"/> the normal
    /// report goes next to the JSON under the same name. The anonymized one gets a name of
    /// its own: the JSON's name contains the computer name, so reusing it would give away
    /// what the report hides, and would overwrite the full report.
    /// </summary>
    /// <exception cref="InvalidDataException">The file is damaged or is not a Lapassay result.</exception>
    public static string Write(string jsonPath, string? outPath = null, bool anonymize = false)
    {
        var json = File.ReadAllText(jsonPath);
        try
        {
            using var doc = JsonDocument.Parse(json);
            string html;
            DateTimeOffset capturedAt;
            if (doc.RootElement.TryGetProperty("verdict", out _))
            {
                var run = JsonReport.DeserializeSustained(json);
                html = HtmlReport.Generate(run, anonymize);
                capturedAt = run.Environment.CapturedAt;
            }
            else
            {
                var run = JsonReport.Deserialize(json);
                html = HtmlReport.Generate(run, anonymize);
                capturedAt = run.Environment.CapturedAt;
            }

            outPath ??= anonymize
                ? AnonymizedPath(jsonPath, capturedAt)
                : Path.ChangeExtension(jsonPath, ".html");
            var dir = Path.GetDirectoryName(outPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(outPath, html);
            return outPath;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException
                                       or NullReferenceException or ArgumentNullException)
        {
            // Not JSON at all, not an object, or an object without the parts a result has.
            throw new InvalidDataException(
                $"{Path.GetFileName(jsonPath)} is damaged or is not a Lapassay result file.", ex);
        }
    }

    static string AnonymizedPath(string jsonPath, DateTimeOffset capturedAt) =>
        Path.Combine(Path.GetDirectoryName(jsonPath) ?? "",
            $"lapassay-{RunNaming.FileStamp(capturedAt)}-anonymized.html");
}
