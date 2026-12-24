namespace Snip.Api;

/// <summary>A program can hand over an argument that holds NUL, which a command line cannot.</summary>
[TestClass]
public sealed class SnipClientNulInArgumentTests
{
    // ADR-0382: a name ends at its first NUL, as in duff, whose names are C strings.
    [TestMethod]
    public async Task RunAsync_DuplicatesWithNamesThatHoldNul_EndsEachAtTheNul()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-api-");
        try
        {
            string first = $"{directory.FullName}/a";
            string second = $"{directory.FullName}/b";
            await File.WriteAllTextAsync(first, "same");
            await File.WriteAllTextAsync(second, "same");
            SnipClient client = SnipClients.CreateDefault();
            SnipResult cluster = new(0, $"2\n{first}\n{second}\n", $"duff: {directory.FullName}/gone: No such file or directory\n");

            SnipResult arguments = await client.RunAsync(["duplicates", "-f", "%n", $"{first}\0x", "\0", $"{directory.FullName}/gone\0", $"{second}\0"]);
            SnipResult input = await client.RunAsync(["duplicates", "-f", "%n"], $"{first}\0x\n\0\n{directory.FullName}/gone\0\n{second}\0\n");

            Assert.AreEqual(cluster, arguments);
            Assert.AreEqual(cluster, input);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
