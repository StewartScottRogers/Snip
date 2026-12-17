using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Writing;

/// <summary>Results written as jq-1.8.2 writes them, measured with <c>jq -b -n</c> and the options each test names.</summary>
[TestClass]
public sealed class JqResultWriterTests
{
    private static readonly JqValue Array = JqWritingTestValues.Parse("[2]");

    [TestMethod]
    public void TryFormat_Default_DumpsPrettyWithALineFeed()
    {
        Assert.AreEqual("[\n  2\n]\n|\"x\"\n", FormatAll(new JqOutputOptions(), Array, new JqString("x")));
    }

    [TestMethod]
    public void TryFormat_RawOutput_WritesStringsUnquoted()
    {
        JqOutputOptions options = new() { RawOutput = true, Dump = new JqDumpOptions { Colours = JqColours.Default } };

        Assert.AreEqual("a\u00e9\0\n|\e[0;90mnull\e[0m\n", FormatAll(options, new JqString("a\u00e9\0"), JqValue.Null));
    }

    [TestMethod]
    public void TryFormat_RawOutputWithAscii_WritesStringsQuotedAndEscapedWithoutColour()
    {
        JqOutputOptions options = new() { RawOutput = true, Seq = true, Dump = new JqDumpOptions { Ascii = true, Colours = JqColours.Default } };

        Assert.AreEqual("\"\\u00e9\"\n", FormatAll(options, new JqString("\u00e9")));
    }

    [TestMethod]
    public void TryFormat_Join_WritesNoLineFeed()
    {
        JqOutputOptions options = new() { RawOutput = true, NoLineFeed = true };

        Assert.AreEqual("x|1|[\n  2\n]", FormatAll(options, new JqString("x"), new JqNumber(1), Array));
    }

    [TestMethod]
    public void TryFormat_RawOutput0_WritesANulAfterEachResult()
    {
        JqOutputOptions options = new() { RawOutput = true, NoLineFeed = true, NulAfterEachResult = true };

        Assert.AreEqual("x\0|1\0|[\n  2\n]\0", FormatAll(options, new JqString("x"), new JqNumber(1), Array));
    }

    [TestMethod]
    public void TryFormat_RawOutput0WithNulInString_FailsAndWritesNothing()
    {
        JqOutputOptions options = new() { RawOutput = true, NoLineFeed = true, NulAfterEachResult = true };

        Assert.IsFalse(JqResultWriter.TryFormat(new JqString("a\0"), options, out string text));

        Assert.AreEqual(string.Empty, text);
        Assert.AreEqual("Cannot dump a string containing NUL with --raw-output0 option", JqResultWriter.NulWithRawOutput0Message);
    }

    [TestMethod]
    public void TryFormat_RawOutput0WithAscii_EscapesTheNul()
    {
        JqOutputOptions options = new() { RawOutput = true, NoLineFeed = true, NulAfterEachResult = true, Dump = new JqDumpOptions { Ascii = true } };

        Assert.AreEqual("\"a\\u0000\"\0", FormatAll(options, new JqString("a\0")));
    }

    [TestMethod]
    public void TryFormat_Seq_WritesARecordSeparatorBeforeEachDumpedResult()
    {
        Assert.AreEqual("\u001e1\n|\u001e[\n  2\n]\n", FormatAll(new JqOutputOptions { Seq = true }, new JqNumber(1), Array));
    }

    [TestMethod]
    public void TryFormat_SeqWithAscii_StillWritesTheRecordSeparatorForAString()
    {
        JqOutputOptions options = new() { Seq = true, Dump = new JqDumpOptions { Ascii = true } };

        Assert.AreEqual("\u001e\"x\"\n", FormatAll(options, new JqString("x")));
    }

    [TestMethod]
    public void TryFormat_SeqWithRawOutput_WritesNoRecordSeparatorBeforeARawString()
    {
        JqOutputOptions options = new() { Seq = true, RawOutput = true, Dump = new JqDumpOptions { Pretty = false } };

        Assert.AreEqual("\u001e1\n|x\n", FormatAll(options, new JqNumber(1), new JqString("x")));
    }

    [TestMethod]
    public void TryFormat_SeqWithJoin_WritesNoLineFeeds()
    {
        JqOutputOptions options = new() { Seq = true, RawOutput = true, NoLineFeed = true };

        Assert.AreEqual("\u001e1|x", FormatAll(options, new JqNumber(1), new JqString("x")));
    }

    [TestMethod]
    public void TryFormat_SeqWithRawOutput0_WritesTheRecordSeparatorAndNuls()
    {
        JqOutputOptions options = new() { Seq = true, RawOutput = true, NoLineFeed = true, NulAfterEachResult = true };

        Assert.AreEqual("\u001e1\0|x\0", FormatAll(options, new JqNumber(1), new JqString("x")));
    }

    [TestMethod]
    public void TryFormat_JoinWithColour_ColoursOnlyTheDumpedResults()
    {
        JqOutputOptions options = new() { RawOutput = true, NoLineFeed = true, Dump = new JqDumpOptions { Colours = JqColours.Default } };

        Assert.AreEqual("x|\e[0;39m1\e[0m", FormatAll(options, new JqString("x"), new JqNumber(1)));
    }

    private static string FormatAll(JqOutputOptions options, params JqValue[] results)
    {
        return string.Join("|", results.Select(result =>
        {
            Assert.IsTrue(JqResultWriter.TryFormat(result, options, out string text));
            return text;
        }));
    }
}
