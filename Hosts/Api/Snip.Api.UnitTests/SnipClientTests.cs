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

    // The finder would take the calling program's console and run commands there (ADR-0185).
    [TestMethod]
    [DataRow("--preview=echo ran")]
    [DataRow("--bind=start:become(echo ran)")]
    public async Task RunAsync_FzfsFinder_IsAnsweredAsWithoutATerminal(string option)
    {
        SnipResult result = await SnipClients.CreateDefault().RunAsync(["fuzzy", "--select-1", option], "a\n");

        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual(string.Empty, result.StandardOutput);
        Assert.AreEqual(OperatingSystem.IsWindows() ? "The handle is invalid.\n" : "inappropriate ioctl for device\n", result.StandardError);
    }
}
