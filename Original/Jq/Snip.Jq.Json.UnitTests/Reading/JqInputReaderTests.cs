namespace Snip.Jq.Json.Reading;

/// <summary><c>-R</c>, <c>-s</c> and the two together, as measured from jq-1.8.2 (<c>jq -c -R .</c>, <c>jq -c -s .</c>).</summary>
[TestClass]
public sealed class JqInputReaderTests
{
    private static readonly JqInputOptions Raw = new(RawInput: true, Slurp: false, JqParserOptions.None);
    private static readonly JqInputOptions RawSlurp = new(RawInput: true, Slurp: true, JqParserOptions.None);
    private static readonly JqInputOptions Slurp = new(RawInput: false, Slurp: true, JqParserOptions.None);

    [TestMethod]
    [DataRow("", "")]
    [DataRow("a", "\"a\"")]
    [DataRow("a\nb", "\"a\"|\"b\"")]
    [DataRow("a\nb\n", "\"a\"|\"b\"")]
    [DataRow("\n\n", "\"\"|\"\"")]
    [DataRow("a\rb\n", "\"a\rb\"")]
    [DataRow("\u00ff\n", "\"\uFFFD\"")]
    public void Next_RawInput_GivesOneStringPerLine(string input, string expected)
    {
        string values = JqTestText.ReadAll(input, Raw);

        Assert.AreEqual(expected, values);
    }

    [TestMethod]
    [DataRow("", "\"\"")]
    [DataRow("a", "\"a\"")]
    [DataRow("a\nb\n", "\"a\nb\n\"")]
    [DataRow("\u00ff\n", "\"\uFFFD\n\"")]
    public void Next_RawInputSlurped_GivesOneString(string input, string expected)
    {
        string values = JqTestText.ReadAll(input, RawSlurp);

        Assert.AreEqual(expected, values);
    }

    [TestMethod]
    [DataRow("", "[]")]
    [DataRow("1 2", "[1,2]")]
    [DataRow("1 {", "error: Unfinished JSON term at EOF at line 1, column 3")]
    [DataRow("1 [2", "error: Unfinished JSON term at EOF at line 1, column 4")]
    public void Next_Slurp_GivesOneArrayOrTheParseError(string input, string expected)
    {
        string values = JqTestText.ReadAll(input, Slurp);

        Assert.AreEqual(expected, values);
    }

    [TestMethod]
    public void Next_SeveralInputs_ReadsThemAsOneStream()
    {
        string json = JqTestText.ReadAll(["[1,", "2] 3", "", "4"], new JqInputOptions(false, false, JqParserOptions.None));
        string lines = JqTestText.ReadAll(["a\nb", "c\n", "d"], Raw);
        string slurped = JqTestText.ReadAll(["a\n", "b"], RawSlurp);

        Assert.AreEqual("[1,2]|34", json);
        Assert.AreEqual("\"a\"|\"bc\"|\"d\"", lines);
        Assert.AreEqual("\"a\nb\"", slurped);
    }

    [TestMethod]
    public void Next_AfterAParseError_ReadsTheNextInput()
    {
        string values = JqTestText.ReadAll(["] 1", "2"], new JqInputOptions(false, false, JqParserOptions.None));

        Assert.AreEqual("error: Unmatched ']' at line 1, column 1|2", values);
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqInputReader(null!, Raw));
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqInputReader([], null!));
    }
}
