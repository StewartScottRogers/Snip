using System.Text;
using Snip.Command.Abstractions;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit;

[TestClass]
public sealed class CsvkitCommandTests
{
    private const string UsageLine =
        "usage: snip csv {csvclean,csvcut,csvformat,csvgrep,csvjoin,csvjson,csvlook,csvpy,csvsort,csvsql,csvstack,csvstat,in2csv,sql2csv} [arguments ...]\n";

    // csvkit's examples/dummy.csv and examples/dummy3.csv.
    private static readonly Dictionary<string, string> Files = new(StringComparer.Ordinal)
    {
        ["dummy.csv"] = "a,b,c\n1,2,3\n",
        ["dummy3.csv"] = "a,b,c\n1,2,3\n1,4,5\n",
        ["test.json"] = """[{"a": 1, "b": "x"}, {"a": 2, "b": "y"}]""",
    };

    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        CsvkitCommand command = new();

        Assert.AreEqual("csv", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("csvkit", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/wireservice/csvkit"), command.Upstream.Repository);
        Assert.IsTrue(command.IsPorted);
    }

    [TestMethod]
    [DataRow("csvclean")]
    [DataRow("csvcut")]
    [DataRow("csvformat")]
    [DataRow("csvgrep")]
    [DataRow("csvjoin")]
    [DataRow("csvjson")]
    [DataRow("csvlook")]
    [DataRow("csvpy")]
    [DataRow("csvsort")]
    [DataRow("csvsql")]
    [DataRow("csvstack")]
    [DataRow("csvstat")]
    [DataRow("in2csv")]
    [DataRow("sql2csv")]
    public void AiHelp_EveryCsvkitTool_IsListed(string toolName)
    {
        string aiHelp = new CsvkitCommand().AiHelp;

        StringAssert.Contains(aiHelp, $"`{toolName}`");
    }

    // Expected outputs follow csvkit 2.2.0's own tests (tests/test_utilities/test_<tool>.py) on its example files.
    [TestMethod]
    [DataRow(new[] { "csvclean", "--length-mismatch", "dummy.csv" }, "a,b,c\n1,2,3\n")]
    [DataRow(new[] { "csvcut", "-c", "1,3", "dummy.csv" }, "a,c\n1,3\n")]
    [DataRow(new[] { "csvcut", "-n", "dummy.csv" }, "  1: a\n  2: b\n  3: c\n")]
    [DataRow(new[] { "csvformat", "-D", "|", "dummy.csv" }, "a|b|c\n1|2|3\n")]
    [DataRow(new[] { "csvgrep", "-c", "1", "-m", "1", "dummy.csv" }, "a,b,c\n1,2,3\n")]
    [DataRow(new[] { "csvjoin", "-c", "a", "dummy.csv", "dummy.csv" }, "a,b,c,b2,c2\nTrue,2,3,2,3\n")]
    [DataRow(new[] { "csvjson", "dummy.csv" }, """[{"a": true, "b": 2.0, "c": 3.0}]""")]
    [DataRow(new[] { "csvlook", "dummy3.csv" }, "|    a | b | c |\n| ---- | - | - |\n| True | 2 | 3 |\n| True | 4 | 5 |\n")]
    [DataRow(new[] { "csvsort", "-c", "2", "-r", "dummy3.csv" }, "a,b,c\nTrue,4,5\nTrue,2,3\n")]
    [DataRow(new[] { "csvstack", "dummy.csv", "dummy.csv" }, "a,b,c\n1,2,3\n1,2,3\n")]
    [DataRow(new[] { "csvstat", "--count", "dummy3.csv" }, "2\n")]
    [DataRow(new[] { "in2csv", "-f", "json", "test.json" }, "a,b\n1,x\n2,y\n")]
    public void Run_PortedTool_WritesThatToolsOutput(string[] arguments, string expectedOutput)
    {
        (int exitCode, string output, string error) = Run(arguments);

        Assert.AreEqual(0, exitCode, error);
        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_ToolWithoutFile_ReadsTheInvocationsStandardInput()
    {
        (int exitCode, string output, _) = Run(["csvcut", "-c", "2"], "a,b\n1,2\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("b\n2\n", output);
    }

    [TestMethod]
    public void Run_ToolsArgumentError_IsTheToolsOwnUsageErrorAndExitCode()
    {
        (int exitCode, string output, string error) = Run(["csvcut", "--bogus"]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        StringAssert.StartsWith(error, "usage: csvcut ");
        StringAssert.EndsWith(error, "csvcut: error: unrecognized arguments: --bogus\n");
    }

    [TestMethod]
    public void Run_ToolsVersion_NamesTheTool()
    {
        (int exitCode, string output, _) = Run(["csvstat", "-V"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("csvstat 2.2.0\n", output);
    }

    [TestMethod]
    public void Run_NoTool_WritesTheUsageLineAndExits2()
    {
        (int exitCode, string output, string error) = Run([]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(UsageLine + "snip csv: error: the following arguments are required: tool\n", error);
    }

    [TestMethod]
    public void Run_UnknownTool_WritesTheUsageLineAndExits2()
    {
        (int exitCode, string output, string error) = Run(["cut", "-c", "1"]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(
            UsageLine + "snip csv: error: argument tool: invalid choice: 'cut' (choose from csvclean, csvcut, csvformat, csvgrep, csvjoin, csvjson, csvlook, csvpy, csvsort, csvsql, csvstack, csvstat, in2csv, sql2csv)\n",
            error);
    }

    [TestMethod]
    [DataRow("csvsql")]
    [DataRow("sql2csv")]
    [DataRow("csvpy")]
    public void Run_ToolNotYetPorted_AnswersThroughNotYetPorted(string toolName)
    {
        (int exitCode, string output, string error) = Run([toolName, "dummy.csv"]);

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual($"snip csv {toolName}: not yet ported from csvkit.\n", error.ReplaceLineEndings("\n"));
    }

    [TestMethod]
    public void Run_NullInvocation_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new CsvkitCommand().Run(null!));
    }

    private static (int ExitCode, string Output, string Error) Run(string[] arguments, string standardInput = "")
    {
        CsvkitToolEnvironment environment = new(
            _ => null,
            false,
            false,
            0,
            path => Files.TryGetValue(path, out string? text) ? new MemoryStream(Encoding.UTF8.GetBytes(text)) : throw new FileNotFoundException(path));
        using StringWriter output = new();
        using StringWriter error = new();
        SnipInvocation invocation = new(arguments, new StringReader(standardInput), output, error, CancellationToken.None);

        int exitCode = new CsvkitCommand(_ => environment).Run(invocation);

        return (exitCode, output.ToString(), error.ToString());
    }
}
