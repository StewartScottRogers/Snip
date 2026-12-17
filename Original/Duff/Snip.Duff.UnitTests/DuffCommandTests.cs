using Snip.Command.Abstractions;

namespace Snip.Duff;

[TestClass]
public sealed class DuffCommandTests
{
    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        DuffCommand command = new();

        Assert.AreEqual("duplicates", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("duff", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/elmindreda/duff"), command.Upstream.Repository);
    }

    [TestMethod]
    public void Run_BeforeThePort_ReportsNotYetPorted()
    {
        using StringWriter error = new();
        SnipInvocation invocation = new([], TextReader.Null, TextWriter.Null, error, CancellationToken.None);

        int exitCode = new DuffCommand().Run(invocation);

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        StringAssert.Contains(error.ToString(), "not yet ported from duff");
    }
}
