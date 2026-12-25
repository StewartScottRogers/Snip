using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Writing;

/// <summary>Values dumped as jq-1.8.2 dumps them, measured with <c>jq -b</c> (LF line feeds) and the options each test names.</summary>
[TestClass]
public sealed class JqValueDumperTests
{
    private const string Nested = """{"b":[1,{"z":1}],"a":{}}""";

    [TestMethod]
    [DataRow(1, "[")]
    [DataRow(6, "[\"abc\"")]
    [DataRow(1000, "[\"abc\",2]")]
    public void Dump_Enough_LeavesOutWhatComesAfter(int enough, string expected)
    {
        string dumped = JqValueDumper.Dump(JqWritingTestValues.Parse("[\"abc\",2]"), new JqDumpOptions { Pretty = false }, enough: enough);

        Assert.AreEqual(expected, dumped);
    }

    [TestMethod]
    public void Dump_WhenCancelled_Stops() =>
        Assert.ThrowsExactly<OperationCanceledException>(() => JqValueDumper.Dump(JqValue.Null, new JqDumpOptions(), new CancellationToken(canceled: true)));

    [TestMethod]
    public void Dump_Default_IsPrettyWithTwoSpaces()
    {
        string dumped = JqValueDumper.Dump(JqWritingTestValues.Parse(Nested), new JqDumpOptions());

        Assert.AreEqual("{\n  \"b\": [\n    1,\n    {\n      \"z\": 1\n    }\n  ],\n  \"a\": {}\n}", dumped);
    }

    [TestMethod]
    [DataRow(0, "{\n\"b\": [\n1,\n{\n\"z\": 1\n}\n],\n\"a\": {}\n}")]
    [DataRow(1, "{\n \"b\": [\n  1,\n  {\n   \"z\": 1\n  }\n ],\n \"a\": {}\n}")]
    [DataRow(7, "{\n       \"b\": [\n              1,\n              {\n                     \"z\": 1\n              }\n       ],\n       \"a\": {}\n}")]
    public void Dump_Indent_IndentsEachLevelByThatManySpaces(int width, string expected)
    {
        string dumped = JqValueDumper.Dump(JqWritingTestValues.Parse(Nested), new JqDumpOptions { IndentWidth = width });

        Assert.AreEqual(expected, dumped);
    }

    [TestMethod]
    public void Dump_Tab_IndentsEachLevelByOneTab()
    {
        string dumped = JqValueDumper.Dump(JqWritingTestValues.Parse(Nested), new JqDumpOptions { UseTab = true });

        Assert.AreEqual("{\n\t\"b\": [\n\t\t1,\n\t\t{\n\t\t\t\"z\": 1\n\t\t}\n\t],\n\t\"a\": {}\n}", dumped);
    }

    [TestMethod]
    public void Dump_Compact_WritesNoWhiteSpace()
    {
        string dumped = JqValueDumper.Dump(JqWritingTestValues.Parse(Nested), new JqDumpOptions { Pretty = false });

        Assert.AreEqual("""{"b":[1,{"z":1}],"a":{}}""", dumped);
    }

    [TestMethod]
    public void Dump_SortKeys_SortsEveryObjectByCodePoint()
    {
        JqValue value = JqWritingTestValues.Parse("{\"b\":[1,{\"z\":1,\"\u00e9\":2,\"Z\":3,\"a\":4,\"\U0001F600\":5,\"\uffff\":6}],\"a\":{}}");

        string dumped = JqValueDumper.Dump(value, new JqDumpOptions { Pretty = false, SortKeys = true });

        Assert.AreEqual("{\"a\":{},\"b\":[1,{\"Z\":3,\"a\":4,\"z\":1,\"\u00e9\":2,\"\uffff\":6,\"\U0001F600\":5}]}", dumped);
    }

    [TestMethod]
    public void Dump_EmptyContainers_WritesThemOnOneLine()
    {
        string dumped = JqValueDumper.Dump(JqWritingTestValues.Parse("[[],{}]"), new JqDumpOptions { Colours = JqColours.Default });

        Assert.AreEqual("\e[1;39m[\e[0m\n  \e[1;39m[]\e[0m\e[1;39m,\e[0m\n  \e[1;39m{}\e[0m\n\e[1;39m]\e[0m", dumped);
    }

    [TestMethod]
    public void Dump_Ascii_EscapesKeysAndStrings()
    {
        string dumped = JqValueDumper.Dump(JqWritingTestValues.Parse("{\"\u00e9\":\"\u00e9\"}"), new JqDumpOptions { Pretty = false, Ascii = true });

        Assert.AreEqual("{\"\\u00e9\":\"\\u00e9\"}", dumped);
    }

    [TestMethod]
    public void Dump_Scalars_WritesTheirText()
    {
        string dumped = JqValueDumper.Dump(JqWritingTestValues.Parse("[null,true,false,1.5,\"s\"]"), new JqDumpOptions { Pretty = false });

        Assert.AreEqual("[null,true,false,1.5,\"s\"]", dumped);
    }

    [TestMethod]
    public void Dump_NaNAndInfinity_WritesNullAndTheLargestDouble()
    {
        JqArray value = new([new JqNumber(double.NaN), new JqNumber(double.PositiveInfinity)]);

        string dumped = JqValueDumper.Dump(value, new JqDumpOptions { Pretty = false });

        Assert.AreEqual("[null,1.7976931348623157e+308]", dumped);
    }

    [TestMethod]
    public void Dump_ColourCompact_WrapsEveryPieceInItsSequence()
    {
        string dumped = JqValueDumper.Dump(JqWritingTestValues.Parse("""{"a":[1,null],"b":"s"}"""), new JqDumpOptions { Pretty = false, Colours = JqColours.Default });

        Assert.AreEqual(
            "\e[1;39m{\e[0m\e[1;34m\"a\"\e[0m\e[1;39m:\e[0m\e[1;39m[\e[0m\e[0;39m1\e[0m\e[1;39m,\e[0m\e[0;90mnull\e[0m\e[1;39m]\e[0m\e[1;39m,\e[0m\e[1;34m\"b\"\e[0m\e[1;39m:\e[0m\e[0;32m\"s\"\e[0m\e[1;39m}\e[0m",
            dumped);
    }

    [TestMethod]
    public void Dump_ColourFromJqColors_UsesArrayColourForArraysAndObjectColourForObjects()
    {
        Assert.IsTrue(JqColours.TryParse("1:2:3:4:5:31:32:33", out JqColours colours));

        string dumped = JqValueDumper.Dump(JqWritingTestValues.Parse("""{"a":[1,null],"b":"s"}"""), new JqDumpOptions { Pretty = false, Colours = colours });

        Assert.AreEqual(
            "\e[32m{\e[0m\e[33m\"a\"\e[0m\e[32m:\e[0m\e[31m[\e[0m\e[4m1\e[0m\e[31m,\e[0m\e[1mnull\e[0m\e[31m]\e[0m\e[32m,\e[0m\e[33m\"b\"\e[0m\e[32m:\e[0m\e[5m\"s\"\e[0m\e[32m}\e[0m",
            dumped);
    }

    [TestMethod]
    public void Dump_ColourPretty_PutsLineFeedsIndentsAndTheColonSpaceOutsideTheSequences()
    {
        string dumped = JqValueDumper.Dump(JqWritingTestValues.Parse("""{"a":[true,false],"e":{}}"""), new JqDumpOptions { Colours = JqColours.Default });

        Assert.AreEqual(
            "\e[1;39m{\e[0m\n  \e[1;34m\"a\"\e[0m\e[1;39m:\e[0m \e[1;39m[\e[0m\n    \e[0;39mtrue\e[0m\e[1;39m,\e[0m\n    \e[0;39mfalse\e[0m\n  \e[1;39m]\e[0m\e[1;39m,\e[0m\n  \e[1;34m\"e\"\e[0m\e[1;39m:\e[0m \e[1;39m{}\e[0m\n\e[1;39m}\e[0m",
            dumped);
    }

    [TestMethod]
    public void Dump_ColourTabSorted_SortsAndIndentsByTabs()
    {
        string dumped = JqValueDumper.Dump(JqWritingTestValues.Parse("""{"b":{"z":1,"a":2}}"""), new JqDumpOptions { UseTab = true, SortKeys = true, Colours = JqColours.Default });

        Assert.AreEqual(
            "\e[1;39m{\e[0m\n\t\e[1;34m\"b\"\e[0m\e[1;39m:\e[0m \e[1;39m{\e[0m\n\t\t\e[1;34m\"a\"\e[0m\e[1;39m:\e[0m \e[0;39m2\e[0m\e[1;39m,\e[0m\n\t\t\e[1;34m\"z\"\e[0m\e[1;39m:\e[0m \e[0;39m1\e[0m\n\t\e[1;39m}\e[0m\n\e[1;39m}\e[0m",
            dumped);
    }

    [TestMethod]
    public void Dump_ColourNaN_WritesNullInsideTheNumberSequence()
    {
        JqArray value = new([new JqNumber(double.NaN), new JqNumber(double.PositiveInfinity)]);

        string dumped = JqValueDumper.Dump(value, new JqDumpOptions { Pretty = false, Colours = JqColours.Default });

        Assert.AreEqual(
            "\e[1;39m[\e[0m\e[0;39m\e[0;90mnull\e[0m\e[0m\e[1;39m,\e[0m\e[0;39m1.7976931348623157e+308\e[0m\e[1;39m]\e[0m",
            dumped);
    }

    [TestMethod]
    public void Dump_DeeperThanTheMaximumDepth_WritesSkippedTooDeep()
    {
        JqValue value = JqWritingTestValues.Nested(JqValueDumper.MaximumDepth + 2, new JqNumber(1));

        string dumped = JqValueDumper.Dump(value, new JqDumpOptions { Pretty = false });

        Assert.AreEqual(new string('[', 10001) + "<skipped: too deep>" + new string(']', 10001), dumped);
    }

    [TestMethod]
    public void Dump_ColourDeeperThanTheMaximumDepth_ColoursSkippedTooDeepAsTheSkippedValue()
    {
        JqValue value = JqWritingTestValues.Nested(JqValueDumper.MaximumDepth + 1, new JqObject([]));

        string dumped = JqValueDumper.Dump(value, new JqDumpOptions { Pretty = false, Colours = JqColours.Default });

        StringAssert.Contains(dumped, "\e[1;39m[\e[0m\e[1;39m<skipped: too deep>\e[0m\e[1;39m]\e[0m", StringComparison.Ordinal);
    }

    [TestMethod]
    public void Dump_DeepestWrittenLevel_IsWritten()
    {
        JqValue value = JqWritingTestValues.Nested(JqValueDumper.MaximumDepth, new JqNumber(1));

        string dumped = JqValueDumper.Dump(value, new JqDumpOptions { Pretty = false });

        Assert.AreEqual(new string('[', 10000) + "1" + new string(']', 10000), dumped);
    }
}
