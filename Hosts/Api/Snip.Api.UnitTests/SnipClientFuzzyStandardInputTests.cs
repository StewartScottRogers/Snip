namespace Snip.Api;

/// <summary>What <c>fuzzy -f</c> matches for no standard input, an empty one and a filled one (ADR-0584).</summary>
[TestClass]
public sealed class SnipClientFuzzyStandardInputTests
{
    public required TestContext TestContext { get; init; }

    // The working folder is the process's, which a test does not change: --walker-root names the one walked.
    [TestMethod]
    [DataRow(null, true, DisplayName = "none")]
    [DataRow("", false, DisplayName = "empty")]
    [DataRow("other\n", false, DisplayName = "text")]
    public async Task RunAsync_FuzzyFilter_MatchesTheWalkedFilesOnlyWithoutStandardInput(string? standardInput, bool walks)
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("snip-api-fuzzy-");
        try
        {
            await File.WriteAllTextAsync(Path.Join(folder.FullName, "walked.zq"), string.Empty, TestContext.CancellationToken);

            SnipResult result = await SnipClients.CreateDefault()
                .RunAsync(["fuzzy", "-f", "walked.zq$", $"--walker-root={folder.FullName}"], standardInput, TestContext.CancellationToken);

            SnipResult expected = walks
                ? new SnipResult(0, Path.Join(folder.FullName, "walked.zq") + "\n", string.Empty)
                : new SnipResult(1, string.Empty, string.Empty);
            Assert.AreEqual(expected, result);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
