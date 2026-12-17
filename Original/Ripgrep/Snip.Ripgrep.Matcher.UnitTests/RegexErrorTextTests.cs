using System.Text.RegularExpressions;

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

    [TestMethod]
    [DataRow("(?:(a)", 0)]
    [DataRow("a(\\)[)](", 7)]
    [DataRow("a[", 0)]
    [DataRow("a)(", 2)]
    [DataRow("(?:a)", 0)]
    public void LastUnclosedGroup_Pattern_FindsTheInnermostOpenGroup(string pattern, int expected)
    {
        int index = RegexErrorText.LastUnclosedGroup(pattern);

        Assert.AreEqual(expected, index);
    }
}
