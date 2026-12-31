using System.Text;

namespace Snip.Diff;

[TestClass]
public sealed class DiffOperandTests
{
    [TestMethod]
    public void MissingOperands_AreBothReported() =>
        Assert.AreEqual(
            (2, string.Empty, "diff: nofile: No such file or directory\ndiff: 'no file': No such file or directory\n"),
            new DiffRun().Run("nofile", "no file"));

    [TestMethod]
    public void OneMissingNameGivenTwice_IsReportedOnce() =>
        Assert.AreEqual((2, string.Empty, "diff: nofile: No such file or directory\n"), new DiffRun().Run("nofile", "nofile"));

    [TestMethod]
    [DataRow(typeof(UnauthorizedAccessException), "Permission denied")]
    [DataRow(typeof(PathTooLongException), "File name too long")]
    [DataRow(typeof(IOException), "Input/output error")]
    [DataRow(typeof(ArgumentException), "No such file or directory")]
    [DataRow(typeof(DirectoryNotFoundException), "No such file or directory")]
    public void UnreadableOperand_SaysWhy(Type failure, string reason)
    {
        DiffRun run = new DiffRun().With("a", "1\n");
        run.Failures["locked"] = (Exception)Activator.CreateInstance(failure)!;

        Assert.AreEqual((2, string.Empty, $"diff: locked: {reason}\n"), run.Run("a", "locked"));
    }

    [TestMethod]
    public void OneUnreadableFileNamedTwice_IsNotReadAndIsTheSame()
    {
        DiffRun run = new();
        run.Failures["locked"] = new UnauthorizedAccessException();

        Assert.AreEqual((0, string.Empty, string.Empty), run.Run("locked", "locked"));
    }

    [TestMethod]
    public void AMissingFileBesideADirectory_IsReportedByItsOwnName()
    {
        DiffRun run = new();
        run.Directories.Add("d");

        Assert.AreEqual((2, string.Empty, "diff: nofile: No such file or directory\n"), run.Run("d", "nofile"));
    }

    [TestMethod]
    [DataRow("a")]
    [DataRow("-")]
    [DataRow("d")]
    public void OneNameGivenTwice_IsTheSame(string name)
    {
        DiffRun run = new DiffRun().With("a", "1\n");
        run.Directories.Add("d");

        Assert.AreEqual((0, string.Empty, string.Empty), run.Run(name, name));
    }

    [TestMethod]
    [DataRow("-", "a", "1c1\n< 2\n---\n> 1\n")]
    [DataRow("a", "-", "1c1\n< 1\n---\n> 2\n")]
    public void Dash_IsStandardInput(string old, string @new, string expected) =>
        Assert.AreEqual(expected, new DiffRun().With("a", "1\n").RunWithInput("2\n", old, @new).Output);

    [TestMethod]
    public void Dash_ReadsTheHostsBytesAsTheyAre()
    {
        DiffRun run = new DiffRun().With("a", "\uFFFD\n");
        using StreamReader input = new(new MemoryStream([0xFF, (byte)'\n']), Encoding.UTF8);

        Assert.AreEqual(1, run.RunOn(input, CancellationToken.None, "-", "a").ExitCode);
    }

    [TestMethod]
    [DataRow("d", "a", "d/a", "a")]
    [DataRow("a", "d", "a", "d/a")]
    [DataRow("d/", "x/a", "d/a", "x/a")]
    public void DirectoryBesideAFile_MeansTheFileOfThatNameInIt(string old, string @new, string oldName, string newName)
    {
        DiffRun run = new DiffRun().With("a", "1\n").With("x/a", "1\n").With("d/a", "2\n");
        run.Directories.Add("d");
        run.Directories.Add("d/");

        string output = run.Run("-u", old, @new).Output;

        StringAssert.StartsWith(output, $"--- {oldName}\t");
        StringAssert.Contains(output, $"+++ {newName}\t");
    }

    [TestMethod]
    public void DirectoryBesideAFile_OnWindows_TakesEitherSeparator()
    {
        DiffRun run = new DiffRun { Windows = true }.With(@"x\a", "1\n").With("d/a", "1\n");
        run.Directories.Add(@"d\");

        Assert.AreEqual(0, run.Run(@"d\", @"x\a").ExitCode);
    }

    [TestMethod]
    public void DirectoryBesideAFileItDoesNotHold_IsReported()
    {
        DiffRun run = new DiffRun().With("e", "1\n");
        run.Directories.Add("d");

        Assert.AreEqual((2, string.Empty, "diff: d/e: No such file or directory\n"), run.Run("d", "e"));
    }

    [TestMethod]
    public void DirectoryBesideStandardInput_IsRefused()
    {
        DiffRun run = new();
        run.Directories.Add("d");

        Assert.AreEqual((2, string.Empty, "diff: cannot compare '-' to a directory\n"), run.Run("-", "d"));
    }

    [TestMethod]
    public void TwoDirectories_AreNotYetPorted()
    {
        DiffRun run = new();
        run.Directories.Add("d");
        run.Directories.Add("e");

        Assert.AreEqual((2, string.Empty, "snip diff: comparing two directories is not yet ported from GNU diff.\n"), run.Run("d", "e"));
    }

    [TestMethod]
    [DataRow("/dev/null", "--- /dev/null\t2026-01-02 03:04:05.000000000 +0000")]
    [DataRow("NUL", "--- NUL\t2026-01-02 03:04:05.000000000 +0000")]
    public void NullDevice_OnWindows_IsEmptyAndDatedNow(string name, string expected)
    {
        DiffRun run = new DiffRun { Windows = true }.With("a", "1\n");

        Assert.AreEqual(expected, run.Run("-u", name, "a").Output.Split('\n')[0]);
    }

    [TestMethod]
    public void BinaryFiles_OnlyWhetherTheyDifferIsSaid() =>
        Assert.AreEqual(
            (1, "Binary files a and 'b c' differ\n", string.Empty),
            new DiffRun().With("a", "x\0y\n").With("b c", "plain\n").Run("-u", "a", "b c"));

    [TestMethod]
    [DataRow(0)]
    [DataRow(10_000)]
    [DataRow(200_000)]
    public void BinaryFilesWithTheSameBytes_AreTheSame(int length)
    {
        string content = "\0" + new string('x', length);

        Assert.AreEqual((0, string.Empty, string.Empty), new DiffRun().With("a", content).With("b", content).Run("a", "b"));
    }

    [TestMethod]
    [DataRow(5_000, 5_001)]
    [DataRow(200_000, 200_001)]
    [DataRow(200_000, 70_000)]
    public void BinaryFilesThatDifferFarIn_Differ(int first, int second) =>
        Assert.AreEqual(1, new DiffRun().With("a", "\0" + new string('x', first)).With("b", "\0" + new string('x', second)).Run("a", "b").ExitCode);

    // The pinned builds look at 4096 bytes on Linux and 65536 on Windows.
    [TestMethod]
    [DataRow(false, 4095, "Binary")]
    [DataRow(false, 4096, "1c1")]
    [DataRow(true, 65535, "Binary")]
    [DataRow(true, 65536, "1c1")]
    public void ANulPastTheFirstBlock_LeavesAFileText(bool windows, int before, string expected) =>
        StringAssert.StartsWith(
            new DiffRun { Windows = windows }.With("a", new string('x', before) + "\0\n").With("b", "y\n").Run("a", "b").Output,
            expected);

    [TestMethod]
    [DataRow(10, 100)]
    [DataRow(100_000, 1)]
    public void TextPastTheLimits_EndsWithTwo(int bytes, int lines)
    {
        DiffRun run = new DiffRun { Limits = (bytes, lines) }.With("a", string.Concat(Enumerable.Repeat("x\n", 10_000))).With("b", "y\n");

        Assert.AreEqual((2, string.Empty, "diff: memory exhausted\n"), run.Run("a", "b"));
    }

    [TestMethod]
    public void RunningOutOfMemory_EndsWithTwo()
    {
        DiffRun run = new DiffRun().With("a", "1\n");
        run.Failures["b"] = new OutOfMemoryException();

        Assert.AreEqual((2, string.Empty, "diff: memory exhausted\n"), run.Run("a", "b"));
    }

    [TestMethod]
    public void AFailingRead_EndsWithTwo()
    {
        DiffRun run = new DiffRun().With("a", "1\n");
        DiffCommand command = new(new FailingReads(run)) { ReadVariable = _ => null };
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = command.Run(new Command.Abstractions.SnipInvocation(["a", "b"], TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("diff: a: Input/output error\n", error.ToString());
    }

    [TestMethod]
    public void ACancelledRun_Stops() =>
        Assert.ThrowsExactly<OperationCanceledException>(
            () => new DiffRun().With("a", "1\n").With("b", "2\n").RunOn(TextReader.Null, new CancellationToken(canceled: true), "a", "b"));

    private sealed class FailingReads(IDiffFileSystem files) : IDiffFileSystem
    {
        public bool IsDirectory(string path) => files.IsDirectory(path);

        public bool Exists(string path) => files.Exists(path);

        public (Stream Content, DateTime ModifiedUtc) Open(string path) => (new Unreadable(), DiffRun.Written);
    }

    private sealed class Unreadable : MemoryStream
    {
        public override int Read(Span<byte> buffer) => throw new IOException();

        public override int Read(byte[] buffer, int offset, int count) => throw new IOException();
    }
}
