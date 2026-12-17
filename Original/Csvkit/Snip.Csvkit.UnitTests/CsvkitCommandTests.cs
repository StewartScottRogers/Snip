using Snip.Command.Abstractions;

namespace Snip.Csvkit;

[TestClass]
public sealed class CsvkitCommandTests
{
    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        CsvkitCommand command = new();

        Assert.AreEqual("csv", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("csvkit", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/wireservice/csvkit"), command.Upstream.Repository);
    }

    [TestMethod]
    public void Run_BeforeThePort_ReportsNotYetPorted()
    {
        using StringWriter error = new();
        SnipInvocation invocation = new([], TextReader.Null, TextWriter.Null, error, CancellationToken.None);

        int exitCode = new CsvkitCommand().Run(invocation);

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        StringAssert.Contains(error.ToString(), "not yet ported from csvkit");
    }
}
