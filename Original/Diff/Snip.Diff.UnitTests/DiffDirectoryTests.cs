using Snip.Command.Abstractions;
using Snip.Walk;

namespace Snip.Diff;

[TestClass]
public sealed class DiffDirectoryTests
{
    // a and b hold one file the same, one that differs, one only on each side, and a directory with a difference.
    private static DiffRun Tree() => new DiffRun()
        .With("a/same", "1\n").With("b/same", "1\n")
        .With("a/x", "1\n").With("b/x", "2\n")
        .With("a/only", "1\n").With("b/extra", "2\n")
        .With("a/sub/f", "3\n").With("b/sub/f", "4\n")
        .Folder("a", "b", "a/sub", "b/sub");

    [TestMethod]
    public void WithoutRecursion_NamesCommonDirectories()
    {
        (int exitCode, string output, string error) = Tree().Run("a", "b");

        Assert.AreEqual((1, string.Empty), (exitCode, error));
        Assert.AreEqual(
            "Only in b: extra\nOnly in a: only\nCommon subdirectories: a/sub and b/sub\ndiff a/x b/x\n1c1\n< 1\n---\n> 2\n",
            output);
    }

    [TestMethod]
    public void Recursive_HeadsEachDifferenceWithTheOptions()
    {
        (int exitCode, string output, _) = Tree().Folder("a/").Run("-r", "a/", "b");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(
            "Only in b: extra\nOnly in a/: only\ndiff -r a/sub/f b/sub/f\n1c1\n< 3\n---\n> 4\ndiff -r a/x b/x\n1c1\n< 1\n---\n> 2\n",
            output);
    }

    [TestMethod]
    public void BriefAndIdentical_SayEachPair()
    {
        (int exitCode, string output, _) = Tree().Run("-rqs", "a", "b");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(
            "Only in b: extra\nOnly in a: only\nFiles a/same and b/same are identical\nFiles a/sub/f and b/sub/f differ\n"
            + "Files a/x and b/x differ\n",
            output);
    }

    [TestMethod]
    public void OnlyCommonDirectories_EndWithZero() =>
        Assert.AreEqual(
            (0, "Common subdirectories: a/s and b/s\n", string.Empty),
            new DiffRun().Folder("a", "b", "a/s", "b/s").Run("a", "b"));

    [TestMethod]
    public void NewFile_ComparesWhatIsMissingAsEmpty()
    {
        DiffRun run = new DiffRun().With("a/o", "1\n").With("b/d/n", "2\n").Folder("a", "b", "b/d");

        (int exitCode, string output, _) = run.Run("-rN", "a", "b");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("diff -rN a/d/n b/d/n\n0a1\n> 2\ndiff -rN a/o b/o\n1d0\n< 1\n", output);
    }

    [TestMethod]
    public void NewFileInUnifiedFormat_DatesWhatIsMissingAtTheEpoch()
    {
        DiffRun run = new DiffRun().With("a/o", "1\n").Folder("a", "b");

        (_, string output, _) = run.Run("-uN", "a", "b");

        StringAssert.Contains(output, "+++ b/o\t1970-01-01 00:00:00.000000000 +0000\n", StringComparison.Ordinal);
    }

    [TestMethod]
    public void UnidirectionalNewFile_TakesOnlyTheFirstSideAsEmpty()
    {
        DiffRun run = new DiffRun().With("a/o", "1\n").With("b/n", "2\n").Folder("a", "b");

        Assert.AreEqual(
            (1, "Files a/n and b/n differ\nOnly in a: o\n", string.Empty),
            run.Run("-q", "--unidirectional-new-file", "a", "b"));
        Assert.AreEqual((1, "Files a/n and b/n differ\nOnly in a: o\n", string.Empty), run.Run("-qP", "a", "b"));
    }

    [TestMethod]
    public void ExcludedNames_AreNotCompared()
    {
        DiffRun run = Tree().With("list", "on*\n\nex?ra\n");

        Assert.AreEqual(
            (1, "Files a/x and b/x differ\n", string.Empty),
            run.Run("-rq", "-x", "sub", "--exclude=nothing", "-X", "list", "a", "b"));
    }

    [TestMethod]
    public void ExcludeFileFromStandardInput_IsRead() =>
        Assert.AreEqual((0, string.Empty, string.Empty), Tree().RunWithInput("*\n", "-r", "-X", "-", "a", "b"));

    [TestMethod]
    [DataRow("none", "diff: none: No such file or directory\n")]
    [DataRow("a", "diff: a: Is a directory\n")]
    public void AnExcludeFileThatCannotBeRead_ComparesNothing(string file, string expected) =>
        Assert.AreEqual((2, string.Empty, expected), Tree().Run("-r", "--exclude-from", file, "a", "b"));

    [TestMethod]
    public void AnExcludeFileTooLarge_ComparesNothing() =>
        Assert.AreEqual(
            (2, string.Empty, "diff: memory exhausted\n"),
            new DiffRun { Limits = (1, 10) }.With("list", new string('x', 70_000)).Folder("a", "b").Run("-X", "list", "a", "b"));

    [TestMethod]
    public void Labels_StandForNamesInLinesAndHeaders()
    {
        DiffRun run = new DiffRun().With("a/x", "1\n").With("b/x", "2\n").Folder("a", "b");

        Assert.AreEqual((1, "Files p q and r differ\n", string.Empty), run.Run("-q", "--label=p q", "-L", "r", "a", "b"));
        Assert.AreEqual(
            (1, "diff -u --label 'p q' --label r \"p q\" r\n--- p q\n+++ r\n@@ -1 +1 @@\n-1\n+2\n", string.Empty),
            run.Run("-u", "--label", "p q", "--label", "r", "a", "b"));
    }

    [TestMethod]
    public void OneLabel_NamesTheFirstSideAlone()
    {
        DiffRun run = new DiffRun().With("a/x", "1\n").With("b/x", "2\n").Folder("a", "b");

        (_, string output, _) = run.Run("--label", "p", "a", "b");

        StringAssert.StartsWith(output, "diff --label p p b/x\n", StringComparison.Ordinal);
    }

    [TestMethod]
    public void AThirdLabel_IsRefused() =>
        Assert.AreEqual(
            (2, string.Empty, "diff: too many file label options\n"),
            new DiffRun().Run("-L1", "-L2", "-L3", "a", "b"));

    [TestMethod]
    public void DifferentKinds_AreSaid()
    {
        DiffRun run = new DiffRun().With("a/e", string.Empty).With("b/f", "1\n").With("a/f/g", "1\n").With("b/e/g", "1\n")
            .Folder("a", "b", "a/f", "b/e");

        Assert.AreEqual(
            (1, "File a/e is a regular empty file while file b/e is a directory\n"
                + "File a/f is a directory while file b/f is a regular file\n", string.Empty),
            run.Run("-r", "a", "b"));
    }

    [TestMethod]
    [DataRow(2, "fifo")]
    [DataRow(3, "socket")]
    [DataRow(4, "character special file")]
    [DataRow(5, "block special file")]
    public void SpecialFiles_AreNamedAndNeverOpened(int number, string words)
    {
        DiffEntryKind kind = (DiffEntryKind)number;
        DiffRun run = new DiffRun().Folder("a", "b");
        run.Entries["a/p"] = new DiffEntry(kind, new FileIdentity(2, 1), 0);
        run.Entries["b/p"] = new DiffEntry(kind, new FileIdentity(2, 2), 0);
        run.Failures["a/p"] = new InvalidOperationException("opened");

        Assert.AreEqual((1, $"File a/p is a {words} while file b/p is a {words}\n", string.Empty), run.Run("-q", "a", "b"));
    }

    [TestMethod]
    [DataRow(0x1000, 2)]
    [DataRow(0x2000, 4)]
    [DataRow(0x4000, 0)]
    [DataRow(0x6000, 5)]
    [DataRow(0x8000, 1)]
    [DataRow(0xC000, 3)]
    public void AUnixMode_GivesItsKind(int mode, int kind) => Assert.AreEqual((DiffEntryKind)kind, DiffEntry.KindOfMode(mode | 0x1A4));

    [TestMethod]
    public void ALoopOnBothSides_IsReportedAndTheRestIsCompared()
    {
        DiffRun run = new DiffRun().With("a/z", "1\n").With("b/z", "2\n").Folder("a", "b", "a/l", "b/l");
        run.Entries["a/l"] = run.Look("a");
        run.Entries["b/l"] = run.Look("b");

        Assert.AreEqual(
            (2, "Files a/z and b/z differ\n", "diff: a/l: recursive directory loop\n"),
            run.Run("-rq", "a", "b"));
    }

    [TestMethod]
    public void ALoopBesideAnAbsentSide_IsReported()
    {
        DiffRun run = new DiffRun().Folder("a", "b", "a/l");
        run.Entries["a/l"] = run.Look("a");

        Assert.AreEqual((2, string.Empty, "diff: a/l: recursive directory loop\n"), run.Run("-rN", "a", "b"));
    }

    [TestMethod]
    public void ALoopOnOneSide_IsFollowedAsFarAsTheOtherGoes()
    {
        DiffRun run = new DiffRun().Folder("a", "b", "a/l", "b/l", "a/l/l");
        run.Entries["a/l"] = run.Look("a");

        Assert.AreEqual((1, "Only in a/l: l\n", string.Empty), run.Run("-r", "a", "b"));
    }

    [TestMethod]
    public void EntriesThatCannotBeLookedAt_AreEachReportedAndPassedOver()
    {
        DiffRun run = new DiffRun().With("a/z", "1\n").With("b/z", "1\n").Folder("a", "b");
        run.Failures["a/p"] = new FileNotFoundException();
        run.Failures["b/p"] = new UnauthorizedAccessException();

        Assert.AreEqual(
            (2, string.Empty, "diff: a/p: No such file or directory\ndiff: b/p: Permission denied\n"),
            run.Run("-r", "a", "b"));
    }

    [TestMethod]
    public void ADirectoryThatCannotBeListed_IsReportedAndPassedOver()
    {
        DiffRun run = new DiffRun().With("a/z", "1\n").With("b/z", "2\n").Folder("a", "b", "a/s", "b/s");
        run.ListFailures["b/s"] = new UnauthorizedAccessException();
        run.Folder("a/t", "b/t").ListFailures["a/t"] = new UnauthorizedAccessException();

        Assert.AreEqual(
            (2, "Files a/z and b/z differ\n", "diff: b/s: Permission denied\ndiff: a/t: Permission denied\n"),
            run.Run("-rq", "a", "b"));
    }

    [TestMethod]
    public void AVeryDeepTree_IsWalkedWithoutTheCallStack()
    {
        DiffRun run = new DiffRun();
        string old = "a";
        string @new = "b";
        for (int depth = 0; depth < 3000; depth++)
        {
            run.Folder(old, @new);
            run.Entries[old] = new DiffEntry(DiffEntryKind.Directory, new FileIdentity(1, (ulong)depth), 0);
            run.Entries[@new] = new DiffEntry(DiffEntryKind.Directory, new FileIdentity(2, (ulong)depth), 0);
            old += "/d";
            @new += "/d";
        }

        Assert.AreEqual((0, string.Empty, string.Empty), run.Run("-r", "a", "b"));
    }

    [TestMethod]
    public void TheSameDirectoryTwice_SaysNothing() =>
        Assert.AreEqual((0, string.Empty, string.Empty), Tree().Run("-rs", "a", "a"));

    [TestMethod]
    public void TheSameFileTwice_IsIdenticalWhenAsked() =>
        Assert.AreEqual((0, "Files a/x and a/x are identical\n", string.Empty), Tree().Run("-s", "a/x", "a/x"));

    [TestMethod]
    public void NewFileBesideAMissingOperand_ComparesItAsEmpty()
    {
        DiffRun run = new DiffRun().With("a", "1\n").With("d/x", "1\n").Folder("d");

        Assert.AreEqual((1, "1d0\n< 1\n", string.Empty), run.Run("-N", "a", "none"));
        Assert.AreEqual((1, "0a1\n> 1\n", string.Empty), run.Run("-N", "none", "a"));
        Assert.AreEqual((1, "0a1\n> 1\n", string.Empty), run.Run("-P", "none", "a"));
        Assert.AreEqual((2, string.Empty, "diff: none: No such file or directory\n"), run.Run("-P", "a", "none"));
        Assert.AreEqual(
            (2, string.Empty, "diff: none: No such file or directory\ndiff: gone: No such file or directory\n"),
            run.Run("-N", "none", "gone"));
        Assert.AreEqual((1, "Files d/x and none/x differ\n", string.Empty), run.Run("-qN", "d", "none"));
        Assert.AreEqual((2, string.Empty, "diff: d: Is a directory\n"), run.Run("-N", "none", "d"));
        Assert.AreEqual((2, string.Empty, "diff: d: Is a directory\n"), run.Run("-P", "none", "d"));
        Assert.AreEqual((2, string.Empty, "diff: none: No such file or directory\n"), run.Run("none", "d"));
        Assert.AreEqual((2, string.Empty, "diff: none: No such file or directory\n"), run.Run("d", "none"));
        Assert.AreEqual((2, string.Empty, "diff: none: No such file or directory\n"), run.Run("-P", "d", "none"));
    }

    [TestMethod]
    public void NewFileBesideADirectory_ComparesTheFileMissingInItAsEmpty()
    {
        DiffRun run = new DiffRun().With("x", "1\n").Folder("d");

        Assert.AreEqual((1, "0a1\n> 1\n", string.Empty), run.Run("-N", "d", "x"));
        Assert.AreEqual((1, "0a1\n> 1\n", string.Empty), run.Run("-P", "d", "x"));
        Assert.AreEqual((1, "1d0\n< 1\n", string.Empty), run.Run("-N", "x", "d"));
        Assert.AreEqual((2, string.Empty, "diff: d/x: No such file or directory\n"), run.Run("-P", "x", "d"));
    }

    [TestMethod]
    public void ACancelledWalk_Stops() =>
        Assert.ThrowsExactly<OperationCanceledException>(
            () => Tree().RunOn(TextReader.Null, new CancellationToken(canceled: true), "-r", "a", "b"));

    [TestMethod]
    public void TheDisk_IsWalkedAndOnlyRead()
    {
        using TemporaryTree tree = new();
        string old = tree.Folder("old");
        string @new = tree.Folder("new");
        File.WriteAllText(Path.Combine(tree.Folder("old/sub"), "f"), "1\n");
        File.WriteAllText(Path.Combine(tree.Folder("new/sub"), "f"), "2\n");
        File.WriteAllText(Path.Combine(old, ".hidden"), string.Empty);
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = new DiffCommand { ReadVariable = _ => null }.Run(
            new SnipInvocation(["-rq", old, @new], TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual((1, string.Empty), (exitCode, error.ToString()));
        Assert.AreEqual($"Only in {old}: .hidden\nFiles {old}/sub/f and {@new}/sub/f differ\n", output.ToString().Replace("'", string.Empty, StringComparison.Ordinal));
    }

    [TestMethod]
    public void TheDisk_SaysWhatAPathIs()
    {
        using TemporaryTree tree = new();
        string folder = tree.Folder("d");
        string file = Path.Combine(folder, "f");
        File.WriteAllText(file, "12");
        DiskDiffFileSystem disk = new();

        Assert.AreEqual((DiffEntryKind.File, 2L), (disk.Look(file).Kind, disk.Look(file).Length));
        Assert.AreEqual(DiffEntryKind.Directory, disk.Look(folder).Kind);
        Assert.ThrowsExactly<FileNotFoundException>(() => disk.Look(Path.Combine(folder, "none")));
    }

    [TestMethod]
    [DataRow(2, typeof(FileNotFoundException))]
    [DataRow(3, typeof(FileNotFoundException))]
    [DataRow(5, typeof(UnauthorizedAccessException))]
    [DataRow(13, typeof(UnauthorizedAccessException))]
    [DataRow(32, typeof(IOException))]
    public void TheSystemsRefusal_BecomesTheExceptionThatSaysWhich(int number, Type expected) =>
        Assert.IsInstanceOfType(DiskDiffFileSystem.Clearer(new IOException("x", unchecked((int)0x80070000) | number)), expected);

    [TestMethod]
    [DataRow(true, "1970-01-01 00:00:00")]
    [DataRow(false, "2026-03-04 05:06:07")]
    public void AFirstOperandThatIsNotThere_DatesTheSecondAsTheBuildDoes(bool windows, string second)
    {
        (_, string output, _) = new DiffRun { Windows = windows }.With("a", "1\n").Run("-uN", "none", "a");

        StringAssert.Contains(output, $"+++ a\t{second}.000000000 +0000\n", StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow("a'b c", "\"a'b c\"")]
    [DataRow("a'b%", "\"a'b%\"")]
    [DataRow("a'b=c", "'a'\\''b=c'")]
    [DataRow("a'b#", "'a'\\''b#'")]
    [DataRow("a'b}", "'a'\\''b}'")]
    public void AWordWithAnApostrophe_IsQuotedAsTheBuildQuotesIt(string word, string quoted)
    {
        DiffRun run = new DiffRun().With("a/x", "1\n").With("b/x", "2\n").Folder("a", "b");

        (_, string output, _) = run.Run("-x", word, "a", "b");

        StringAssert.StartsWith(output, $"diff -x {quoted} a/x b/x\n", StringComparison.Ordinal);
    }

    [TestMethod]
    public void ExcludeFileInAUtf8Locale_IsReadAsCharacters()
    {
        DiffRun run = new DiffRun().With("list", "?\n").With("a/\u00e9", "1\n").Folder("a", "b");
        run.Variables["LC_ALL"] = "C.UTF-8";

        Assert.AreEqual((0, string.Empty, string.Empty), run.Run("-X", "list", "a", "b"));
    }

    [TestMethod]
    public void ADirectoryThatCannotBeLookedAt_IsReportedAndStillCompared()
    {
        DiffRun run = new DiffRun().Folder("a", "b");
        run.Failures["a"] = new UnauthorizedAccessException();

        Assert.AreEqual((2, string.Empty, "diff: a: Permission denied\n"), run.Run("-r", "a", "b"));
    }

    private sealed class TemporaryTree : IDisposable
    {
        private readonly string root = Directory.CreateTempSubdirectory("snip-diff-").FullName;

        public string Folder(string name) => Directory.CreateDirectory(Path.Combine(root, name)).FullName;

        public void Dispose() => Directory.Delete(root, recursive: true);
    }
}
