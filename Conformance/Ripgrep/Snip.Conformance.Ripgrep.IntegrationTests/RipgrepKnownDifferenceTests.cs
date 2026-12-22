namespace Snip.Conformance.Ripgrep;

/// <summary>
/// The command lines on which <c>snip search</c> is known to differ from the pinned rg 16.0.0, each a line in
/// Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt. A case ends Inconclusive while the difference
/// is there and passes once its task has closed it; then move the case to another class and remove that line.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class RipgrepKnownDifferenceTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("BL-118", 0, "--color=always", "hello", "src")]
    [DataRow("BL-479", 0, "-U", "one\\nbeta", "data/a.txt")]
    [DataRow("BL-479", 0, "--null-data", "alpha", "late.bin")]
    [DataRow("BL-480", 0, "--files", "--no-ignore", "--ignore-vcs", "--sort", "path")]
    [DataRow("BL-480", 0, "--generate", "complete-nushell")]
    [DataRow("BL-482", 0, "--debug", "hello", "src")]
    [DataRow("BL-483", 0, "--json", "hel", "bin.dat")]
    [DataRow("BL-483", 0, "--crlf", "-o", "alpha", "data/crlf.txt")]
    [DataRow("BL-483", 0, "--vimgrep", "--no-column", "alpha", "data/a.txt")]
    [DataRow("BL-484", 0, "--stats", "alpha", "utf16.txt")]
    [DataRow("BL-485", 2, "a\\x00", "src")]
    [DataRow("BL-485", 2, "\\w{500}{5}", "src")]
    [DataRow("BL-485", 0, "-o", ".", "data/latin1.txt")]
    [DataRow("BL-486", 0, "-r", "$2 $1", "(\\w+) (\\w+)", "data/a.txt")]
    [DataRow("BL-491", 0, "-o", "", "data/a.txt")]
    public async Task KnownDifference_IsInconclusiveUntilItsTaskIsDone(string task, int exitCode, params string[] arguments)
    {
        DifferentialOutcome outcome = await RipgrepComparer.CompareAsync(TestContext, new RipgrepRun(arguments));

        Assert.AreEqual(exitCode, outcome.Upstream.ExitCode);
        if (!outcome.IsMatch)
        {
            Assert.Inconclusive($"{task}: {outcome.DifferenceReport}");
        }
    }
}
