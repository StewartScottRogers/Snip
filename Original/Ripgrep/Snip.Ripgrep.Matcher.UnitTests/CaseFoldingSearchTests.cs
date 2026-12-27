using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

/// <summary>The texts found are those rg 16.0.0 finds, measured with it.</summary>
[TestClass]
public sealed class CaseFoldingSearchTests
{
    private const string Letters = "k K \u212A s S \u017F \u03C3 \u03C2 \u03A3 \u01C5 \u01C6 \u0138 \u0345 1";

    [TestMethod]
    [DataRow("s", "sS\u017F")]
    [DataRow("\\x{17f}", "sS\u017F")]
    [DataRow("\u03C2", "\u03C3\u03C2\u03A3")]
    [DataRow("[j-l]", "kK\u212A")]
    [DataRow("[^j-l\\s]", "sS\u017F\u03C3\u03C2\u03A3\u01C5\u01C6\u0138\u03451")]
    [DataRow("[^[^\u03C3]]", "\u03C3\u03C2\u03A3")]
    [DataRow("\\p{Lu}", "kK\u212AsS\u017F\u03C3\u03C2\u03A3\u01C5\u01C6\u0345")]
    [DataRow("[^\\p{Lu}\\s]", "\u01381")]
    [DataRow("[^\\P{Lu}k]", "sS\u017F\u03C3\u03C2\u03A3\u01C5\u01C6\u0345")]
    [DataRow("\\p{Lt}", "\u01C5\u01C6")]
    [DataRow("[[:upper:]]", "kK\u212AsS\u017F")]
    [DataRow("(?-i)s", "s")]
    [DataRow("(?-i:s)|k", "kK\u212As")]
    [DataRow("(?:s|)+", "sS\u017F")]
    public void FindMatches_Insensitive_FindsWhatRgFinds(string pattern, string expected)
    {
        IReadOnlyList<MatchSpan> matches = RipgrepMatcher.Build(new MatcherOptions { Patterns = [pattern], Case = CaseMode.Insensitive }).FindMatches(Letters);

        Assert.AreEqual(expected, string.Concat(matches.Select(match => Letters.Substring(match.Index, match.Length))));
    }
}
