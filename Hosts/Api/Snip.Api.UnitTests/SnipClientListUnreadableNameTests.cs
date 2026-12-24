namespace Snip.Api;

/// <summary>A program can hand <c>snip list</c> an argument that holds NUL, which a command line cannot.</summary>
[TestClass]
public sealed class SnipClientListUnreadableNameTests
{
    // ADR-0388: an argument answers as eza answers the same name on standard input.
    [TestMethod]
    public async Task RunAsync_ListWithNamesThatHoldNul_ReportsEachAndListsTheRest()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-api-");
        try
        {
            await File.WriteAllTextAsync(Path.Join(directory.FullName, "a"), "x");
            string reason = OperatingSystem.IsWindows() ? "strings passed to WinAPI cannot contain NULs" : "file name contained an unexpected NUL byte";
            SnipClient client = SnipClients.CreateDefault();
            SnipResult expected = new(2, "a\n", $"\"\\0\": {reason}\n\"b\\0c\": {reason}\n");

            SnipResult arguments = await client.RunAsync(["list", "-1", "\0", "b\0c", directory.FullName]);
            SnipResult input = await client.RunAsync(["list", "-1"], $"\0\nb\0c\n{directory.FullName}\n");

            Assert.AreEqual(expected, arguments);
            Assert.AreEqual(expected, input);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
