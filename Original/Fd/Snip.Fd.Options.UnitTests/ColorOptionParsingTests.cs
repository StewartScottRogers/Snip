using Snip.Output;

namespace Snip.Fd.Options;

[TestClass]
public sealed class ColorOptionParsingTests
{
    private const string PossibleValues = "\n  [possible values: auto, always, never]";
    private const string Footer = "\n\nFor more information, try '--help'.\n";

    [TestMethod]
    public void Parse_NoColorOption_IsAuto()
    {
        FdOptions options = FdCommandLineParser.Parse(["pattern"], "fd").Options!;

        Assert.AreEqual(ColorChoice.Auto, options.Color);
    }

    [TestMethod]
    [DataRow(new[] { "--color", "always" }, ColorChoice.Always)]
    [DataRow(new[] { "--color", "never" }, ColorChoice.Never)]
    [DataRow(new[] { "--color", "auto" }, ColorChoice.Auto)]
    [DataRow(new[] { "--color=never" }, ColorChoice.Never)]
    [DataRow(new[] { "-c", "always" }, ColorChoice.Always)]
    [DataRow(new[] { "-cnever" }, ColorChoice.Never)]
    [DataRow(new[] { "--color", "always", "--color", "never" }, ColorChoice.Never)]
    [DataRow(new[] { "-c", "never", "-c", "always" }, ColorChoice.Always)]
    public void Parse_ColorValue_SetsTheChoiceAndTheLastValueWins(string[] arguments, ColorChoice expected)
    {
        FdParseResult result = FdCommandLineParser.Parse([.. arguments, "pattern"], "fd");

        Assert.AreEqual(0, result.ExitCode, result.ErrorText);
        Assert.AreEqual(expected, result.Options!.Color);
    }

    [TestMethod]
    [DataRow("--color")]
    [DataRow("-c")]
    public void Parse_InvalidColorValue_PrintsFdsInvalidValueErrorWithExitCode2(string option)
    {
        FdParseResult result = FdCommandLineParser.Parse([option, "sometimes"], "fd");

        Assert.IsNull(result.Options);
        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual($"error: invalid value 'sometimes' for '--color <when>'{PossibleValues}{Footer}", result.ErrorText);
    }

    [TestMethod]
    public void Parse_ColorValueCloseToAnAcceptedOne_AddsClapsSimilarValueTip()
    {
        FdParseResult result = FdCommandLineParser.Parse(["--color=Always", "pattern"], "fd");

        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual(
            $"error: invalid value 'Always' for '--color <when>'{PossibleValues}\n\n  tip: a similar value exists: 'always'{Footer}",
            result.ErrorText);
    }

    [TestMethod]
    [DataRow(new[] { "--color" })]
    [DataRow(new[] { "--color=" })]
    [DataRow(new[] { "--color", "" })]
    [DataRow(new[] { "-c", "" })]
    [DataRow(new[] { "-c=" })]
    [DataRow(new[] { "-c" })]
    public void Parse_ColorWithoutValue_PrintsValueRequiredWithThePossibleValues(string[] arguments)
    {
        FdParseResult result = FdCommandLineParser.Parse(arguments, "fd");

        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual(
            $"error: a value is required for '--color <when>' but none was supplied{PossibleValues}{Footer}",
            result.ErrorText);
    }
}
