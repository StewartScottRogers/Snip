namespace Snip.Fd.Options;

/// <summary>
/// fd 10.5.2's <c>-X</c>/<c>--exec-batch</c>, <c>--batch-size</c> and <c>-j</c>/<c>--threads</c>, with the error
/// texts measured from the pinned fd 10.5.2 binary.
/// </summary>
[TestClass]
public sealed class ExecOptionParsingTests
{
    private const string Footer = "\n\nFor more information, try '--help'.\n";

    private static FdOptions ParseOk(params string[] arguments)
    {
        FdParseResult result = FdCommandLineParser.Parse(arguments, "fd", unix: true);
        Assert.AreEqual(string.Empty, result.ErrorText);
        Assert.IsNotNull(result.Options);
        return result.Options;
    }

    private static void AssertError(string expected, params string[] arguments)
    {
        FdParseResult result = FdCommandLineParser.Parse(arguments, "fd", unix: true);
        Assert.IsNull(result.Options);
        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual(expected, result.ErrorText);
    }

    [TestMethod]
    public void Parse_NoExecOptions_GivesFdDefaults()
    {
        FdOptions options = ParseOk("x");

        Assert.IsEmpty(options.ExecBatchCommands);
        Assert.AreEqual(0UL, options.BatchSize);
        Assert.IsNull(options.Threads);
    }

    [TestMethod]
    public void Parse_ShortAndLongExecBatch_CollectsEachCommand()
    {
        FdOptions options = ParseOk("-X", "echo", ";", "x", "--exec-batch", "wc", "-l");

        Assert.AreEqual("x", options.Pattern);
        Assert.HasCount(2, options.ExecBatchCommands);
        CollectionAssert.AreEqual(new[] { "echo" }, options.ExecBatchCommands[0].ToArray());
        CollectionAssert.AreEqual(new[] { "wc", "-l" }, options.ExecBatchCommands[1].ToArray());
        Assert.IsEmpty(options.ExecCommands);
    }

    [TestMethod]
    public void Parse_BatchSizeWithExecBatch_SetsBatchSize()
    {
        FdOptions options = ParseOk("--batch-size", "2", "-X", "echo");

        Assert.AreEqual(2UL, options.BatchSize);
    }

    [TestMethod]
    public void Parse_BatchSizeWithExec_IsAcceptedAsFdDoes()
    {
        FdOptions options = ParseOk("--batch-size=3", "--batch-size", "2", "-x", "echo");

        Assert.AreEqual(2UL, options.BatchSize);
        Assert.HasCount(1, options.ExecCommands);
    }

    [TestMethod]
    [DataRow(new[] { "-j", "4" })]
    [DataRow(new[] { "-j4" })]
    [DataRow(new[] { "--threads", "4" })]
    [DataRow(new[] { "--threads=9", "--threads", "+4" })]
    public void Parse_Threads_SetsLastValue(string[] arguments)
    {
        Assert.AreEqual(4UL, ParseOk(arguments).Threads);
    }

    [TestMethod]
    [DataRow("abc", "invalid digit found in string", new[] { "-j", "abc", "x" })]
    [DataRow("0", "number would be zero for non-zero type", new[] { "-j", "0", "x" })]
    [DataRow("0", "number would be zero for non-zero type", new[] { "--threads", "0", "x" })]
    [DataRow("", "cannot parse integer from empty string", new[] { "-j", "" })]
    [DataRow("99999999999999999999", "number too large to fit in target type", new[] { "--threads", "99999999999999999999" })]
    public void Parse_InvalidThreads_ReportsFdsInvalidValue(string value, string problem, string[] arguments)
    {
        AssertError($"error: invalid value '{value}' for '--threads <num>': {problem}" + Footer, arguments);
    }

    [TestMethod]
    public void Parse_NonNumberBatchSize_ReportsFdsInvalidValue()
    {
        AssertError(
            "error: invalid value 'abc' for '--batch-size <size>': invalid digit found in string" + Footer,
            "--batch-size", "abc", "-X", "echo");
    }

    [TestMethod]
    [DataRow(new[] { "-X" })]
    [DataRow(new[] { "--exec-batch" })]
    [DataRow(new[] { "x", "-X" })]
    public void Parse_ExecBatchWithoutCommand_ReportsValueRequired(string[] arguments)
    {
        AssertError("error: a value is required for '--exec-batch <cmd>...' but none was supplied" + Footer, arguments);
    }

    [TestMethod]
    [DataRow("--exec <cmd>...", "--exec-batch <cmd>...", "fd --exec <cmd>... [pattern] [path]...", new[] { "-x", "echo", ";", "-X", "echo" })]
    [DataRow("--exec-batch <cmd>...", "--exec <cmd>...", "fd --exec-batch <cmd>... [pattern] [path]...", new[] { "-X", "echo", ";", "-x", "echo" })]
    [DataRow("--exec <cmd>...", "--exec-batch <cmd>...", "fd --hidden --exec <cmd>... <pattern> [path]...", new[] { "-H", "x", "-x", "echo", ";", "-X", "echo" })]
    [DataRow("--exec-batch <cmd>...", "--exec <cmd>...", "fd --batch-size <size> --exec-batch <cmd>... [pattern] [path]...", new[] { "--batch-size", "2", "-X", "echo", ";", "-x", "echo" })]
    [DataRow("--exec-batch <cmd>...", "--exec <cmd>...", "fd --exec-batch <cmd>... [pattern] [path]...", new[] { "-X", "a", ";", "-x", "b", ";", "-X", "c" })]
    [DataRow("--exec <cmd>...", "--exec-batch <cmd>...", "fd --exec <cmd>... --threads <num> [pattern] [path]...", new[] { "-x", "e", ";", "-j", "2", "-X", "e" })]
    public void Parse_ExecWithExecBatch_ReportsFdsConflictNamingTheFirst(string first, string other, string usage, string[] arguments)
    {
        AssertError($"error: the argument '{first}' cannot be used with '{other}'\n\nUsage: {usage}" + Footer, arguments);
    }

    [TestMethod]
    [DataRow("fd --exec-batch <cmd>... --batch-size <size> <pattern> [path]...", new[] { "--batch-size", "2", "x" })]
    [DataRow("fd --exec-batch <cmd>... --batch-size <size> [pattern] [path]...", new[] { "--batch-size", "2" })]
    [DataRow("fd --exec-batch <cmd>... --hidden --batch-size <size> <pattern> <path>...", new[] { "-H", "--batch-size", "2", "x", "y" })]
    [DataRow("fd --exec-batch <cmd>... --threads <num> --batch-size <size> --hidden [pattern] [path]...", new[] { "-j", "4", "--batch-size", "2", "-H" })]
    public void Parse_BatchSizeWithoutExecBatch_ReportsFdsMissingRequiredArgument(string usage, string[] arguments)
    {
        AssertError(
            $"error: the following required arguments were not provided:\n  --exec-batch <cmd>...\n\nUsage: {usage}" + Footer,
            arguments);
    }
}
