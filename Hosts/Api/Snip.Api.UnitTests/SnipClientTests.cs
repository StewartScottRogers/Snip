namespace Snip.Api;

[TestClass]
public sealed class SnipClientTests
{
    [TestMethod]
    public async Task RunAsync_Version_ReturnsTheVersionOnStandardOutput()
    {
        SnipClient client = SnipClients.CreateDefault();

        SnipResult result = await client.RunAsync(["--version"]);

        Assert.AreEqual(0, result.ExitCode);
        StringAssert.StartsWith(result.StandardOutput, "snip ");
        Assert.AreEqual(string.Empty, result.StandardError);
    }

    [TestMethod]
    public async Task RunAsync_UnknownCommand_ReturnsTheErrorOnStandardError()
    {
        SnipClient client = SnipClients.CreateDefault();

        SnipResult result = await client.RunAsync(["nope"], "ignored input");

        Assert.AreEqual(2, result.ExitCode);
        StringAssert.Contains(result.StandardError, "unknown command 'nope'");
    }

    [TestMethod]
    public async Task RunAsync_Cancelled_ThrowsAndGivesNoResult() =>
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => SnipClients.CreateDefault().RunAsync(["data", "-n", "put", "end{print 1}"], cancellationToken: new CancellationToken(canceled: true)));

    // ADR-0439: the program has no end, and catches every error it can.
    [TestMethod]
    [Timeout(120_000)]
    public async Task RunAsync_JsonCancelledWhileItRuns_Throws()
    {
        using CancellationTokenSource cancelling = new(TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => SnipClients.CreateDefault().RunAsync(["json", "-n", "try last(repeat(1)) catch 1"], cancellationToken: cancelling.Token));
    }

    [TestMethod]
    public async Task RunAsync_ViewOfANameWithANul_GivesAnErrorResult()
    {
        SnipResult result = await SnipClients.CreateDefault().RunAsync(["view", "--no-config", "x\0y"]);

        Assert.AreEqual((1, string.Empty), (result.ExitCode, result.StandardOutput));
        StringAssert.Contains(result.StandardError, "'x^@y': ");
    }

    // BL-482: the messages of --debug come on standard error, as they do at a terminal.
    [TestMethod]
    public async Task RunAsync_SearchWithDebug_TellsWhyAFileIsSkipped()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-api-");
        try
        {
            await File.WriteAllTextAsync(Path.Join(directory.FullName, ".hidden"), "hello\n");
            await File.WriteAllTextAsync(Path.Join(directory.FullName, "shown"), "hello\n");
            SnipClient client = SnipClients.CreateDefault();

            SnipResult plain = await client.RunAsync(["search", "hello", directory.FullName]);
            SnipResult debugged = await client.RunAsync(["search", "--debug", "hello", directory.FullName]);

            Assert.AreEqual(string.Empty, plain.StandardError);
            Assert.AreEqual(plain with { StandardError = debugged.StandardError }, debugged);
            StringAssert.Contains(debugged.StandardError, $": ignoring {Path.Join(directory.FullName, ".hidden")}: Ignore(IgnoreMatch(Hidden))\n");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
