using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Writing;
using static Snip.Jq.Options.JqOptionsTestSupport;

namespace Snip.Jq.Options;

[TestClass]
public sealed class JqCommandLineTests
{
    [TestMethod]
    public void ToInputOptions_Defaults_ReadsWholeJsonValues()
    {
        JqInputOptions options = ParseRun().ToInputOptions();

        Assert.AreEqual(new JqInputOptions(false, false, JqParserOptions.None), options);
    }

    [TestMethod]
    public void ToInputOptions_EveryInputOption_IsCarried()
    {
        JqInputOptions options = ParseRun("-R", "-s", "--seq", "--stream-errors").ToInputOptions();

        Assert.AreEqual(new JqInputOptions(true, true, JqParserOptions.Seq | JqParserOptions.Stream | JqParserOptions.StreamErrors), options);
    }

    [TestMethod]
    public void ToInputOptions_StreamAlone_IsStream()
    {
        JqInputOptions options = ParseRun("--stream").ToInputOptions();

        Assert.AreEqual(JqParserOptions.Stream, options.ParserOptions);
    }

    [TestMethod]
    [DataRow(new string[0], false, false)]
    [DataRow(new string[0], true, true)]
    [DataRow(new[] { "-C" }, false, true)]
    [DataRow(new[] { "-M" }, true, false)]
    [DataRow(new[] { "-M", "-C" }, true, false)]
    [DataRow(new[] { "-C", "-M" }, false, false)]
    public void WritesColour_Options_MonochromeWinsThenColourThenTheDefault(string[] arguments, bool colourByDefault, bool expected)
    {
        bool colour = ParseRun(arguments).WritesColour(colourByDefault);

        Assert.AreEqual(expected, colour);
    }

    [TestMethod]
    public void ToOutputOptions_Defaults_ArePrettyWithTwoSpaces()
    {
        JqOutputOptions options = ParseRun().ToOutputOptions(null);

        Assert.AreEqual(new JqOutputOptions(), options with { Dump = options.Dump });
        Assert.AreEqual(new JqDumpOptions(), options.Dump);
    }

    [TestMethod]
    public void ToOutputOptions_EveryOutputOption_IsCarried()
    {
        JqCommandLine commandLine = ParseRun("--raw-output0", "--seq", "-a", "-S", "--indent", "5");

        JqOutputOptions options = commandLine.ToOutputOptions(JqColours.Default);

        Assert.IsTrue(options.RawOutput);
        Assert.IsTrue(options.NoLineFeed);
        Assert.IsTrue(options.NulAfterEachResult);
        Assert.IsTrue(options.Seq);
        Assert.AreEqual(
            new JqDumpOptions { Pretty = true, IndentWidth = 5, UseTab = false, Ascii = true, SortKeys = true, Colours = JqColours.Default },
            options.Dump);
    }

    [TestMethod]
    public void ToOutputOptions_CompactAndTab_AreCarried()
    {
        Assert.IsFalse(ParseRun("-c").ToOutputOptions(null).Dump.Pretty);
        Assert.IsTrue(ParseRun("--tab").ToOutputOptions(null).Dump.UseTab);
    }
}
