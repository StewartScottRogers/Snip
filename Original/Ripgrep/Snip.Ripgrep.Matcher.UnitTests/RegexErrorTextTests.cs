using System.Text.RegularExpressions;
using Snip.RustRegex;

namespace Snip.Ripgrep.Matcher;

[TestClass]
public sealed class RegexErrorTextTests
{
    [TestMethod]
    public void Describe_UnmappedError_WritesDotNetsMessageWithoutCarets()
    {
        string text = RegexErrorText.Describe("(?:x)", RegexParseError.Unknown, 0, "reason");

        Assert.AreEqual("rg: regex parse error:\n    (?:x)\nerror: reason\n", text);
    }

    [TestMethod]
    [DataRow(RegexParseError.InsufficientClosingParentheses, "(?:()", 5, "    ^\nerror: unclosed group")]
    [DataRow(RegexParseError.InsufficientOpeningParentheses, "(?:a))", 6, "         ^\nerror: unopened group")]
    [DataRow(RegexParseError.UnterminatedBracket, "(?:[a)", 6, "       ^\nerror: unclosed character class")]
    [DataRow(RegexParseError.QuantifierAfterNothing, "(?:*)", 4, "       ^\nerror: repetition operator missing expression")]
    public void Describe_MappedError_WritesTheRegexCratesReasonAndCaret(RegexParseError error, string joined, int offset, string expected)
    {
        string text = RegexErrorText.Describe(joined, error, offset, "unused");

        Assert.AreEqual($"rg: regex parse error:\n    {joined}\n{expected}\n", text);
    }

    /// <summary>Each expected text was measured with ripgrep 16.0.0: <c>rg -e PATTERN file</c>.</summary>
    [TestMethod]
    [DataRow("(?:a\\)", "    ^\nerror: unclosed group")]
    [DataRow("(?:(?)", "        ^\nerror: repetition operator missing expression")]
    [DataRow("(?:\\p{Foo})", "       ^^^^^^^\nerror: Unicode property not found")]
    [DataRow("(?:(?<1a>a))", "          ^\nerror: invalid capture group character")]
    [DataRow("(?:(?<>a))", "          ^\nerror: empty capture group name")]
    [DataRow("(?:(?<n)", "           ^\nerror: invalid capture group character")]
    [DataRow("(?:(?P<n)", "            ^\nerror: invalid capture group character")]
    [DataRow("(?:(?<a-b>x))", "           ^\nerror: invalid capture group character")]
    [DataRow("(?:a(?<0>x))", "           ^\nerror: invalid capture group character")]
    public void Describe_PatternDotNetRefuses_WritesRipgrepsText(string joined, string expected)
    {
        TranslationBuffer translated = RustRegexTranslator.Translate(joined);
        RegexParseException exception = Assert.ThrowsExactly<RegexParseException>(() => new Regex(translated.ToString()));
        int offset = translated.PatternOffset(exception.Offset, joined.Length);

        string text = RegexErrorText.Describe(joined, exception.Error, offset, exception.Message);

        Assert.AreEqual($"rg: regex parse error:\n    {joined}\n{expected}\n", text);
    }
}
