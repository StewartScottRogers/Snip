using Snip.Command.Abstractions;

namespace Snip.Api;

/// <summary>
/// .NET reads a byte of the working folder's path that is not UTF-8 as U+FFFD and makes a relative path absolute from that, so a command
/// that opens its files through .NET would read and rewrite the files of the folder whose name holds U+FFFD there. Such a command is not
/// run; one that opens by bytes reads its own folder (ADR-0491).
/// </summary>
[TestClass]
[DoNotParallelize]
[OSCondition(OperatingSystems.Linux)]
public sealed class SnipClientUnreadableWorkingFolderTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("csv", "csvlook", "f")]
    [DataRow("data", "--json", "cat", "f")]
    [DataRow("data", "-I", "--json", "put", "$x = 1", "f")]
    [DataRow("data", "-n", "put", "end { tee > \"f\", {\"x\": 1} }")]
    [DataRow("fuzzy", "--preview", "cat f", "--filter", "x")]
    [DataRow("json", ".", "f")]
    [DataRow("view", "f")]
    public async Task RunAsync_RelativePathInAWorkingFolderThatIsNotUtf8_NeitherReadsNorWritesTheFolderBesideIt(params string[] args)
    {
        using UnreadableWorkingFolder folders = new();

        SnipResult result = await SnipClients.CreateDefault().RunAsync(args, cancellationToken: TestContext.CancellationToken);

        Assert.AreEqual(
            (SnipExitCodes.UsageError, string.Empty, $"snip {args[0]}: the working folder's path is not UTF-8, so the files of another folder could be taken for those in it; nothing was done.\n"),
            (result.ExitCode, result.StandardOutput, result.StandardError));
        Assert.AreEqual((UnreadableWorkingFolder.Mine, UnreadableWorkingFolder.Beside), (folders.MineText, folders.BesideText));
    }

    [TestMethod]
    [DataRow("duplicates", "-a", "f", "f")]
    [DataRow("find", "-X", "nothing-is-run-for-no-match", ";", "no-such-name")]
    [DataRow("search", "folder", "f")]
    [DataRow("search", "folder")]
    public async Task RunAsync_CommandThatOpensByBytesInSuchAFolder_DoesNotReadTheFolderBesideIt(params string[] args)
    {
        using UnreadableWorkingFolder folders = new();

        SnipResult result = await SnipClients.CreateDefault().RunAsync(args, cancellationToken: TestContext.CancellationToken);

        Assert.DoesNotContain("beside", result.StandardOutput);
        Assert.DoesNotContain("not UTF-8", result.StandardError);
        Assert.AreEqual((UnreadableWorkingFolder.Mine, UnreadableWorkingFolder.Beside), (folders.MineText, folders.BesideText));
    }

    [TestMethod]
    public async Task RunAsync_SearchInSuchAFolder_ReadsItsOwnFile()
    {
        using UnreadableWorkingFolder folders = new();

        SnipResult result = await SnipClients.CreateDefault().RunAsync(["search", "folder", "f"], cancellationToken: TestContext.CancellationToken);

        Assert.AreEqual((0, UnreadableWorkingFolder.Mine), (result.ExitCode, result.StandardOutput));
    }

    [TestMethod]
    public async Task RunAsync_ArgumentThatIsNotUtf8_OpensNoFile()
    {
        SnipResult result = await SnipClients.CreateDefault().RunAsync(["view", "bad\uDCFF"], cancellationToken: TestContext.CancellationToken);

        Assert.AreEqual(
            (SnipExitCodes.UsageError, "snip view: argument 1 after 'view' is not UTF-8, so the file whose name holds U+FFFD in its place could be taken for it; nothing was done.\n"),
            (result.ExitCode, result.StandardError));
    }
}
