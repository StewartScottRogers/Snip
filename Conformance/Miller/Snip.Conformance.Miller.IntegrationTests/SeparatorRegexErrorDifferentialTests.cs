namespace Snip.Conformance.Miller;

/// <summary>Compares the message for a separator regular expression Go refuses with the pinned mlr 6.24.0, one pattern for each kind of error.</summary>
/// <remarks>
/// On Windows mlr.exe itself replaces an argument that is a wildcard pattern, such as <c>*</c>, with the names of the files it
/// matches, wherever the argument stands and even when it was quoted. With <c>MSYSTEM</c> set to any text, as in an MSYS2 shell,
/// it leaves every argument alone. So each case sets it, and the pattern reaches the regular expression parser whatever files
/// the directory holds. On other systems mlr does not read <c>MSYSTEM</c>.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class SeparatorRegexErrorDifferentialTests
{
    private static readonly Dictionary<string, string?> ArgumentsLeftAlone = new() { ["MSYSTEM"] = "UCRT64" };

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
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesInEnvironmentAsync(TestContext, ArgumentsLeftAlone, "--idkvp", option, pattern, "cat", "in.csv")).ExitCode);
}
