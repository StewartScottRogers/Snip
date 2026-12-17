using System.Text.RegularExpressions;

namespace Snip.Fd;

[TestClass]
public sealed class FdRegexErrorTextTests
{
    // Each caret line and reason was measured with the pinned fd 10.5.2 on Windows.
    [TestMethod]
    [DataRow("(", "^", "unclosed group")]
    [DataRow("ab(cd", "  ^", "unclosed group")]
    [DataRow("((a)", "^", "unclosed group")]
    [DataRow("(a(b", "  ^", "unclosed group")]
    [DataRow("[(]a(", "    ^", "unclosed group")]
    [DataRow("x\\(a(", "    ^", "unclosed group")]
    [DataRow("x(?:a", " ^", "unclosed group")]
    [DataRow(")", "^", "unopened group")]
    [DataRow("a)b", " ^", "unopened group")]
    [DataRow("[a", "^", "unclosed character class")]
    [DataRow("[a]b[c", "    ^", "unclosed character class")]
    [DataRow("a{2,1}", " ^^^^^", "invalid repetition count range, the start must be <= the end")]
    [DataRow("a{3,2}b", " ^^^^^", "invalid repetition count range, the start must be <= the end")]
    [DataRow("*a", "^", "repetition operator missing expression")]
    [DataRow("a\\q", " ^^", "unrecognized escape sequence")]
    public void Describe_AMappedError_WritesFdsText(string pattern, string caret, string reason)
    {
        string expected = $"[fd error]: regex parse error:\n    {pattern}\n    {caret}\nerror: {reason}\n\n{FdRegexErrorText.Note}\n";

        Assert.AreEqual(expected, FdRegexErrorText.Describe(pattern, ParseError(pattern)));
    }

    [TestMethod]
    public void Note_IsFdsNote()
    {
        Assert.AreEqual("Note: You can search for literal substrings with '--fixed-strings' or literal strings with '--exact' options (instead of a regular expression). Alternatively, you can also use the '--glob' option to match on a glob pattern.", FdRegexErrorText.Note);
    }

    [TestMethod]
    public void Describe_AnUnmappedError_ReturnsNull()
    {
        Assert.IsNull(FdRegexErrorText.Describe("a**", ParseError("a**")));
    }

    [TestMethod]
    public void Describe_APythonNamedGroup_ReturnsNullBecauseTheOffsetIsShifted()
    {
        Assert.IsNull(FdRegexErrorText.Describe("(?P<n>a", ParseError("(?<n>a")));
    }

    [TestMethod]
    public void Describe_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FdRegexErrorText.Describe(null!, ParseError("(")));
        Assert.ThrowsExactly<ArgumentNullException>(() => FdRegexErrorText.Describe("(", null!));
    }

    [TestMethod]
    [DataRow("([)]", 0)]
    [DataRow("([^)]", 0)]
    [DataRow("([])](", 5)]
    [DataRow("([^])](", 6)]
    [DataRow("(([a", 1)]
    [DataRow("(a\\", 0)]
    [DataRow("()(", 2)]
    [DataRow(")(", 1)]
    public void LastUnclosedGroup_SkipsEscapesAndClasses(string pattern, int expected)
    {
        Assert.AreEqual(expected, FdRegexErrorText.LastUnclosedGroup(pattern));
    }

    private static RegexParseException ParseError(string pattern) =>
        Assert.ThrowsExactly<RegexParseException>(() => new Regex(pattern, RegexOptions.NonBacktracking | RegexOptions.CultureInvariant));
}
