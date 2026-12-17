using Snip.Command.Abstractions;

namespace Snip.Fzf;

[TestClass]
public sealed class FzfCommandTests
{
    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        FzfCommand command = new();

        Assert.AreEqual("fuzzy", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("fzf", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/junegunn/fzf"), command.Upstream.Repository);
    }

    [TestMethod]
    public void Run_BeforeThePort_ReportsNotYetPorted()
    {
        using StringWriter error = new();
        SnipInvocation invocation = new([], TextReader.Null, TextWriter.Null, error, CancellationToken.None);

        int exitCode = new FzfCommand().Run(invocation);

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        StringAssert.Contains(error.ToString(), "not yet ported from fzf");
    }
}
