using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace Lapassay.Core.Tests;

/// <summary>
/// The README promises "no telemetry, no network calls". These tests read the compiled Core
/// library, so they also run where the graphics tests cannot.
/// </summary>
public class OfflinePromiseTests
{
    static (List<string> Members, List<string> Types) References()
    {
        using var file = File.OpenRead(typeof(LapassayVersion).Assembly.Location);
        using var pe = new PEReader(file);
        var md = pe.GetMetadataReader();
        return (
            md.MemberReferences.Select(h => md.GetString(md.GetMemberReference(h).Name)).ToList(),
            md.TypeReferences.Select(h => md.GetTypeReference(h))
                .Select(t => $"{md.GetString(t.Namespace)}.{md.GetString(t.Name)}").ToList());
    }

    /// <summary>The official Windows builds of ONNX Runtime hand usage events to Windows unless told not to.</summary>
    [Fact]
    public void OnnxRuntimeTelemetryIsSwitchedOff() =>
        Assert.Contains("DisableTelemetryEvents", References().Members);

    [Fact]
    public void CoreUsesNoNetworkTypes() =>
        Assert.DoesNotContain(References().Types, t => t.StartsWith("System.Net.", StringComparison.Ordinal));
}
