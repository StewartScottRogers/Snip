namespace Snip.Jq.Json.Reading;

/// <summary><c>--seq</c> records, as measured from jq-1.8.2 (<c>jq -c --seq .</c>; a parse error there is reported and skipped).</summary>
[TestClass]
public sealed class JqJsonParserSeqTests
{
    [TestMethod]
    [DataRow("\u001e1\n\u001e2\n", "1|2")]
    [DataRow("\u001e[1,2]\u001e\"a\"\u001e", "[1,2]|\"a\"")]
    [DataRow("\u001e\u001e1 ", "1")]
    [DataRow("\u001e[1]\u001e\u001e2 ", "[1]|2")]
    [DataRow("1\u001e2 ", "2")]
    [DataRow("\n\nx", "error: Unfinished abandoned text at EOF at line 3, column 1")]
    [DataRow("\u001e1\u001e2 ", "error: Potentially truncated top-level numeric value at line 1, column 3|2")]
    [DataRow("\u001etrue\u001e2 ", "error: Truncated value at line 1, column 6|2")]
    [DataRow("\u001e1 \u001e2 ", "1|2")]
    [DataRow("\u001etrue", "true")]
    [DataRow("\u001e{\n\u001e3 ", "3")]
    [DataRow("", "error: Unfinished abandoned text at EOF at line 1, column 0")]
    [DataRow(" ", "error: Unfinished abandoned text at EOF at line 1, column 1")]
    [DataRow("\u001e1 x", "1|error: Invalid numeric literal at EOF at line 1, column 4")]
    [DataRow("\u001ex", "error: Invalid numeric literal at EOF at line 1, column 2")]
    [DataRow("\u001e\"a\u001eb\" ", "error: Truncated value at line 1, column 4|error: Invalid numeric literal at line 1, column 6 (need RS to resync)")]
    [DataRow("\u001e1", "error: Potentially truncated top-level numeric value at EOF at line 1, column 2")]
    [DataRow("1 x", "error: Unfinished abandoned text at EOF at line 1, column 3")]
    [DataRow("\u001e[1\u001e2 ", "error: Truncated value at line 1, column 4|2")]
    [DataRow("\u001etru\u001e4 ", "error: Truncated value at line 1, column 5|4")]
    [DataRow("\u001e\"abc\u001e5 ", "error: Truncated value at line 1, column 6|5")]
    [DataRow("\u001e1x\u001e6 ", "error: Truncated value at line 1, column 4|6")]
    [DataRow("\u001e1 x\n\u001e2 ", "1|error: Invalid numeric literal at line 2, column 0 (need RS to resync)|2")]
    [DataRow("\u001e\"a\u001eb\"", "error: Truncated value at line 1, column 4|error: Invalid numeric literal at line 1, column 6 (need RS to resync)")]
    public void Next_Seq_GivesTheRecordsAndErrorsJqReads(string input, string expected)
    {
        string values = JqTestText.ReadAll(input, JqParserOptions.Seq);

        Assert.AreEqual(expected, values);
    }

    [TestMethod]
    [DataRow("\u001e{\"a\":[1\u001e3 ", "error: Truncated value at line 1, column 9|[[],3]")]
    [DataRow("\u001e1\u001e", "[[],1]")]
    [DataRow("\u001e\"\u001e1 ", "[[],1]")]
    [DataRow("\u001e\"true\u001e1 ", "[[],1]")]
    [DataRow("\u001e\"ab\u001e1 ", "error: Invalid numeric literal at line 1, column 5|[[],1]")]
    [DataRow("\u001etru\u001e4 ", "error: Invalid literal at line 1, column 5|[[],4]")]
    public void Next_SeqStream_GivesTheEventsAndErrorsJqReads(string input, string expected)
    {
        string values = JqTestText.ReadAll(input, JqParserOptions.Seq | JqParserOptions.Stream);

        Assert.AreEqual(expected, values);
    }

    [TestMethod]
    public void Next_SeqWithMalformedByteOrderMark_ReadsOnInsteadOfFailing()
    {
        string values = JqTestText.ReadAll("\u00ef\u00bb1 ", JqParserOptions.Seq);

        Assert.AreEqual("1", values);
    }
}
