using Snip.Fd.Filters;

namespace Snip.Fd.Options;

/// <summary>fd 10.5.2's <c>-S</c>/<c>--size</c>, and when a value given to an option is checked, with the errors measured from the binary.</summary>
[TestClass]
public sealed class SizeOptionParsingTests
{
    private const string Footer = "\n\nFor more information, try '--help'.\n";
    private const string NoValue = "a value is required for '--size <size>' but none was supplied";

    [TestMethod]
    [DataRow("-S-1k")]
    [DataRow("-S", "-1k")]
    [DataRow("-S=-1k")]
    [DataRow("--size=-1k")]
    [DataRow("--size", "-1k")]
    [DataRow("-HS-1k")]
    [DataRow("-HS", "-1k")]
    public void Parse_SizeStartingWithAMinusSign_IsTheValue(params string[] arguments)
    {
        FdOptions options = FdCommandLineParser.Parse(arguments, "fd", unix: true).Options!;

        CollectionAssert.AreEqual(new[] { new SizeConstraint(SizeComparison.AtMost, 1000) }, options.Sizes.ToArray());
    }

    [TestMethod]
    public void Parse_SeveralSizes_KeepsThemAll()
    {
        FdOptions options = FdCommandLineParser.Parse(["-S", "+1k", ".", "--size", "-1ki", "dir"], "fd", unix: true).Options!;

        CollectionAssert.AreEqual(
            new[] { new SizeConstraint(SizeComparison.AtLeast, 1000), new SizeConstraint(SizeComparison.AtMost, 1024) }, options.Sizes.ToArray());
        Assert.AreEqual(".", options.Pattern);
        CollectionAssert.AreEqual(new[] { "dir" }, options.SearchPaths.ToArray());
    }

    [TestMethod]
    [DataRow("1", "-S", "1")]
    [DataRow("", "--size=")]
    [DataRow("=1k", "-S==1k")]
    [DataRow("1kH", "-S1kH")]
    [DataRow("-H", "-S", "-H")]
    [DataRow("--", "-S", "--", ".")]
    [DataRow("--help", "--size", "--help")]
    [DataRow("1x", "-S", "1x", "-S", "1k")]
    [DataRow("1x", "-S", "1x", "--help")]
    [DataRow("18446744073709552k", "-S", "18446744073709552k")]
    public void Parse_InvalidSize_IsRefusedInFdsWords(string value, params string[] arguments) =>
        AssertError($"invalid value '{value}' for '--size <size>': '{value}' is not a valid size constraint. See 'fd --help'.", arguments);

    [TestMethod]
    [DataRow("-S")]
    [DataRow(".", "--size")]
    public void Parse_SizeWithoutAValue_GivesValueRequired(params string[] arguments) => AssertError(NoValue, arguments);

    [TestMethod]
    [DataRow("-S1x", "--nope")]
    [DataRow("--size=1x", "--nope")]
    [DataRow("-S", "1x", ".", "--nope")]
    [DataRow("-S", "1x", "-H", "--nope")]
    [DataRow("-S", "1x", "-Hz")]
    [DataRow("-S", "1x", "-t")]
    [DataRow("-S", "1x", "--quiet")]
    [DataRow("-S", "1x", "-q")]
    [DataRow(".", "-S", "1x", "")]
    public void Parse_InvalidValueBeforeAnotherError_IsReportedOnceClapCheckedIt(params string[] arguments) =>
        AssertError("invalid value '1x' for '--size <size>': '1x' is not a valid size constraint. See 'fd --help'.", arguments);

    [TestMethod]
    [DataRow("--size <size>", "-S", "1x")]
    [DataRow("--max-depth <depth>", "-d", "x")]
    [DataRow("--type <filetype>", "-t", "q")]
    [DataRow("--threads <num>", "-j", "0")]
    [DataRow("--color <when>", "-c", "q")]
    public void Parse_UnknownOptionAfterAnInvalidValue_IsWhatIsReported(string usage, string option, string value)
    {
        AssertError(
            $"unexpected argument '--nope' found\n\n  tip: a similar argument exists: '--ignore'\n\nUsage: fd {usage} [pattern] [path]...",
            option, value, "--nope");
        AssertError(
            "unexpected argument '-z' found\n\n  tip: to pass '-z' as a value, use '-- -z'\n\nUsage: fd [OPTIONS] [pattern] [path]...",
            option, value, "-z");
    }

    [TestMethod]
    public void Parse_SwitchGivenAValueAfterAnInvalidValue_IsWhatIsReported() =>
        AssertError(
            "unexpected value 'x' for '--hidden' found; no more were expected\n\nUsage: fd --hidden [pattern] [path]...", "-S", "1x", "--hidden=x");

    [TestMethod]
    public void Parse_UnknownOptionAfterSizes_ListsSizeOnceWhereItFirstStood() =>
        AssertError(
            "unexpected argument '--nope' found\n\n  tip: a similar argument exists: '--ignore'\n\nUsage: fd --size <size> --type <filetype> --hidden [pattern] [path]...",
            "--size", "1k", "-t", "f", "--size", "2k", "--hidden", "--nope");

    private static void AssertError(string expected, params string[] arguments)
    {
        FdParseResult result = FdCommandLineParser.Parse(arguments, "fd", unix: true);

        Assert.IsNull(result.Options);
        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual("error: " + expected + Footer, result.ErrorText);
    }
}
