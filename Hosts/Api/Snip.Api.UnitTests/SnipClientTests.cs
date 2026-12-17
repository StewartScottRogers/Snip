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
}
