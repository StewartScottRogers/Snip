using Snip.Command.Abstractions;

namespace Snip.Bat;

[TestClass]
public sealed class BatCommandTests
{
    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        BatCommand command = new();

        Assert.AreEqual("view", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("bat", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/sharkdp/bat"), command.Upstream.Repository);
    }

    [TestMethod]
    public void Run_BeforeThePort_ReportsNotYetPorted()
    {
        using StringWriter error = new();
        SnipInvocation invocation = new([], TextReader.Null, TextWriter.Null, error, CancellationToken.None);

        int exitCode = new BatCommand().Run(invocation);

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        StringAssert.Contains(error.ToString(), "not yet ported from bat");
    }
}
