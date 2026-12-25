namespace Snip.Miller.Formats.Json;

/// <summary>Go's JSON scanner names a character by its first UTF-8 byte, quoted as Go's <c>quoteChar</c> quotes it; measured: the byte order mark gives <c>'ï'</c>.</summary>
[TestClass]
public sealed class JsonValueParserTests
{
    [TestMethod]
    [DataRow('x', "'x'")]
    [DataRow('\'', "'\\''")]
    [DataRow('"', "'\"'")]
    [DataRow('\\', "'\\\\'")]
    [DataRow('\a', "'\\a'")]
    [DataRow('\b', "'\\b'")]
    [DataRow('\f', "'\\f'")]
    [DataRow('\n', "'\\n'")]
    [DataRow('\r', "'\\r'")]
    [DataRow('\t', "'\\t'")]
    [DataRow('\v', "'\\v'")]
    [DataRow('\u0001', "'\\x01'")]
    [DataRow('\u007f', "'\\x7f'")]
    [DataRow('\u00e9', "'\u00c3'")]
    [DataRow('\ufeff', "'\u00ef'")]
    [DataRow('\u2028', "'\u00e2'")]
    [DataRow('\ud83d', "'\u00f0'")]
    public void QuoteCharacter_Character_QuotesItsFirstUtf8Byte(char character, string expected)
    {
        string quoted = JsonValueParser.QuoteCharacter(character);

        Assert.AreEqual(expected, quoted);
    }

    [TestMethod]
    [DataRow("0", true)]
    [DataRow("-1.50e+3", true)]
    [DataRow("1E5", true)]
    [DataRow("0x1F", false)]
    [DataRow(".5", false)]
    [DataRow("+3", false)]
    [DataRow("5.", false)]
    [DataRow("    5", false)]
    [DataRow("\t5", false)]
    [DataRow("5    ", false)]
    [DataRow("+Inf", false)]
    [DataRow("NaN", false)]
    [DataRow("\"1\"", false)]
    [DataRow("", false)]
    public void IsNumber_Text_TellsWhetherJsonWritesItAsANumber(string text, bool expected)
    {
        bool isNumber = JsonValueParser.IsNumber(text);

        Assert.AreEqual(expected, isNumber);
    }

    /// <summary>As mlr's reader: one U+FFFD for each such byte, which never completes an escaped pair.</summary>
    [TestMethod]
    public void ParseValue_BytesThatAreNotUtf8_AreReplacedInAStringAndNamedOutsideIt()
    {
        using StringReader input = new("\"\udcffa\udc80\\ud83d\udc80\U0001F480\\ud83d\\udc80\"");

        Assert.AreEqual("\uFFFDa\uFFFD\uFFFD\uFFFD\U0001F480\U0001F480", new JsonValueParser(input).ParseValue().OutputText);
        Assert.AreEqual("'\u00ff'", JsonValueParser.QuoteCharacter('\udcff'));
    }
}
