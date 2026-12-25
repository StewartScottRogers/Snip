namespace Snip.Api;

/// <summary>
/// The paths among the options of <c>disk</c>, given one that no file can have: one that holds NUL, which a command line cannot hand
/// over, and on Windows one of only spaces. Each run answers with gdu's error, and touches no file.
/// </summary>
[TestClass]
public sealed class SnipClientDiskUnusablePathTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("snip-api-");

    public TestContext TestContext { get; set; } = null!;

    private string Scanned => Path.Join(_directory.FullName, "t");

    private string Kept => Path.Join(Scanned, "kept");

    public void Dispose() => _directory.Delete(recursive: true);

    [TestMethod]
    [DataRow("-f", "Error: opening input file: open ")]
    [DataRow("-X", "Error: open ")]
    [DataRow("-G", "Error: open ")]
    [DataRow("-o", "Error: opening output file: open ")]
    [DataRow("--db", "Error: creating sqlite analyzer: unable to open database file (14)")]
    [DataRow("--read-from-storage --db", "Error: reading the database: ")]
    [DataRow("--log-file", "Error: opening log file: open ")]
    public async Task RunAsync_NulAfterTheNameOfAFile_IsGdusErrorAndKeepsTheFile(string options, string error)
    {
        SnipResult result = await RunAsync([.. options.Split(' '), Kept + "\0x"]);

        Assert.AreEqual((1, string.Empty), (result.ExitCode, result.StandardOutput));
        StringAssert.StartsWith(result.StandardError, error);
        AssertNothingChanged();
    }

    [TestMethod]
    [DataRow("a\0b")]
    [DataRow(" ")]
    public async Task RunAsync_IgnoredDirectoryNoneCanHave_IgnoresNothing(string path)
    {
        SnipResult result = await RunAsync(["-i", path]);

        Assert.AreEqual((0, "          4 kept\n", string.Empty), (result.ExitCode, result.StandardOutput, result.StandardError));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("-f")]
    [DataRow("-X")]
    [DataRow("-G")]
    [DataRow("-o")]
    [DataRow("--db")]
    [DataRow("--read-from-storage --db")]
    [DataRow("--log-file")]
    public async Task RunAsync_OnlySpacesOnWindows_IsGdusErrorAndTouchesNothing(string options)
    {
        SnipResult result = await RunAsync([.. options.Split(' '), " "]);

        Assert.AreEqual(1, result.ExitCode);
        StringAssert.StartsWith(result.StandardError, "Error: ");
        AssertNothingChanged();
    }

    private async Task<SnipResult> RunAsync(string[] options)
    {
        string config = Path.Join(_directory.FullName, "empty.yaml");
        Directory.CreateDirectory(Scanned);
        await File.WriteAllTextAsync(config, string.Empty, TestContext.CancellationToken);
        await File.WriteAllTextAsync(Kept, "kept", TestContext.CancellationToken);
        return await SnipClients.CreateDefault().RunAsync(["disk", "-npa", "--no-prefix", "--config-file", config, .. options, Scanned]);
    }

    private void AssertNothingChanged()
    {
        Assert.AreEqual("kept", File.ReadAllText(Kept));
        Assert.HasCount(3, _directory.GetFileSystemInfos("*", SearchOption.AllDirectories));
    }
}
