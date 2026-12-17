using Snip.Command.Abstractions;

namespace Snip.Miller;

[TestClass]
public sealed class MillerCommandTests
{
    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        MillerCommand command = new();

        Assert.AreEqual("data", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("Miller", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/johnkerl/miller"), command.Upstream.Repository);
    }

    [TestMethod]
    public void Run_BeforeThePort_ReportsNotYetPorted()
    {
        using StringWriter error = new();
        SnipInvocation invocation = new([], TextReader.Null, TextWriter.Null, error, CancellationToken.None);

        int exitCode = new MillerCommand().Run(invocation);

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        StringAssert.Contains(error.ToString(), "not yet ported from Miller");
    }
}
