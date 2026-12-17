using Snip.Command.Abstractions;

namespace Snip.Jq;

[TestClass]
public sealed class JqCommandTests
{
    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        JqCommand command = new();

        Assert.AreEqual("json", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("jq", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/jqlang/jq"), command.Upstream.Repository);
    }

    [TestMethod]
    public void Run_BeforeThePort_ReportsNotYetPorted()
    {
        using StringWriter error = new();
        SnipInvocation invocation = new([], TextReader.Null, TextWriter.Null, error, CancellationToken.None);

        int exitCode = new JqCommand().Run(invocation);

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        StringAssert.Contains(error.ToString(), "not yet ported from jq");
    }
}
