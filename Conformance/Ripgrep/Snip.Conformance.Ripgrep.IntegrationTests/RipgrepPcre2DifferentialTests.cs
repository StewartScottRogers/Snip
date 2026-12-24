namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Compares <c>snip search -P</c> with the pinned rg 16.0.0 on what .NET spells otherwise than PCRE2 or reads as something else
/// (ADR-0034, <see cref="RipgrepComparer" />).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class RipgrepPcre2DifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-o", "[[:upper:]]+")]
    [DataRow("-o", "[[:^alpha:]]+")]
    [DataRow("-o", "[[:alpha:]é-]+")]
    [DataRow("-i", "-o", "[[:upper:]]+|É")]
    [DataRow("[[:space:]]a")]
    [DataRow("\\Qα\\E|\\QA\\Eb")]
    [DataRow("(?P<n>a).*(?P=n)")]
    [DataRow("-o", "\\x{e9}")]
    [DataRow("-o", "\\pL+")]
    [DataRow("-o", "[^\\PL\\x{3b1}]+")]
    [DataRow("-w", "-o", "\\p{Lu}+")]
    [DataRow("-x", "(?i)alpha")]
    [DataRow("-U", "-o", "A$\\R[[:lower:]]")]
    [DataRow("--json", "(?<=\\p{L}[ ])[[:alpha:]]+")]
    [DataRow("--json", "-F", "-e", "caf", "-e", "[[:upper:]]", "-e", "na")]
    [DataRow("-r", "<$1>", "-e", "(?|(v)e|(f)é)", "-e", "x")]
    [DataRow("-S", "-c", "-e", "ALPHA", "-e", "\\Aalpha")]
    public async Task Search_Pcre2Syntax_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, new RipgrepRun(["-P", .. arguments, "data/b.txt"]) { StandardInput = string.Empty });

    // The console is built with InvariantGlobalization, in which .NET knows fewer pairs of letters than in the unit tests.
    [TestMethod]
    [DataRow("-i", "-o", "\\x{17f}")]
    [DataRow("-i", "-o", "[k-t]+")]
    [DataRow("-o", "(?:m++){2}|g")]
    [DataRow("-o", "\\Ga|(?=et)")]
    public async Task Search_WhatDotNetMatchesOtherwise_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, new RipgrepRun(["-P", .. arguments, "data/a.txt"]) { StandardInput = string.Empty });

    [TestMethod]
    [DataRow("(?P<n>a)(?P<n>b)")]
    [DataRow("é[[:foo:]]")]
    [DataRow("é[z-a]")]
    [DataRow("[:alpha:]")]
    [DataRow("\\Qa")]
    [DataRow("(?P=n)")]
    [DataRow("\\x{110000}")]
    [DataRow("\\x{d800}")]
    [DataRow("\\p{Foo}")]
    [DataRow("(?<=a+)b")]
    [DataRow("(a){0,5000}")]
    public async Task Search_FaultyPattern_MatchesRgsError(string pattern) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 2, new RipgrepRun("-P", pattern, "data/b.txt") { StandardInput = string.Empty });
}
