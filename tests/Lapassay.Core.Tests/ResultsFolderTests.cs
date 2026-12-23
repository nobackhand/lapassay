namespace Lapassay.Core.Tests;

public class ResultsFolderTests
{
    [Theory]
    [InlineData(@"C:\Windows\System32")]
    [InlineData(@"c:\windows\system32\")]
    public void ResultsNeverGoIntoTheWindowsFolder(string current) =>
        Assert.Equal(Path.Combine(@"D:\Tools", "results"),
            ResultsFolder.Resolve(current, @"D:\Tools", @"C:\Windows\System32"));

    [Fact]
    public void AnyOtherFolderIsUsedAsBefore() =>
        Assert.Equal("results", ResultsFolder.Resolve(@"D:\Tools", @"D:\Tools", @"C:\Windows\System32"));
}
