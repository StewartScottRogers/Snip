using System.Text;

namespace Snip.Conformance.Duff;

/// <summary>
/// Runs <c>snip duplicates</c> and the pinned duff 0.5.2 on the same fixture, at least one test per option group
/// (Documentation/Product/Upstreams/Duff.md), and compares exit code, standard output and standard error byte for byte.
/// </summary>
/// <remarks>
/// duff publishes no binary (ADR-0032), so every case ends Inconclusive until <c>SNIP_UPSTREAM_DUFF</c> names a duff
/// 0.5.2 built from its source tag. duff lists files in the order it meets them, and a recursive walk meets them in
/// directory order, which differs between file systems; so every case names its files as operands in a fixed order,
/// and each directory a recursive case walks holds a single file. The fixture holds no links, so its answer is the
/// same on every platform; <see cref="DuffLinkDifferentialTests" /> has the cases that need links.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class DuffDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    // same.txt, copy.txt, nested/inner.txt and hidden/.secret.txt hold the same bytes; other.txt differs;
    // big-one and big-copy are the same 9002 bytes, and big-other differs from them only after the first 4096;
    // empty-one and empty-two are both empty.
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("same.txt", "duplicate content\n")
        .AddFile("copy.txt", "duplicate content\n")
        .AddFile("other.txt", "different content\n")
        .AddFile("nested/inner.txt", "duplicate content\n")
        .AddFile("hidden/.secret.txt", "duplicate content\n")
        .AddFile("empty-one", string.Empty)
        .AddFile("empty-two", string.Empty)
        .AddFile("big-one", new string('x', 9000) + "a\n")
        .AddFile("big-copy", new string('x', 9000) + "a\n")
        .AddFile("big-other", new string('x', 9000) + "b\n");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task NoOption_ReportsTheClusterOfOperands_MatchesDuff() =>
        await AssertMatchesDuffAsync("same.txt", "copy.txt", "other.txt");

    [TestMethod]
    public async Task NoOption_NoDuplicates_PrintsNothing_MatchesDuff() =>
        await AssertMatchesDuffAsync("same.txt", "other.txt");

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Recursive_SearchesDirectoryOperands_MatchesDuff(bool recursive) =>
        await AssertMatchesDuffAsync(recursive ? ["-r", "same.txt", "nested"] : ["same.txt", "nested"]);

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task All_IncludesHiddenFilesWhenRecursive_MatchesDuff(bool all) =>
        await AssertMatchesDuffAsync(all ? ["-r", "-a", "same.txt", "hidden"] : ["-r", "same.txt", "hidden"]);

    [TestMethod]
    [DataRow("-e")]
    [DataRow("-er")]
    public async Task Excess_ListsAllButOneFileWithNoHeader_MatchesDuff(string option) =>
        await AssertMatchesDuffAsync(option, "same.txt", "copy.txt", "nested");

    [TestMethod]
    [DataRow("%n %i %s %d %c %% %x")]
    [DataRow("cluster %i")]
    [DataRow("")]
    public async Task Format_SetsTheClusterHeader_MatchesDuff(string format) =>
        await AssertMatchesDuffAsync("-f", format, "same.txt", "copy.txt");

    [TestMethod]
    public async Task Format_AttachedArgument_MatchesDuff() =>
        await AssertMatchesDuffAsync("-f%n files", "same.txt", "copy.txt");

    [TestMethod]
    public async Task Thorough_ComparesByteByByteWithNoDigestInTheHeader_MatchesDuff() =>
        await AssertMatchesDuffAsync("-t", "same.txt", "copy.txt", "other.txt");

    [TestMethod]
    public async Task Thorough_WithADigestInTheFormat_IsAnError_MatchesDuff() =>
        await AssertMatchesDuffAsync("-t", "-f", "%d", "same.txt", "copy.txt");

    [TestMethod]
    [DataRow("sha1")]
    [DataRow("sha256")]
    [DataRow("SHA384")]
    [DataRow("sha512")]
    [DataRow("md5")]
    public async Task Digest_ChoosesTheDigestFunction_MatchesDuff(string digest) =>
        await AssertMatchesDuffAsync("-d", digest, "same.txt", "copy.txt");

    [TestMethod]
    public async Task Digest_MissingArgument_IsAUsageError_MatchesDuff() => await AssertMatchesDuffAsync("-d");

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Zero_LeavesOutEmptyFiles_MatchesDuff(bool zero) =>
        await AssertMatchesDuffAsync(zero
            ? ["-z", "empty-one", "empty-two", "same.txt", "copy.txt"]
            : ["empty-one", "empty-two", "same.txt", "copy.txt"]);

    [TestMethod]
    public async Task NullTerminated_EndsEachFileNameInNul_MatchesDuff() =>
        await AssertMatchesDuffAsync("-0", "same.txt", "copy.txt");

    [TestMethod]
    public async Task NullTerminated_ReadsNulSeparatedNamesFromStandardInput_MatchesDuff() =>
        await AssertMatchesDuffAsync("same.txt\0copy.txt\0other.txt\0", "-0");

    [TestMethod]
    public async Task NoOperand_ReadsOneNamePerLineFromStandardInput_MatchesDuff() =>
        await AssertMatchesDuffAsync("same.txt\ncopy.txt\nother.txt\n", []);

    [TestMethod]
    [DataRow("same.txt\0x\ncopy.txt\0\n")]
    [DataRow("\0same.txt\ncopy.txt\n")]
    [DataRow("same.txt\0copy.txt\0")]
    [DataRow("no-such-file\0same.txt\n")]
    public async Task NoOperand_ANameThatHoldsNul_EndsThere_MatchesDuff(string names) =>
        await AssertMatchesDuffAsync(names, []);

    // Windows is left out on purpose: there snip drops the CR (ADR-0382), and duff has no Windows build.
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("same.txt\r\ncopy.txt\r\n")]
    [DataRow("\r\nsame.txt\ncopy.txt\r")]
    [DataRow("\uFEFFsame.txt\ncopy.txt\n")]
    public async Task NoOperand_CarriageReturnsAndAByteOrderMark_StayInTheName_MatchesDuff(string names) =>
        await AssertMatchesDuffAsync(names, []);

    [TestMethod]
    public async Task Help_PrintsUsage_MatchesDuff() => await AssertMatchesDuffAsync("-h");

    [TestMethod]
    public async Task Version_PrintsTheVersion_MatchesDuff() => await AssertMatchesDuffAsync("-v");

    [TestMethod]
    [DataRow("-x")]
    [DataRow("--nope")]
    public async Task UnknownOption_IsAUsageError_MatchesDuff(string option) => await AssertMatchesDuffAsync(option);

    [TestMethod]
    public async Task MissingFile_WarnsAndCarriesOn_MatchesDuff() =>
        await AssertMatchesDuffAsync("same.txt", "no-such-file", "copy.txt");

    [TestMethod]
    [DataRow("0")]
    [DataRow("1")]
    [DataRow("9002")]
    [DataRow("100000")]
    public async Task SampleLimit_ChangesNoCluster_MatchesDuff(string limit) =>
        await AssertMatchesDuffAsync("-l", limit, "big-one", "big-copy", "big-other", "same.txt", "copy.txt");

    [TestMethod]
    [DataRow("nope")]
    [DataRow("12abc")]
    [DataRow("")]
    [DataRow("-1")]
    [DataRow("99999999999999999999999")]
    public async Task SampleLimit_AnOddValue_MatchesDuff(string limit) =>
        await AssertMatchesDuffAsync("-l", limit, "big-one", "big-copy", "big-other");

    [TestMethod]
    public async Task SampleLimit_MissingArgument_IsAUsageError_MatchesDuff() => await AssertMatchesDuffAsync("-l");

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Quiet_SuppressesWarnings_MatchesDuff(bool quiet) =>
        await AssertMatchesDuffAsync(quiet
            ? ["-q", "same.txt", "no-such-file", "nested", "copy.txt"]
            : ["same.txt", "no-such-file", "nested", "copy.txt"]);

    [TestMethod]
    [DataRow("-l", "nope")]
    [DataRow("-d", "crc32")]
    [DataRow("-t", "-f%d")]
    [DataRow("-x", "-r")]
    public async Task Quiet_AgainstOtherDiagnostics_MatchesDuff(string option, string value) =>
        await AssertMatchesDuffAsync("-q", option, value, "same.txt", "copy.txt");

    private Task AssertMatchesDuffAsync(params string[] arguments) => AssertMatchesDuffAsync(string.Empty, arguments);

    private async Task AssertMatchesDuffAsync(string standardInput, params string[] arguments)
    {
        string? duff = UpstreamEnvironment.Find("duff", System.Environment.GetEnvironmentVariable);
        if (duff is null)
        {
            Assert.Inconclusive($"duff is not installed: set {UpstreamEnvironment.VariableName("duff")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-duff-");
        try
        {
            DifferentialCase differentialCase = new(["duplicates"], arguments)
            {
                StandardInput = Encoding.UTF8.GetBytes(standardInput),
            };
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), duff, SnipExecutablePath)
                .RunAsync(differentialCase, Fixture, Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, $"duff {string.Join(' ', arguments)}{System.Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
