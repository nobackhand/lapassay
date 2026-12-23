namespace Lapassay.Core;

/// <summary>
/// Where results are kept: a "results" folder in the current directory. One exception:
/// Windows starts a program that is run as administrator in its own System32 folder, and
/// results have no business there. In that case the folder next to the program is used,
/// which is also where a normal double-click puts them.
/// </summary>
public static class ResultsFolder
{
    const string Name = "results";

    public static string Default =>
        Resolve(Directory.GetCurrentDirectory(), AppContext.BaseDirectory, Environment.SystemDirectory);

    public static string Resolve(string currentDirectory, string programDirectory, string systemDirectory) =>
        systemDirectory.Length > 0 && Trim(currentDirectory).Equals(Trim(systemDirectory), StringComparison.OrdinalIgnoreCase)
            ? Path.Combine(programDirectory, Name)
            : Name;

    static string Trim(string path) => path.TrimEnd('\\', '/');
}
