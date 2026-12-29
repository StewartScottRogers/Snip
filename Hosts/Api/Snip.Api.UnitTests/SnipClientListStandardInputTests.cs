namespace Snip.Api;

/// <summary>What <c>list</c> without a file lists for no standard input, an empty one and a filled one (ADR-0583).</summary>
[TestClass]
public sealed class SnipClientListStandardInputTests
{
    public required TestContext TestContext { get; init; }

    // The working folder is the process's, which a test does not change: -d names it.
    [TestMethod]
    [DataRow(null, ".\n", DisplayName = "none")]
    [DataRow("", "", DisplayName = "empty")]
    public async Task RunAsync_ListWithNoFile_ListsTheWorkingFolderOnlyWithoutStandardInput(string? standardInput, string expected)
    {
        SnipResult result = await SnipClients.CreateDefault().RunAsync(["list", "-1d", "--color=never"], standardInput, TestContext.CancellationToken);

        Assert.AreEqual(new SnipResult(0, expected, string.Empty), result);
    }

    [TestMethod]
    public async Task RunAsync_ListWithNoFileAndAText_ListsTheNamesInIt()
    {
        SnipResult result = await SnipClients.CreateDefault().RunAsync(["list", "-1d", "--color=never"], "..\n", TestContext.CancellationToken);

        Assert.AreEqual(new SnipResult(0, "..\n", string.Empty), result);
    }
}
