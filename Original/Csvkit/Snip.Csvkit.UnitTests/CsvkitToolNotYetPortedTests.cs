using Snip.Command.Abstractions;

namespace Snip.Csvkit;

[TestClass]
public sealed class CsvkitToolNotYetPortedTests
{
    [TestMethod]
    public void Tool_NamesItselfAfterSnipCsv_AndKeepsTheCommandsSummaryAndUpstream()
    {
        CsvkitCommand command = new();

        CsvkitToolNotYetPorted tool = new(command, "sql2csv");

        Assert.AreEqual("csv sql2csv", tool.Name);
        Assert.AreEqual(command.Summary, tool.Summary);
        Assert.AreSame(command.Upstream, tool.Upstream);
        Assert.IsFalse(((ISnipCommand)tool).IsPorted);
    }

    [TestMethod]
    public void Run_Always_ReportsNotYetPorted()
    {
        using StringWriter error = new();
        SnipInvocation invocation = new([], TextReader.Null, TextWriter.Null, error, CancellationToken.None);

        int exitCode = new CsvkitToolNotYetPorted(new CsvkitCommand(), "csvpy").Run(invocation);

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        Assert.AreEqual("snip csv csvpy: not yet ported from csvkit.", error.ToString().TrimEnd());
    }
}
