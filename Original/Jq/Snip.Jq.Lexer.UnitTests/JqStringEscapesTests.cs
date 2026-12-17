using System.Text;

namespace Snip.Jq.Lexer;

[TestClass]
public sealed class JqStringEscapesTests
{
    [TestMethod]
    [DataRow("\\\"\\\\\\/\\b\\f\\n\\r\\t", "\"\\/\b\f\n\r\t")]
    [DataRow("\\u0041", "A")]
    [DataRow("\\u00e9", "é")]
    [DataRow("\\ud83d\\ude00", "😀")]
    [DataRow("\\ude00", "\uFFFD")]
    [DataRow("\\uE000", "\uE000")]
    public void Decode_ValidEscapes_GivesDecodedText(string escapes, string expected)
    {
        (string? value, string? error) = Decode(escapes);

        Assert.AreEqual(expected, value);
        Assert.IsNull(error);
    }

    [TestMethod]
    [DataRow("\\q", "Invalid escape at line 1, column 4 (while parsing '\"\\q\"')")]
    [DataRow("\\n\\q", "Invalid escape at line 1, column 6 (while parsing '\"\\n\\q\"')")]
    [DataRow("\\u12", "Invalid \\uXXXX escape at line 1, column 6 (while parsing '\"\\u12\"')")]
    [DataRow("\\uZZZZ", "Invalid characters in \\uXXXX escape at line 1, column 8 (while parsing '\"\\uZZZZ\"')")]
    [DataRow("\\u12G4", "Invalid characters in \\uXXXX escape at line 1, column 8 (while parsing '\"\\u12G4\"')")]
    [DataRow("\\ud800", "Invalid \\uXXXX\\uXXXX surrogate pair escape at line 1, column 8 (while parsing '\"\\ud800\"')")]
    [DataRow(
        "\\ud800\\u0041",
        "Invalid \\uXXXX\\uXXXX surrogate pair escape at line 1, column 14 (while parsing '\"\\ud800\\u0041\"')")]
    [DataRow(
        "\\ud800\\n\\n\\n",
        "Invalid \\uXXXX\\uXXXX surrogate pair escape at line 1, column 14 (while parsing '\"\\ud800\\n\\n\\n\"')")]
    [DataRow(
        "\\ud800\\uZZZZ",
        "Invalid \\uXXXX\\uXXXX surrogate pair escape at line 1, column 14 (while parsing '\"\\ud800\\uZZZZ\"')")]
    [DataRow("\\\n\\q", "Invalid escape at line 2, column 3 (while parsing '\"\\\n\\q\"')")]
    public void Decode_InvalidEscapes_GivesJqsMessage(string escapes, string expected)
    {
        (string? value, string? error) = Decode(escapes);

        Assert.IsNull(value);
        Assert.AreEqual(expected, error);
    }

    [TestMethod]
    public void Decode_ThroughTheLexer_MatchesTheMeasuredEscapeError()
    {
        JqToken token = JqLexer.Tokenize("\"a\\\n\\q\"").Tokens[2];

        Assert.AreEqual("Invalid escape at line 2, column 3 (while parsing '\"\\\n\\q\"')", token.EscapeError);
    }

    private static (string? Value, string? Error) Decode(string escapes)
    {
        return JqStringEscapes.Decode(Encoding.UTF8.GetBytes(escapes));
    }
}
