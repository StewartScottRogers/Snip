using Snip.Command.Abstractions;

namespace Snip.Fd;

[TestClass]
public sealed class FdCommandTests
{
    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        FdCommand command = new();

        Assert.AreEqual("find", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("fd", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/sharkdp/fd"), command.Upstream.Repository);
    }

    [TestMethod]
    public void Run_BeforeThePort_ReportsNotYetPorted()
    {
        using StringWriter error = new();
        SnipInvocation invocation = new([], TextReader.Null, TextWriter.Null, error, CancellationToken.None);

        int exitCode = new FdCommand().Run(invocation);

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        StringAssert.Contains(error.ToString(), "not yet ported from fd");
    }
}
