namespace Snip.Api;

/// <summary>What an omitted, a <see langword="null"/>, an empty and a filled standard input each mean (ADR-0581).</summary>
[TestClass]
public sealed class SnipClientStandardInputTests
{
    private DirectoryInfo directory = null!;

    public required TestContext TestContext { get; init; }

    [TestInitialize]
    public void CreateFixture()
    {
        directory = Directory.CreateTempSubdirectory("snip-api-input-");
        File.WriteAllText(Path.Join(directory.FullName, "file"), "TODO\n");
    }

    [TestCleanup]
    public void DeleteFixture() => directory.Delete(recursive: true);

    [TestMethod]
    public async Task RunAsync_SearchWithEmptyStandardInput_SearchesItAndReadsNoFile()
    {
        SnipResult result = await SnipClients.CreateDefault().RunAsync(["search", "--debug", "TODO"], string.Empty, TestContext.CancellationToken);

        Assert.AreEqual((1, string.Empty), (result.ExitCode, result.StandardOutput));
        StringAssert.Contains(result.StandardError, "heuristic chose to search stdin");
    }

    // The working folder is the process's, which a test does not change: --debug tells what a search without a path chose.
    [TestMethod]
    [DataRow(false, DisplayName = "omitted")]
    [DataRow(true, DisplayName = "null")]
    public async Task RunAsync_SearchWithNoStandardInput_SearchesTheWorkingFolder(bool givesNull)
    {
        SnipClient client = SnipClients.CreateDefault();
        string[] arguments = ["search", "--debug", "--max-depth", "0", "TODO"];

        SnipResult result = givesNull
            ? await client.RunAsync(arguments, standardInput: null, TestContext.CancellationToken)
            : await client.RunAsync(arguments, cancellationToken: TestContext.CancellationToken);

        StringAssert.Contains(result.StandardError, "heuristic chose to search ./");
    }

    [TestMethod]
    [DataRow(null, DisplayName = "null")]
    [DataRow("", DisplayName = "empty")]
    [DataRow("nothing\n", DisplayName = "text")]
    public async Task RunAsync_SearchWithAPath_SearchesThePathWhateverStandardInputIs(string? standardInput)
    {
        SnipResult result = await SnipClients.CreateDefault().RunAsync(["search", "--no-filename", "TODO", directory.FullName], standardInput, TestContext.CancellationToken);

        Assert.AreEqual(new SnipResult(0, "TODO\n", string.Empty), result);
    }

    [TestMethod]
    public async Task RunAsync_SearchWithAFilledStandardInput_SearchesIt()
    {
        SnipResult result = await SnipClients.CreateDefault().RunAsync(["search", "TODO"], "a TODO\nb\n", TestContext.CancellationToken);

        Assert.AreEqual(new SnipResult(0, "a TODO\n", string.Empty), result);
    }

    [TestMethod]
    [DataRow(null, DisplayName = "null")]
    [DataRow("", DisplayName = "empty")]
    public async Task RunAsync_SearchOfDash_SearchesStandardInput(string? standardInput)
    {
        SnipResult result = await SnipClients.CreateDefault().RunAsync(["search", "TODO", "-"], standardInput, TestContext.CancellationToken);

        Assert.AreEqual(new SnipResult(1, string.Empty, string.Empty), result);
    }

    [TestMethod]
    [DataRow("json", ".", null)]
    [DataRow("json", ".", "")]
    [DataRow("data", "cat", null)]
    [DataRow("data", "cat", "")]
    [DataRow("view", "--no-config", null)]
    [DataRow("view", "--no-config", "")]
    [DataRow("fuzzy", "-fa", "")]
    [DataRow("list", "-1", "")]
    [DataRow("duplicates", "-t", null)]
    [DataRow("duplicates", "-t", "")]
    public async Task RunAsync_ACommandThatReadsStandardInput_WritesNothingForNoneAndForEmpty(string command, string argument, string? standardInput)
    {
        SnipResult result = await SnipClients.CreateDefault().RunAsync([command, argument], standardInput, TestContext.CancellationToken);

        Assert.AreEqual((string.Empty, string.Empty), (result.StandardOutput, result.StandardError));
    }

    [TestMethod]
    public async Task RunAsync_CsvWithNoFile_SaysThereIsNoInputOnlyWithoutStandardInput()
    {
        SnipClient client = SnipClients.CreateDefault();

        SnipResult none = await client.RunAsync(["csv", "csvstat"], cancellationToken: TestContext.CancellationToken);
        SnipResult empty = await client.RunAsync(["csv", "csvstat"], string.Empty, TestContext.CancellationToken);

        StringAssert.Contains(none.StandardError, "You must provide an input file or piped data.");
        Assert.DoesNotContain("You must provide", empty.StandardError);
    }
}
