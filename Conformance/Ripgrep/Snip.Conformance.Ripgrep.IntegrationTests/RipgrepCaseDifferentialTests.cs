namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Compares <c>snip search</c> with the pinned rg 16.0.0 on which letters are one when case is ignored (<see cref="RipgrepComparer" />). The
/// built snip has <c>InvariantGlobalization</c>, which the unit tests do not.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class RipgrepCaseDifferentialTests
{
    private const string Letters = "s S \u017F\nk K \u212A\n\u00E5 \u00C5 \u212B\n\u0390 \u1FD3\n\u03B0 \u1FE3\n\uFB05 \uFB06\n\u03C3 \u03C2 \u03A3\ni I \u0130 \u0131\n\u2160 \u2170\n1\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-i", "-c", "s")]
    [DataRow("-i", "-c", "\\x{17f}")]
    [DataRow("-i", "-c", "\\x{390}")]
    [DataRow("-i", "-c", "\\x{1fe3}")]
    [DataRow("-i", "-c", "\\x{fb05}")]
    [DataRow("-i", "-o", "[i-s]")]
    [DataRow("-i", "-o", "[^i-s\u03C2]+")]
    [DataRow("-i", "-o", "\\p{Lu}")]
    [DataRow("-i", "-o", "[^\\P{Lu}s]")]
    [DataRow("-i", "-o", "[[:upper:]]")]
    [DataRow("-i", "-o", "-F", "\u03C2")]
    [DataRow("-i", "-o", "-w", "\u017F")]
    [DataRow("-i", "-o", "-x", "\u017F . .")]
    [DataRow("-i", "-o", "(?-i)s|\u212B")]
    [DataRow("-i", "-o", "(?-i:s)|k")]
    [DataRow("-i", "-o", "(?:s|)+ ")]
    [DataRow("-o", "(?i)s|(?-i)\u03C2")]
    [DataRow("-S", "-o", "\u017F|i")]
    [DataRow("-S", "-o", "\u2160|s")]
    [DataRow("-S", "-o", "-F", "\u2160")]
    [DataRow("-S", "-o", "-P", "\u2160|s")]
    [DataRow("-i", "-o", "-P", "(\\S) \\1")]
    public async Task Search_IgnoringCase_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, new RipgrepRun(arguments) { StandardInput = Letters });

    // A letter whose other form lies in another row's range is found there, and one with both forms in the range proves nothing.
    [TestMethod]
    [DataRow("[\\x{1}-\\x{5a}]")]
    [DataRow("[\\x{61}-\\x{de}]")]
    [DataRow("[\\x{df}-\\x{17f}]")]
    [DataRow("[\\x{180}-\\x{344}]")]
    [DataRow("[\\x{345}-\\x{3a9}]")]
    [DataRow("[\\x{3b0}-\\x{42f}]")]
    [DataRow("[\\x{430}-\\x{fff}]")]
    [DataRow("[\\x{1000}-\\x{1c84}]")]
    [DataRow("[\\x{1c85}-\\x{1f07}]")]
    [DataRow("[\\x{1f08}-\\x{2bff}]")]
    [DataRow("[\\x{2c00}-\\x{a64a}]")]
    [DataRow("[\\x{a64b}-\\x{fb05}]")]
    [DataRow("[\\x{fb06}-\\x{ff3a}]")]
    public async Task Search_EveryCharacterUpToFFFF_MatchesRg(string pattern) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, new RipgrepRun("-a", "-i", pattern) { StandardInput = EachOnALine(1, char.MaxValue) });

    [TestMethod]
    [DataRow("-c", "\\w")]
    [DataRow("-o", "\\w")]
    [DataRow("-o", "\\W")]
    [DataRow("-o", "[\\W\\d]")]
    [DataRow("-o", "[^\\W\\d_]")]
    [DataRow("-o", "\\b.\\b")]
    [DataRow("-c", "^\\B")]
    public async Task Search_WordClassOnEveryCharacter_MatchesRg(string option, string pattern) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, new RipgrepRun("-a", option, pattern) { StandardInput = EachOnALine(1, 0x3FFFF) });

    [TestMethod]
    [DataRow("-o", "-b", "\\b")]
    [DataRow("-o", "-b", "\\B")]
    [DataRow("-o", "-b", "\\bx")]
    [DataRow("-o", "-b", "x\\B")]
    [DataRow("-o", "-b", "-w", "x")]
    [DataRow("-o", "-b", "-w", "\u2160")]
    [DataRow("-o", "-b", "-w", "\u0903")]
    [DataRow("-o", "-b", "-U", "\\w+\\s\\b")]
    public async Task Search_BesideWordCharactersThatDotNetHasNot_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(
            TestContext, 0, new RipgrepRun(arguments) { StandardInput = "x\u0903 x \u0903x\n\u2160 \u2160x x\u2160\n\u0903 .\u0903.\nx\U00010400 \U0001F600x \U00010400x\nx-x\n" });

    private static string EachOnALine(int first, int last) =>
        string.Concat(Enumerable.Range(first, last - first + 1).Where(code => code is < 0xD800 or > 0xDFFF).Select(code => char.ConvertFromUtf32(code) + "\n"));
}
