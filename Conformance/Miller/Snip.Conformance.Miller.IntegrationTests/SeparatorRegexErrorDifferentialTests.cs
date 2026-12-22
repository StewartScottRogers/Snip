namespace Snip.Conformance.Miller;

/// <summary>Compares the message for a separator regular expression Go refuses with the pinned mlr 6.24.0, one pattern for each kind of error.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class SeparatorRegexErrorDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--ifs-regex", "(a")]
    [DataRow("--ifs-regex", "a)")]
    [DataRow("--ifs-regex", "[a")]
    [DataRow("--ifs-regex", "[z-a]")]
    [DataRow("--ifs-regex", "[[:foo:]]")]
    [DataRow("--ifs-regex", @"\p{Foo}")]
    [DataRow("--ifs-regex", "*")]
    [DataRow("--ifs-regex", "a**")]
    [DataRow("--ifs-regex", "a{1001}")]
    [DataRow("--ifs-regex", @"\y")]
    [DataRow("--ifs-regex", @"(a)\1")]
    [DataRow("--ifs-regex", @"a\")]
    [DataRow("--ifs-regex", "(?=a)")]
    [DataRow("--ifs-regex", "(?<=a)")]
    [DataRow("--ips-regex", "(?!a)")]
    [DataRow("--ips-regex", "a*+")]
    public async Task BadPattern_WritesGoMessageAndExitsOne_MatchesMlr(string option, string pattern) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, "--idkvp", option, pattern, "cat", "in.csv")).ExitCode);
}
