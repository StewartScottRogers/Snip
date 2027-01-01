using Snip.Command.Abstractions;

namespace Snip.Cli;

[TestClass]
public sealed class AiHelpWriterTests
{
    private static readonly string NewLine = Environment.NewLine;

    private sealed class UnportedCommand : ISnipCommand
    {
        public string Name => "json";

        public string Summary => "Query JSON";

        public UpstreamReference Upstream { get; } = new("jq", new Uri("https://github.com/jqlang/jq"));

        public int Run(SnipInvocation invocation) => NotYetPorted.Report(this, invocation);
    }

    private sealed class PortedCommand : ISnipCommand
    {
        public string Name => "find";

        public string Summary => "Find entries in the file system";

        public UpstreamReference Upstream { get; } = new("fd", new Uri("https://github.com/sharkdp/fd"));

        public bool IsPorted => true;

        public string AiHelp => "### Options" + NewLine + NewLine + "- `-e <ext>`: filter by extension" + NewLine;

        public int Run(SnipInvocation invocation) => SnipExitCodes.Success;
    }

    private static readonly IReadOnlyList<ISnipCommand> Commands = [new PortedCommand(), new UnportedCommand()];

    private static (int ExitCode, string Output, string Error) Write(params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = AiHelpWriter.Write(Commands, arguments, output, error);
        return (exitCode, output.ToString(), error.ToString());
    }

    [TestMethod]
    public void Write_NoCategory_ListsOneCategoryPerCommandAndTheSnipCategories()
    {
        (int exitCode, string output, string error) = Write();

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        Assert.AreEqual(string.Empty, error);
        StringAssert.StartsWith(output, "# snip --ai-help" + NewLine);
        StringAssert.Contains(output, "## Categories");
        StringAssert.Contains(output, "- `find`: `snip find`, Find entries in the file system (from fd, ported)" + NewLine);
        StringAssert.Contains(output, "- `json`: `snip json`, Query JSON (from jq, not yet ported)" + NewLine);
        StringAssert.Contains(output, "- `exit-codes`:");
        StringAssert.Contains(output, "- `output`:");
        StringAssert.Contains(output, "`snip --ai-help all`");
        Assert.IsFalse(output.Contains("### Options", StringComparison.Ordinal), "The category list carries no command's own help.");
    }

    [TestMethod]
    public void Write_All_PrintsEverySectionInOrder()
    {
        (int exitCode, string output, string error) = Write("all");

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        Assert.AreEqual(string.Empty, error);
        StringAssert.StartsWith(output, "# snip --ai-help all" + NewLine);
        string[] headings = ["## snip find", "### Options", "## snip json", "## Exit codes", "## Output"];
        int previous = -1;
        foreach (string heading in headings)
        {
            int index = output.IndexOf(heading, StringComparison.Ordinal);
            Assert.IsTrue(index > previous, $"'{heading}' is missing or out of order.");
            previous = index;
        }
    }

    [TestMethod]
    public void Write_PortedCommand_PrintsItsStatusAndItsOwnHelp()
    {
        (int exitCode, string output, _) = Write("find");

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        Assert.AreEqual(
            "## snip find" + NewLine + NewLine
            + "Find entries in the file system" + NewLine + NewLine
            + "- Upstream: fd (https://github.com/sharkdp/fd)" + NewLine
            + "- Status: ported" + NewLine + NewLine
            + "### Options" + NewLine + NewLine
            + "- `-e <ext>`: filter by extension" + NewLine,
            output);
    }

    [TestMethod]
    public void Write_UnportedCommand_MarksItNotYetPortedAndItsExitCode()
    {
        (int exitCode, string output, _) = Write("json");

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        Assert.AreEqual(
            "## snip json" + NewLine + NewLine
            + "Query JSON" + NewLine + NewLine
            + "- Upstream: jq (https://github.com/jqlang/jq)" + NewLine
            + "- Status: not yet ported" + NewLine
            + "- `snip json` exits 2 with a message on standard error until it is ported." + NewLine,
            output);
    }

    private sealed class CommandWithHelp(string aiHelp) : ISnipCommand
    {
        public string Name => "csv";

        public string Summary => "Work with CSV";

        public UpstreamReference Upstream { get; } = new("csvkit", new Uri("https://github.com/wireservice/csvkit"));

        public bool IsPorted => true;

        public string AiHelp => aiHelp;

        public int Run(SnipInvocation invocation) => SnipExitCodes.Success;
    }

    [TestMethod]
    [DataRow("## snip csv (csvkit 2.2.0)\n\nUsage: x\n", "## snip csv (csvkit 2.2.0)", "Usage: x")]
    [DataRow("## snip csv (csvkit 2.2.0)\r\n\r\nUsage: x\r\n", "## snip csv (csvkit 2.2.0)", "Usage: x")]
    [DataRow("## snip csv\nUsage: x", "## snip csv", "Usage: x")]
    [DataRow("## snip csv (csvkit 2.2.0)", "## snip csv (csvkit 2.2.0)", "")]
    [DataRow("## snip csvs", "## snip csv", "## snip csvs")]
    public void Write_HelpWithItsOwnHeading_PrintsThatHeadingOnceAboveTheStatus(string aiHelp, string heading, string rest)
    {
        using StringWriter output = new();

        int exitCode = AiHelpWriter.Write([new CommandWithHelp(aiHelp)], ["csv"], output, TextWriter.Null);

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        Assert.AreEqual(
            heading + NewLine + NewLine
            + "Work with CSV" + NewLine + NewLine
            + "- Upstream: csvkit (https://github.com/wireservice/csvkit)" + NewLine
            + "- Status: ported" + NewLine
            + (rest.Length > 0 ? NewLine + rest + NewLine : string.Empty),
            output.ToString());
    }

    [TestMethod]
    public void Write_ExitCodes_PrintsSnipsOwnExitCodes()
    {
        (int exitCode, string output, _) = Write("exit-codes");

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        StringAssert.StartsWith(output, "## Exit codes" + NewLine);
        StringAssert.Contains(output, "- `0`: success");
        StringAssert.Contains(output, "- `2`: the command line was not understood");
    }

    [TestMethod]
    public void Write_Output_NamesWhatEachCommandWritesForAProgramAndNoOptionOfSnipsOwn()
    {
        (int exitCode, string output, _) = Write("output");

        Assert.AreEqual(SnipExitCodes.Success, exitCode);
        StringAssert.StartsWith(output, "## Output" + NewLine);
        StringAssert.Contains(output, "`snip search --json TODO src`");
        StringAssert.Contains(output, "`snip data --icsv --ojson cat data.csv`");
        StringAssert.Contains(output, "`snip list`, `snip view` and `snip diff` write text only." + NewLine);
        Assert.IsFalse(output.Contains("--output", StringComparison.Ordinal), "No command takes --output text|json.");
        Assert.AreEqual(output.ReplaceLineEndings(NewLine), output);
    }

    [TestMethod]
    [DataRow(new[] { "nope" }, "nope")]
    [DataRow(new[] { "find", "json" }, "find json")]
    public void Write_UnknownCategoryOrMoreThanOne_IsAUsageErrorOnStandardError(string[] arguments, string shown)
    {
        (int exitCode, string output, string error) = Write(arguments);

        Assert.AreEqual(SnipExitCodes.UsageError, exitCode);
        Assert.AreEqual(string.Empty, output);
        StringAssert.Contains(error, $"snip: unknown --ai-help category '{shown}'");
    }

    [TestMethod]
    public void Write_NullArgument_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => AiHelpWriter.Write(null!, [], TextWriter.Null, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => AiHelpWriter.Write(Commands, null!, TextWriter.Null, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => AiHelpWriter.Write(Commands, [], null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => AiHelpWriter.Write(Commands, [], TextWriter.Null, null!));
    }
}
