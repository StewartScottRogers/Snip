namespace Snip.Fd.Options;

/// <summary>Parsing of the depth options, <c>--prune</c>, <c>-E</c>, <c>--ignore-file</c> and <c>--ignore-contain</c>. Each error was measured on fd 10.5.2.</summary>
[TestClass]
public sealed class DepthAndExclusionParsingTests
{
    private const string Footer = "\n\nFor more information, try '--help'.\n";

    [TestMethod]
    [DataRow("--min-depth")]
    [DataRow("--mindepth")]
    public void Parse_MinDepthAndItsAlias_KeepTheLastValue(string name)
    {
        FdOptions options = Parse(name, "2", name + "=4");

        Assert.AreEqual(4UL, options.MinDepth);
        Assert.IsNull(options.ExactDepth);
    }

    [TestMethod]
    public void Parse_ExactDepthAndPrune_AreKept()
    {
        Assert.AreEqual(3UL, Parse("--exact-depth", "3").ExactDepth);
        Assert.IsTrue(Parse("--prune", "--prune").Prune);
    }

    [TestMethod]
    public void Parse_RepeatableOptions_KeepEveryValueInOrder()
    {
        FdOptions options = Parse("-E", "a", "--exclude=b", "-Ec", "-E", "", "--ignore-file", "x", "--ignore-file=y", "--ignore-contain", "m", "--ignore-contain", "");

        CollectionAssert.AreEqual(new[] { "a", "b", "c", string.Empty }, options.Excludes.ToArray());
        CollectionAssert.AreEqual(new[] { "x", "y" }, options.IgnoreFiles.ToArray());
        CollectionAssert.AreEqual(new[] { "m", string.Empty }, options.IgnoreContain.ToArray());
    }

    [TestMethod]
    [DataRow("--ignore-file")]
    [DataRow("--ignore-file=")]
    public void Parse_IgnoreFileWithoutAPath_AsksForOne(string argument) =>
        AssertError(
            "error: a value is required for '--ignore-file <path>' but none was supplied" + Footer,
            argument.EndsWith('=') ? [argument] : [argument, string.Empty]);

    [TestMethod]
    [DataRow("--min-depth", "--min-depth <depth>")]
    [DataRow("--exact-depth", "--exact-depth <depth>")]
    public void Parse_DepthThatIsNoNumber_IsRefused(string name, string usage) =>
        AssertError($"error: invalid value 'x' for '{usage}': invalid digit found in string" + Footer, name, "x");

    [TestMethod]
    [DataRow("--min-depth 2 --exact-depth 3", "--min-depth <depth>' cannot be used with '--exact-depth <depth>", "--min-depth <depth>")]
    [DataRow("--exact-depth 3 -d 2", "--exact-depth <depth>' cannot be used with '--max-depth <depth>", "--exact-depth <depth>")]
    [DataRow("--prune --size +1b", "--prune' cannot be used with '--size <size>", "--prune")]
    [DataRow("--size +1b --exact-depth 1 --prune", "--size <size>' cannot be used with '--prune", "--size <size> --exact-depth <depth>")]
    [DataRow("--exact-depth 1 --prune", "--exact-depth <depth>' cannot be used with '--prune", "--exact-depth <depth>")]
    public void Parse_OptionsFdRefusesTogether_AreRefused(string commandLine, string conflict, string usage) =>
        AssertError($"error: the argument '{conflict}'\n\nUsage: fd {usage} [pattern] [path]..." + Footer, commandLine.Split(' '));

    [TestMethod]
    public void Parse_OptionThatConflictsWithTwo_ListsBothInTheOrderGiven() =>
        AssertError(
            "error: the argument '--exact-depth <depth>' cannot be used with:\n  --min-depth <depth>\n  --prune\n\nUsage: fd --exact-depth <depth> [pattern] [path]..." + Footer,
            "--exact-depth", "2", "--min-depth", "1", "--prune");

    private static FdOptions Parse(params string[] arguments)
    {
        FdParseResult result = FdCommandLineParser.Parse(arguments, "fd", unix: true);
        Assert.IsNotNull(result.Options, result.ErrorText);
        return result.Options;
    }

    private static void AssertError(string expected, params string[] arguments)
    {
        FdParseResult result = FdCommandLineParser.Parse(arguments, "fd", unix: true);
        Assert.IsNull(result.Options);
        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual(expected, result.ErrorText);
    }
}
