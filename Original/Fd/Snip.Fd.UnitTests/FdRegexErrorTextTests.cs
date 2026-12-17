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
    [DataRow("[b-a]", " ^^^", "invalid character class range, the start must be <= the end")]
    [DataRow("x[z-a]", "  ^^^", "invalid character class range, the start must be <= the end")]
    [DataRow("[a-\\d]", "   ^^", "invalid range boundary, must be a literal")]
    [DataRow("[a-\\p{L}]", "   ^^^^^", "invalid range boundary, must be a literal")]
    [DataRow("a\\", " ^", "incomplete escape sequence, reached end of pattern prematurely")]
    [DataRow("\\p", "  ^", "incomplete escape sequence, reached end of pattern prematurely")]
    [DataRow("\\p{Foo}", "^^^^^^^", "Unicode property not found")]
    [DataRow("\\c", "^^", "unrecognized escape sequence")]
    [DataRow("\\c!", "^^", "unrecognized escape sequence")]
    [DataRow("\\k", "^^", "unrecognized escape sequence")]
    [DataRow("\\k<", "^^", "unrecognized escape sequence")]
    [DataRow("\\k<x>", "^^", "unrecognized escape sequence")]
    [DataRow("(?<a-b>x)", "    ^", "invalid capture group character")]
    [DataRow("\\d(?<a-b>x)", "      ^", "invalid capture group character")]
    [DataRow("(?<1a>x)", "   ^", "invalid capture group character")]
    [DataRow("(?<0>x)", "   ^", "invalid capture group character")]
    [DataRow("(?<>x)", "   ^", "empty capture group name")]
    [DataRow("\\1", "^^", "backreferences are not supported")]
    [DataRow("(?:a\\8)", "    ^^", "backreferences are not supported")]
    [DataRow("\\x1", "   ^", "incomplete escape sequence, reached end of pattern prematurely")]
    [DataRow("\\u004", "     ^", "incomplete escape sequence, reached end of pattern prematurely")]
    [DataRow("\\xZ", "  ^", "invalid hexadecimal digit")]
    [DataRow("\\x1Z", "   ^", "invalid hexadecimal digit")]
    [DataRow("(?#c", "  ^", "unrecognized flag")]
    [DataRow("(?z)", "  ^", "unrecognized flag")]
    [DataRow("(?-z)", "   ^", "unrecognized flag")]
    [DataRow("(?x", "   ^", "expected flag but got end of regex")]
    [DataRow("(?i", "   ^", "expected flag but got end of regex")]
    [DataRow("(?im", "    ^", "expected flag but got end of regex")]
    [DataRow("(?i-", "    ^", "expected flag but got end of regex")]
    [DataRow("(?", "^", "unclosed group")]
    [DataRow("(?<n", "    ^", "unclosed capture group name")]
    [DataRow("(?P<n", "     ^", "unclosed capture group name")]
    [DataRow("(?P<n>a", "^", "unclosed group")]
    [DataRow("(?P<a>x)(?P<b>y", "        ^", "unclosed group")]
    [DataRow(")(?P<n>a)", "^", "unopened group")]
    [DataRow("\\(?=a)(?!b)", "     ^", "unopened group")]
    [DataRow("a{99999999999}", "  ^^^^^^^^^^^", "decimal literal invalid")]
    [DataRow("(?(1)a|b|c)", "  ^", "unrecognized flag")]
    [DataRow("x(?(a)b|c|d)", "   ^", "unrecognized flag")]
    [DataRow("(?(?#x)a)", "  ^", "unrecognized flag")]
    [DataRow("a(?(?<n>a)b)", "   ^", "unrecognized flag")]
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
    [DataRow("a**")]
    [DataRow("\\pZ")]
    [DataRow("\\x{41}")]
    [DataRow("(?U)")]
    [DataRow("(?U:a)")]
    public void Describe_AnErrorFdDoesNotRaise_ReturnsNull(string pattern)
    {
        Assert.IsNull(FdRegexErrorText.Describe(pattern, ParseError(pattern)));
    }

    // Each caret line and reason was measured with the pinned fd 10.5.2 on Windows.
    [TestMethod]
    [DataRow("(?=a)", "^^^", "look-around, including look-ahead and look-behind, is not supported")]
    [DataRow("(?!a)", "^^^", "look-around, including look-ahead and look-behind, is not supported")]
    [DataRow("(?<=a)", "^^^^", "look-around, including look-ahead and look-behind, is not supported")]
    [DataRow("(?<!a)", "^^^^", "look-around, including look-ahead and look-behind, is not supported")]
    [DataRow("ab(?=c)", "  ^^^", "look-around, including look-ahead and look-behind, is not supported")]
    [DataRow("x(?<=a)", " ^^^^", "look-around, including look-ahead and look-behind, is not supported")]
    [DataRow("[(?=]a(?=b)", "      ^^^", "look-around, including look-ahead and look-behind, is not supported")]
    [DataRow("(a)\\1", "   ^^", "backreferences are not supported")]
    [DataRow("(?P<a>x)\\1", "        ^^", "backreferences are not supported")]
    [DataRow("(?(a)b|c)", "  ^", "unrecognized flag")]
    [DataRow("\\cAx(?=a)", "^^", "unrecognized escape sequence")]
    public void DescribeUnsupported_AConstructFdRefuses_WritesFdsText(string pattern, string caret, string reason)
    {
        Assert.ThrowsExactly<NotSupportedException>(() => new Regex(pattern.Replace("(?P<", "(?<", StringComparison.Ordinal), RegexOptions.NonBacktracking));
        string expected = $"[fd error]: regex parse error:\n    {pattern}\n    {caret}\nerror: {reason}\n\n{FdRegexErrorText.Note}\n";

        Assert.AreEqual(expected, FdRegexErrorText.DescribeUnsupported(pattern));
    }

    [TestMethod]
    [DataRow("\\da{99999}")]
    [DataRow("a\\")]
    public void DescribeUnsupported_NoConstructFdRefuses_ReturnsNull(string pattern)
    {
        Assert.IsNull(FdRegexErrorText.DescribeUnsupported(pattern));
    }

    [TestMethod]
    public void DescribeUnsupported_NullPattern_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FdRegexErrorText.DescribeUnsupported(null!));
    }

    [TestMethod]
    [DataRow("(a", 1, 1)]
    [DataRow("(?P<n", 4, 5)]
    [DataRow(")(?P<n>a)", 1, 1)]
    [DataRow("(?P<a>(?P<b>", 9, 11)]
    public void PatternOffset_CountsEachPythonNamedGroupBeforeTheOffset(string pattern, int offset, int expected)
    {
        Assert.AreEqual(expected, FdRegexErrorText.PatternOffset(pattern, offset));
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
        Assert.ThrowsExactly<RegexParseException>(() => new Regex(pattern.Replace("(?P<", "(?<", StringComparison.Ordinal), RegexOptions.NonBacktracking | RegexOptions.CultureInvariant));
}
