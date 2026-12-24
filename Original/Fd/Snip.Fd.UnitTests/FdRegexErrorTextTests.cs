using System.Text.RegularExpressions;
using Snip.Fd.Filters;
using Snip.RustRegex;

namespace Snip.Fd;

[TestClass]
public sealed class FdRegexErrorTextTests
{
    [TestMethod]
    public void Describe_PatternWithLineFeeds_NumbersItsLinesAsFdDoes()
    {
        string rule = new('~', 79);
        RegexSyntaxException refusal = new("unopened group", [2..3]);

        Assert.AreEqual(
            $"[fd error]: regex parse error:\n{rule}\n1: a\n2: )\n   ^\n{rule}\nerror: unopened group\n\n{FdRegexErrorText.Note}\n",
            FdRegexErrorText.Describe("a\n)", refusal));
        Assert.AreEqual(FdRegexErrorText.Describe("a\n)", refusal), FdRegexErrorText.Describe("a\n)", RegexParseError.InsufficientOpeningParentheses, 3));
    }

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

        Assert.AreEqual(expected, Describe(pattern));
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
        Assert.IsNull(Describe(pattern));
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

    [TestMethod]
    public void Describe_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FdRegexErrorText.Describe(null!, RegexParseError.Unknown, 0));
        Assert.ThrowsExactly<ArgumentNullException>(() => FdRegexErrorText.Describe(null!, new RegexSyntaxException("x", [new Range(0, 1)])));
        Assert.ThrowsExactly<ArgumentNullException>(() => FdRegexErrorText.Describe("(", (RegexSyntaxException)null!));
    }

    // Measured with the pinned fd 10.5.2 on Windows.
    [TestMethod]
    public void Describe_ARefusalWithTwoSpans_WritesACaretUnderEach()
    {
        RegexSyntaxException refusal = new("duplicate capture group name", [new Range(3, 5), new Range(11, 13)]);

        string expected = $"[fd error]: regex parse error:\n    (?<ab>x)(?<ab>y)\n       ^^      ^^\nerror: duplicate capture group name\n\n{FdRegexErrorText.Note}\n";
        Assert.AreEqual(expected, FdRegexErrorText.Describe("(?<ab>x)(?<ab>y)", refusal));
    }

    /// <summary>fd's text for the error .NET raises for <paramref name="pattern"/>, its offset moved past each <c>(?P&lt;</c> rewritten to <c>(?&lt;</c>.</summary>
    private static string? Describe(string pattern)
    {
        RegexParseException error = ParseError(pattern);
        int offset = error.Offset;
        for (int found = pattern.IndexOf("(?P<", StringComparison.Ordinal); found >= 0 && found - (offset - error.Offset) < error.Offset; found = pattern.IndexOf("(?P<", found + 4, StringComparison.Ordinal))
        {
            offset++;
        }

        return FdRegexErrorText.Describe(pattern, error.Error, offset);
    }

    private static RegexParseException ParseError(string pattern) =>
        Assert.ThrowsExactly<RegexParseException>(() => new Regex(pattern.Replace("(?P<", "(?<", StringComparison.Ordinal), RegexOptions.NonBacktracking | RegexOptions.CultureInvariant));
}
