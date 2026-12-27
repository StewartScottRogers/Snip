namespace Snip.Fd.Options;

/// <summary>Parsing of <c>-q</c>, <c>--max-results</c>, <c>-1</c> and <c>--max-buffer-time</c>. Each answer was measured on fd 10.5.2.</summary>
[TestClass]
public sealed class ResultLimitParsingTests
{
    private const string Footer = "\n\nFor more information, try '--help'.\n";

    [TestMethod]
    [DataRow("-q")]
    [DataRow("--quiet")]
    [DataRow("--has-results")]
    public void Parse_QuietAndItsAlias_LimitTheSearchToOneResult(string argument)
    {
        FdOptions options = Parse(argument, argument);

        Assert.IsTrue(options.Quiet);
        Assert.AreEqual(1UL, options.ResultLimit);
    }

    [TestMethod]
    [DataRow("", null)]
    [DataRow("--max-results 3", 3UL)]
    [DataRow("--max-results=0", null)]
    [DataRow("-1", 1UL)]
    [DataRow("-1 -1", 1UL)]
    [DataRow("--max-results 5 --max-results 3", 3UL)]
    [DataRow("-1 --max-results 3", 3UL)]
    [DataRow("--max-results 3 -1", 1UL)]
    [DataRow("-1 --max-results 0", null)]
    [DataRow("-q -1", 1UL)]
    [DataRow("--max-results 2 -q -1", 1UL)]
    public void Parse_TheLimitOptions_GiveTheLastOnesLimit(string commandLine, object? expected) =>
        Assert.AreEqual((ulong?)expected, Parse(commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ResultLimit);

    [TestMethod]
    [DataRow("--max-buffer-time 0")]
    [DataRow("--max-buffer-time=+5 --max-buffer-time 1000")]
    public void Parse_MaxBufferTime_ChangesNothing(string commandLine) =>
        Assert.AreEqual(Parse().ResultLimit, Parse(commandLine.Split(' ')).ResultLimit);

    [TestMethod]
    [DataRow("-q --batch-size 2")]
    [DataRow("-1 --batch-size 2")]
    [DataRow("--max-results 0 --batch-size 2")]
    public void Parse_BatchSizeBesideALimit_NeedsNoExecBatch(string commandLine) => Assert.AreEqual(2UL, Parse(commandLine.Split(' ')).BatchSize);

    [TestMethod]
    [DataRow("--max-results x", "invalid value 'x' for '--max-results <count>': invalid digit found in string")]
    [DataRow("--max-results=", "invalid value '' for '--max-results <count>': cannot parse integer from empty string")]
    [DataRow("--max-results -1", "a value is required for '--max-results <count>' but none was supplied")]
    [DataRow("--max-buffer-time x", "invalid value 'x' for '--max-buffer-time <MAX_BUFFER_TIME>': invalid digit found in string")]
    [DataRow("--max-buffer-time", "a value is required for '--max-buffer-time <MAX_BUFFER_TIME>' but none was supplied")]
    public void Parse_ALimitThatIsNoNumber_IsRefused(string commandLine, string message) => AssertError($"error: {message}{Footer}", commandLine.Split(' '));

    [TestMethod]
    [DataRow("-q --max-results 1 a", "'--quiet' cannot be used with '--max-results <count>'", "--quiet <pattern> [path]...")]
    [DataRow("--max-results 0 -q", "'--max-results <count>' cannot be used with '--quiet'", "--max-results <count> [pattern] [path]...")]
    [DataRow("-q -1 --max-results 2", "'--quiet' cannot be used with '--max-results <count>'", "--quiet [pattern] [path]...")]
    [DataRow("-x echo ; -q", "'--exec <cmd>...' cannot be used with '--quiet'", "--exec <cmd>... [pattern] [path]...")]
    [DataRow("-X echo ; -1", "'--exec-batch <cmd>...' cannot be used with '-1'", "--exec-batch <cmd>... [pattern] [path]...")]
    [DataRow("-x echo ; --max-results 1", "'--exec <cmd>...' cannot be used with '--max-results <count>'", "--exec <cmd>... [pattern] [path]...")]
    [DataRow("-x echo ; -q -1", "'--exec <cmd>...' cannot be used with:\n  --quiet\n  -1", "--exec <cmd>... [pattern] [path]...")]
    [DataRow("-q -x echo", "'--quiet' cannot be used with:\n  --exec <cmd>...\n  --exec-batch <cmd>...\n  --list-details", "--quiet [pattern] [path]...")]
    [DataRow("-1 -X echo ; -x echo", "'-1' cannot be used with:\n  --exec-batch <cmd>...\n  --exec <cmd>...\n  --list-details", "-1 [pattern] [path]...")]
    [DataRow(
        "--max-results 1 -q -x echo",
        "'--max-results <count>' cannot be used with:\n  --quiet\n  --exec <cmd>...\n  --exec-batch <cmd>...\n  --list-details",
        "--max-results <count> [pattern] [path]...")]
    [DataRow("--batch-size 2 -q --max-results 1", "'--quiet' cannot be used with '--max-results <count>'", "--exec-batch <cmd>... --batch-size <size> --quiet [pattern] [path]...")]
    [DataRow(
        "-q --batch-size 2 -x echo",
        "'--quiet' cannot be used with:\n  --exec <cmd>...\n  --exec-batch <cmd>...\n  --list-details",
        "--quiet --batch-size <size> [pattern] [path]...")]
    public void Parse_ArgumentsFdRefusesTogether_AreRefused(string commandLine, string conflict, string usage) =>
        AssertError($"error: the argument {conflict}\n\nUsage: fd {usage}{Footer}", commandLine.Split(' '));

    [TestMethod]
    public void Parse_AnEmptyLongName_IsNotTheOneResultOption() => Assert.AreEqual(2, FdCommandLineParser.Parse(["--=1"], "fd", unix: true).ExitCode);

    // The option clap suggests counts as given in its usage line, whether or not it is ported; a hidden one is left out.
    [TestMethod]
    [DataRow("--list-detail", "--list-details", "fd --list-details [pattern] [path]...")]
    [DataRow("--relative-pat", "--relative-path", "fd [OPTIONS] [pattern] [path]...")]
    [DataRow("--gen-completion", "--gen-completions", "fd [OPTIONS] [pattern] [path]...")]
    public void Parse_AnUnknownOptionLikeAnUnportedOne_SuggestsIt(string argument, string similar, string usage) =>
        AssertError($"error: unexpected argument '{argument}' found\n\n  tip: a similar argument exists: '{similar}'\n\nUsage: {usage}{Footer}", argument);

    private static FdOptions Parse(params string[] arguments)
    {
        FdParseResult result = FdCommandLineParser.Parse(arguments, "fd", unix: true);
        Assert.AreEqual(string.Empty, result.ErrorText);
        return result.Options!;
    }

    private static void AssertError(string expected, params string[] arguments)
    {
        FdParseResult result = FdCommandLineParser.Parse(arguments, "fd", unix: true);

        Assert.AreEqual(expected, result.ErrorText);
        Assert.AreEqual(2, result.ExitCode);
    }
}
