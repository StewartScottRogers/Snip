using Snip.Command.Abstractions;

namespace Snip.Ripgrep;

[TestClass]
public sealed class RipgrepCommandTests
{
    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        RipgrepCommand command = new();

        Assert.AreEqual("search", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("ripgrep", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/BurntSushi/ripgrep"), command.Upstream.Repository);
    }

    [TestMethod]
    public void Run_BeforeThePort_ReportsNotYetPorted()
    {
        using StringWriter error = new();
        SnipInvocation invocation = new([], TextReader.Null, TextWriter.Null, error, CancellationToken.None);

        int exitCode = new RipgrepCommand().Run(invocation);

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        StringAssert.Contains(error.ToString(), "not yet ported from ripgrep");
    }
}
