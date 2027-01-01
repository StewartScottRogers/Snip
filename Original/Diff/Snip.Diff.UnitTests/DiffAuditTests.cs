using System.Text;
using Snip.Command.Abstractions;

namespace Snip.Diff;

// What the audit of snip diff found (BL-1041); every expected answer was measured from the pinned diff.
[TestClass]
public sealed class DiffAuditTests
{
    private const string Change = "1c1\n< 1\n---\n> 2\n";

    private static DiffRun Cases() => new DiffRun()
        .Folder("D", "E")
        .With("D/b.txt", "1\n").With("E/b.txt", "2\n")
        .With("p", "B.TXT\n");

    [TestMethod]
    [DataRow("-x", "B.TXT", "--ignore-file-name-case", true)]
    [DataRow("--ignore-file-name-case", "-x", "B.TXT", false)]
    [DataRow("-X", "p", "--ignore-file-name-case", true)]
    [DataRow("--ignore-file-name-case", "-X", "p", false)]
    public void AnExclusion_TakesTheCaseRuleInForceWhereItStands(string first, string second, string third, bool compared)
    {
        (int exit, string output, _) = Cases().Run(first, second, third, "D", "E");

        Assert.AreEqual((compared ? 1 : 0, compared), (exit, output.EndsWith(Change, StringComparison.Ordinal)));
    }

    [TestMethod]
    public void ACaseRuleTakenBackLater_LeavesAnEarlierExclusionAsItWas()
    {
        (int, string, string) result = Cases().Run("--ignore-file-name-case", "-x", "B.TXT", "--no-ignore-file-name-case", "D", "E");

        Assert.AreEqual((0, string.Empty, string.Empty), result);
    }

    [TestMethod]
    public void StandardInputAsTheFirstFileAgain_IsABadDescriptor()
    {
        DiffRun run = new DiffRun().With("a", "1\n").With("b", "2\n");

        Assert.AreEqual(
            (2, string.Empty, "diff: -: Bad file descriptor\n"),
            run.RunWithInput("1\n", "--from-file=-", "a", "b"));
    }

    [TestMethod]
    public void StandardInputAsTheSecondFileAgain_ComparesTheFirstWithItself()
    {
        DiffRun run = new DiffRun().With("a", "1\n").With("b", "2\n");

        Assert.AreEqual(
            (0, "Files a and - are identical\nFiles b and - are identical\n", string.Empty),
            run.RunWithInput("1\n", "-s", "--to-file=-", "a", "b"));
    }

    [TestMethod]
    public void AFolderWhereTheFileIsSought_IsADirectory()
    {
        DiffRun run = new DiffRun().With("sp ace", "1\n").Folder("F", "F/sp ace");

        Assert.AreEqual((2, string.Empty, "diff: F/sp ace: Is a directory\n"), run.Run("sp ace", "F"));
    }

    [TestMethod]
    [DataRow("a/x", false)]
    [DataRow("a/", false)]
    [DataRow("a/x/y", false)]
    [DataRow(@"a\x", true)]
    public void APathThatGoesOnPastAFile_IsNotADirectory(string path, bool windows)
    {
        DiffRun run = new DiffRun { Windows = windows }.With("a", "1\n").With("b", "2\n");

        (int exit, _, string error) = run.Run(path, "b");

        Assert.AreEqual(2, exit);
        StringAssert.EndsWith(error, ": Not a directory\n", StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow("d/x")]
    [DataRow("nodir/x")]
    public void AMissingFileInAFolder_IsNoSuchFile(string path)
    {
        DiffRun run = new DiffRun().With("b", "2\n").Folder("d");

        Assert.AreEqual((2, string.Empty, $"diff: {path}: No such file or directory\n"), run.Run(path, "b"));
    }

    [TestMethod]
    public void TwoFilesOfOneLabelWithoutANewline_AreEachComplainedOf()
    {
        DiffRun run = new DiffRun().Folder("P", "Q").With("P/m", "1").With("Q/m", "1\n").With("P/n", "1").With("Q/n", "1\n");

        const string Complaint = "diff: L: No newline at end of file\n\n";
        Assert.AreEqual((2, string.Empty, Complaint + Complaint), run.Run("-r", "-e", "--label", "L", "P", "Q"));
    }

    [TestMethod]
    [DataRow("--new-group-format=y")]
    [DataRow("--old-group-format=y")]
    public void AConflictWithIfdef_NamesTheUnchangedFormatFirst(string other)
    {
        (_, _, string error) = new DiffRun().Run(other, "--unchanged-group-format=x", "-D", "N", "a", "b");

        StringAssert.StartsWith(error, "diff: conflicting -D option value '%='\n", StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow("missing operand after ‘a’", "a")]
    [DataRow("extra operand ‘c’", "a", "b", "c")]
    [DataRow("invalid context length ‘x’", "-U", "x", "a", "b")]
    [DataRow("invalid horizon length ‘z’", "--horizon-lines=z", "a", "b")]
    [DataRow("invalid width ‘0’", "-W", "0", "a", "b")]
    [DataRow("invalid tabsize ‘0’", "--tabsize=0", "a", "b")]
    public void AUsageError_QuotesAsTheLocaleDoes(string complaint, params string[] arguments)
    {
        DiffRun run = new();
        run.Variables["LC_ALL"] = "C.UTF-8";

        (_, _, string error) = run.Run(arguments);

        StringAssert.StartsWith(error, $"diff: {complaint}\n", StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow(true, "123456789012\u00AD3\n")]
    [DataRow(false, "123456789012\u00AD\n")]
    public void ASoftHyphenByte_TakesNoColumnInTheWindowsBuild(bool windows, string column)
    {
        DiffRun run = new() { Windows = windows };
        run.Files["c"] = Encoding.Latin1.GetBytes("123456789012\u00AD345\n");
        using MemoryStream bytes = new();
        using StreamWriter output = new(bytes, Encoding.Latin1) { AutoFlush = true };
        using StringWriter error = new();

        run.Command().Run(new SnipInvocation(["-y", "-t", "-W", "30", "c", "c"], TextReader.Null, output, error, CancellationToken.None));

        StringAssert.EndsWith(Encoding.Latin1.GetString(bytes.ToArray()), column, StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task AFlagOfManyZeros_IsReadInLinearTime()
    {
        string format = "%" + new string('0', 30_000);

        // Trying every split of the zeros between flags and width takes over half a minute.
        IReadOnlyList<FormatPart> parts = await Task.Run(() => FormatParser.Line(format)).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.AreEqual(format, string.Concat(parts.Cast<TextPart>().Select(part => Encoding.UTF8.GetString(part.Bytes))));
    }

    [TestMethod]
    [Timeout(30000, CooperativeCancellation = true)]
    public void ACancelledRun_DoesNotWaitForAFileThatNeverOpens()
    {
        using ManualResetEventSlim release = new();
        using ManualResetEventSlim closed = new();
        using CancellationTokenSource cancelled = new();
        DiffRun run = new DiffRun().With("a", "1\n").With("b", "2\n");
        DiffCommand command = new(new WaitingOpen(run, release, closed, cancelled)) { ReadVariable = _ => null };
        using StringWriter output = new();
        using StringWriter error = new();

        Assert.ThrowsExactly<OperationCanceledException>(
            () => command.Run(new SnipInvocation(["a", "b"], TextReader.Null, output, error, cancelled.Token)));

        // The run stopped while the file was still being opened, and the file opened after it had gone is closed.
        Assert.IsFalse(closed.IsSet);
        release.Set();
        Assert.IsTrue(closed.Wait(TimeSpan.FromSeconds(20)));
    }

    // Opening cancels the run and then waits, as opening a pipe that nothing writes to does.
    private sealed class WaitingOpen(
        IDiffFileSystem files,
        ManualResetEventSlim release,
        ManualResetEventSlim closed,
        CancellationTokenSource cancelled) : IDiffFileSystem
    {
        public string? LinkTarget(string path) => files.LinkTarget(path);

        public bool IsDirectory(string path) => files.IsDirectory(path);

        public bool Exists(string path) => files.Exists(path);

        public DiffEntry Look(string path) => files.Look(path);

        public IEnumerable<string> List(string path) => files.List(path);

        public (Stream Content, DateTime ModifiedUtc) Open(string path)
        {
            cancelled.Cancel();
            // Bounded, so that a run that waits for the file fails the test and does not hang it.
            release.Wait(TimeSpan.FromSeconds(20));
            return (new ClosingStream(closed), DiffRun.Written);
        }
    }

    private sealed class ClosingStream(ManualResetEventSlim closed) : MemoryStream
    {
        protected override void Dispose(bool disposing)
        {
            closed.Set();
            base.Dispose(disposing);
        }
    }
}
