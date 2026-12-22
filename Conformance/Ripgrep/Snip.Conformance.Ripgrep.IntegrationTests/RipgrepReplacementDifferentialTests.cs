namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Compares <c>snip search -r</c> with the pinned rg 16.0.0 on capture groups, and both on patterns that name groups
/// (<see cref="RipgrepComparer" />).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class RipgrepReplacementDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-r", "$2 $1", "(\\w+) (\\w+)")]
    [DataRow("-r", "${1}x$1x$3${}${a b}${01}$$1${ 1}$-1${1", "(\\w+) (\\w+)")]
    [DataRow("-r", "$1|$2|$3|$v|$w", "(\\w)(?P<w>\\w+) (?P<v>\\w+)")]
    [DataRow("-P", "-r", "$1|$2|$3|$v|$w", "(\\w)(?<w>\\w+) (?P<v>\\w+)")]
    [DataRow("-P", "-r", "$1|$2", "(?<w>[ae])(l|t)?.*\\1")]
    [DataRow("-r", "$1|$2", "-e", "(a)", "-e", "(o)")]
    [DataRow("-w", "-r", "$1", "(\\w+)")]
    [DataRow("-o", "-r", "$1", "(\\w)\\w*")]
    [DataRow("--vimgrep", "-r", "$1", "(\\w)\\w*")]
    [DataRow("--json", "-r", "$w-$2-$9", "(a)(?P<w>l)")]
    [DataRow("--json", "-P", "-r", "$w-$2-$9", "(a)(?<w>l)")]
    [DataRow("--no-unicode", "-r", "$first", "(?P<first>a)")]
    [DataRow("--no-unicode", "-P", "(?<s>p)h(?!\\k<s>)")]
    [DataRow("--no-unicode", "(?s:t.)o")]
    [DataRow("--no-unicode", "-i", "\\x{73}")]
    public async Task Search_WithGroups_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, new RipgrepRun([.. arguments, "data/a.txt"]) { StandardInput = string.Empty });

    [TestMethod]
    [DataRow("(?P<n>a")]
    [DataRow("(?P<n>a)**")]
    [DataRow("(?P<n>a)(?P<m>b))")]
    public async Task Pcre2Error_AfterANamedGroup_CountsTheOffsetInThePatternGiven_MatchesRg(string pattern) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 2, new RipgrepRun("-P", pattern, "data/a.txt") { StandardInput = string.Empty });
}
