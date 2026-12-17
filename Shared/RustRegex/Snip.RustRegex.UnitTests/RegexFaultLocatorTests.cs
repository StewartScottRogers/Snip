using System.Text.RegularExpressions;

namespace Snip.RustRegex;

[TestClass]
public sealed class RegexFaultLocatorTests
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
    [DataRow("(?<a)", "    ^", "invalid capture group character")]
    [DataRow("(?<a.b)", "      ^", "invalid capture group character")]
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
    public void Locate_AMappedError_FindsTheRegexCratesReasonAndSpan(string pattern, string caret, string reason)
    {
        RegexFault? fault = Locate(pattern);

        Assert.IsNotNull(fault);
        Assert.AreEqual(caret, new string(' ', fault.Value.Start) + new string('^', fault.Value.Length));
        Assert.AreEqual(reason, fault.Value.Reason);
    }

    [TestMethod]
    [DataRow("a**")]
    [DataRow("\\pZ")]
    [DataRow("\\x{41}")]
    [DataRow("(?U)")]
    [DataRow("(?U:a)")]
    public void Locate_AnErrorTheRegexCrateDoesNotRaise_ReturnsNull(string pattern)
    {
        RegexFault? fault = Locate(pattern);

        Assert.IsNull(fault);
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
    [DataRow("a[", 0)]
    [DataRow("(a)", 0)]
    public void LastUnclosedGroup_Pattern_FindsTheInnermostOpenGroupOrZero(string pattern, int expected)
    {
        int index = RegexFaultLocator.LastUnclosedGroup(pattern);

        Assert.AreEqual(expected, index);
    }

    [TestMethod]
    public void Locate_ACaptureNameRunningToTheEnd_IsAnUnclosedName()
    {
        RegexFault? fault = RegexFaultLocator.Locate("(?<ab", RegexParseError.CaptureGroupNameInvalid, 4);

        Assert.AreEqual(new RegexFault("unclosed capture group name", 5, 1), fault);
    }

    [TestMethod]
    public void Locate_NullPattern_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => RegexFaultLocator.Locate(null!, RegexParseError.Unknown, 0));
        Assert.ThrowsExactly<ArgumentNullException>(() => RegexFaultLocator.LastUnclosedGroup(null!));
    }

    /// <summary>The fault for the error .NET raises for <paramref name="pattern"/>, its offset moved past each <c>(?P&lt;</c> rewritten to <c>(?&lt;</c>.</summary>
    private static RegexFault? Locate(string pattern)
    {
        RegexParseException error = Assert.ThrowsExactly<RegexParseException>(() => new Regex(pattern.Replace("(?P<", "(?<", StringComparison.Ordinal), RegexOptions.NonBacktracking | RegexOptions.CultureInvariant));
        int offset = error.Offset;
        for (int found = pattern.IndexOf("(?P<", StringComparison.Ordinal); found >= 0 && found - (offset - error.Offset) < error.Offset; found = pattern.IndexOf("(?P<", found + 4, StringComparison.Ordinal))
        {
            offset++;
        }

        return RegexFaultLocator.Locate(pattern, error.Error, offset);
    }
}
