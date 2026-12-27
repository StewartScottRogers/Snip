using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares <c>-I</c> with the pinned mlr 6.24.0: exit code, standard output, standard error and what every file holds afterwards. Both
/// programs run on copies in a temporary directory.
/// </summary>
/// <remarks>
/// <c>KnownDifferences.txt</c> lists what is not compared: the temporary file mlr leaves after a failure on Windows, compressed files,
/// a folder, and JSON that is not UTF-8. Other text that is not UTF-8 is in <see cref="MillerRawBytesDifferentialTests"/>.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed partial class MillerInPlaceDifferentialTests
{
    private static readonly FixtureTreeBuilder Files = new FixtureTreeBuilder()
        .AddFile("x.csv", "a,b\n1,2\n3,4\n")
        .AddFile("y.csv", "a,b\n5,6\n7,8\n")
        .AddFile("sub/z.csv", "a,b\n9,1\n")
        .AddFile("ragged.csv", "a,b\n1,2\n3,4,5\n")
        .AddFile("comments.csv", "#first\na\n1\n#second\n2\n")
        .AddFile("short.json", "[{\"a\":1},")
        .AddFile("packed.bz2", "not read");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--csv", "put", "$c=NR.\":\".FILENAME.\":\".FILENUM", "x.csv", "y.csv")]
    [DataRow("--csv", "put", "$c=NR.\":\".FILENAME.\":\".FILENUM", "sub/z.csv", "x.csv")]
    [DataRow("--csv", "head", "-n", "1", "x.csv", "y.csv")]
    [DataRow("--csv", "sort", "-nr", "a", "x.csv", "y.csv")]
    [DataRow("--csv", "--seed", "1", "put", "$c=urandint(1,1000)", "x.csv", "y.csv")]
    [DataRow("--csv", "put", "@s+=$a;$c=@s", "x.csv", "y.csv")]
    [DataRow("--csv", "put", "$c=ENV[\"SNIP_T\"];ENV[\"SNIP_T\"]=\"set\"", "x.csv", "y.csv")]
    [DataRow("--csv", "put", "$a=$a+1", "x.csv", "x.csv")]
    [DataRow("--icsv", "--ojson", "cat", "x.csv")]
    [DataRow("--icsv", "--oxtab", "--from", "x.csv", "--from", "y.csv", "head", "-n", "1")]
    [DataRow("--csv", "--pass-comments", "cat", "comments.csv")]
    [DataRow("--csv", "nothing", "x.csv")]
    [DataRow("--icsv", "--ojson", "nothing", "x.csv")]
    public async Task Run_InPlace_MatchesMlr(params string[] arguments) => await this.AssertMatchesAsync(0, arguments);

    [TestMethod]
    [DataRow("--csv", "put", "begin{print \"B\"} print \"p\"; end{print \"E\";dump}", "x.csv")]
    [DataRow("--csv", "put", "-q", "emit mapsum($*,{\"c\":1}); print \"p\"", "x.csv")]
    [DataRow("--csv", "put", "print > stdout, \"p\"; dump > stdout, $*; eprint \"e\"", "x.csv")]
    [DataRow("--icsv", "--ojson", "put", "-q", "tee > stdout, $*", "x.csv", "y.csv")]
    [DataRow("--csv", "put", "-v", "$c=1", "x.csv", "y.csv")]
    [DataRow("--csv", "put", "-v", "-X", "$c=1", "x.csv", "y.csv")]
    [DataRow("--csv", "put", "$c=fmtnum($a,\"abc\")", "x.csv")]
    [DataRow("--csv", "tee", "out.csv", "then", "put", "$a=1", "x.csv", "y.csv")]
    [DataRow("--csv", "split", "-n", "1", "x.csv", "y.csv")]
    [DataRow("--csv", "join", "-j", "a", "-f", "y.csv", "x.csv")]
    public async Task Run_InPlaceWithOtherOutput_MatchesMlr(params string[] arguments) => await this.AssertMatchesAsync(0, arguments);

    [TestMethod]
    [DataRow("--csv", "cat")]
    [DataRow("-n", "--csv", "cat", "x.csv")]
    [DataRow("--csv", "seqgen", "--start", "1", "--stop", "2", "x.csv")]
    [DataRow("--csv", "put", "$a=9", "x.csv", "nosuch.csv", "y.csv")]
    [DataRow("--csv", "put", "$a=9", "x.csv", "http://127.0.0.1/z.csv", "y.csv")]
    [DataRow("--csv", "put", "$a=9", "x.csv", "file://y.csv", "y.csv")]
    [DataRow("--csv", "put", "$a=9", "x.csv", "packed.bz2", "y.csv")]
    [DataRow("--csv", "put", "$a=9", "x.csv", "ragged.csv", "y.csv")]
    [DataRow("--csv", "--records-per-batch", "1", "put", "$a=9", "x.csv", "ragged.csv", "y.csv")]
    [DataRow("--csv", "--bz2in", "cat", "x.csv")]
    [DataRow("--csv", "--gzin", "cat", "x.csv")]
    [DataRow("--csv", "--prepipe", "cat", "cat", "x.csv")]
    [DataRow("--csv", "--prepipex", "cat", "cat", "nosuch.csv")]
    [DataRow("--json", "cat", "short.json")]
    [DataRow("--json", "--records-per-batch", "1", "cat", "short.json")]
    [DataRow("--csv", "put", "$c=asserting_string($a)", "x.csv")]
    [DataRow("--csv", "put", "$c=", "x.csv")]
    [DataRow("--csv", "tee", "nodir/out.csv", "x.csv")]
    [DataRow("--csv", "join", "-j", "a", "-f", "nosuch.csv", "x.csv")]
    [DataRow("--csv", "-x", "put", "$b=9;$a==7{$c=abs(\"x\")}", "x.csv", "y.csv")]
    public async Task Run_InPlaceThatFails_MatchesMlr(params string[] arguments) => await this.AssertMatchesAsync(1, arguments);

    /// <summary>Outside Windows a file can have a name that looks like a URL (<c>file:/q.csv</c> for <c>file://q.csv</c>), and is refused; <c>http:</c> is a file here, not a folder.</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("file://q.csv")]
    [DataRow("file://nosuch.csv")]
    [DataRow("file://")]
    [DataRow("http://q.csv")]
    [DataRow("https://q.csv")]
    public async Task Run_InPlaceOnANameLikeAUrlOutsideWindows_MatchesMlr(string name)
    {
        FixtureTreeBuilder files = new FixtureTreeBuilder()
            .AddFile("x.csv", "a\n1\n")
            .AddFile("y.csv", "a\n2\n")
            .AddFile("file:/q.csv", "a\n3\n")
            .AddFile("http:", "a\n4\n");

        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(
            TestContext, files, new TidyingRunner(null), "-I", "--csv", "put", "$a=9", "x.csv", name, "y.csv")).ExitCode);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task Run_InPlaceOnAReadOnlyFile_MatchesMlrButForTheTemporaryName() =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(
            TestContext, Files, new TidyingRunner("x.csv"), "-I", "--csv", "put", "$a=9", "y.csv", "x.csv")).ExitCode);

    private async Task AssertMatchesAsync(int exitCode, string[] arguments) =>
        Assert.AreEqual(exitCode, (await MillerComparer.AssertMatchesWithWrittenFilesAsync(TestContext, Files, new TidyingRunner(null), ["-I", .. arguments])).ExitCode);

    [GeneratedRegex(@"mlr-in-place-\d+")]
    private static partial Regex TemporaryName();

    /// <summary>
    /// Runs a program with one file read-only, if one is named, then deletes the temporary files mlr left, never snip's, and puts one
    /// name in place of the random one in standard error.
    /// </summary>
    private sealed class TidyingRunner(string? readOnlyFile) : IProcessRunner
    {
        private readonly ChildProcessRunner runner = new();

        public async Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
        {
            string? readOnlyPath = readOnlyFile is null ? null : Path.Combine(command.WorkingDirectory, readOnlyFile);
            SetReadOnly(readOnlyPath, true);
            ProcessResult result;
            try
            {
                result = await runner.RunAsync(command, cancellation);
            }
            finally
            {
                SetReadOnly(readOnlyPath, false);
            }

            if (Path.GetFileNameWithoutExtension(command.ExecutablePath) == "mlr")
            {
                foreach (string leftover in Directory.GetFiles(command.WorkingDirectory, "mlr-in-place-*"))
                {
                    File.Delete(leftover);
                }
            }

            string standardError = TemporaryName().Replace(Encoding.UTF8.GetString(result.StandardError.Span), "mlr-in-place-N");
            return result with { StandardError = Encoding.UTF8.GetBytes(standardError) };
        }

        private static void SetReadOnly(string? path, bool readOnly)
        {
            if (path is not null)
            {
                _ = new FileInfo(path) { IsReadOnly = readOnly };
            }
        }
    }
}
