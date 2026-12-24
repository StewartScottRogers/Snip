namespace Snip.Api;

/// <summary>Windows drops a dot at the end of a name, so <c>a.</c> would open <c>a</c>, and a file without a copy be reported as one (ADR-0382).</summary>
[TestClass]
public sealed class SnipClientExactFileNameTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task RunAsync_DuplicatesOfNamesThatDifferByADot_ReadsEachFile()
    {
        string directory = Directory.CreateTempSubdirectory("snip-api-").FullName;
        try
        {
            await File.WriteAllTextAsync($@"\\?\{directory}\a", "one-1");
            await File.WriteAllTextAsync($@"\\?\{directory}\a.", "two-2");
            SnipClient client = SnipClients.CreateDefault();
            SnipResult noCluster = new(0, string.Empty, string.Empty);

            Assert.AreEqual(noCluster, await client.RunAsync(["duplicates", "-r", directory]));
            Assert.AreEqual(noCluster, await client.RunAsync(["duplicates", $"{directory}/a", $"{directory}/a."]));
            Assert.AreEqual(noCluster, await client.RunAsync(["duplicates"], $"{directory}/a\n{directory}/a.\n"));
        }
        finally
        {
            // Without the prefix, deleting "a." would delete "a" and leave "a." behind.
            Directory.Delete($@"\\?\{directory}", recursive: true);
        }
    }
}
