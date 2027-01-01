namespace Snip.Diff;

[TestClass]
public sealed class DiffIgnorableAndManyFileTests
{
    private static DiffRun Files(string old, string @new) => new DiffRun().With("a", old).With("b", @new);

    [TestMethod]
    [DataRow("-B", "1\n2\n", "1\n\n2\n")]
    [DataRow("-wB", "1\n2\n", "1\n \t\n2\n")]
    [DataRow("-Ix", "1\nx1\n", "1\nx2\n")]
    [DataRow("--ignore-matching-lines=^x\\{1,\\}$", "1\n", "1\nxx\n")]
    public void ChangesOfIgnorableLinesAlone_AreNoDifference(string option, string old, string @new) =>
        Assert.AreEqual((0, "Files a and b are identical\n", string.Empty), Files(old, @new).Run(option, "-s", "a", "b"));

    // An ignorable run within the context of another is shown with it; one further away is not shown.
    [TestMethod]
    public void IgnorableRunsNearOthers_AreShownWithThem()
    {
        DiffRun near = Files("1\n2\n3\n4\n5\n6\n7\n", "1\nX\n3\n4\n\n5\n6\n7\n");
        DiffRun far = Files("1\n2\n3\n4\n5\n6\n7\n", "1\nX\n3\n4\n5\n\n6\n7\n");

        Assert.Contains("\n+\n", near.Run("-B", "-u", "a", "b").Output);
        Assert.EndsWith("@@ -1,5 +1,5 @@\n 1\n-2\n+X\n 3\n 4\n 5\n", far.Run("-B", "-u", "a", "b").Output);
        Assert.AreEqual("2c2\n< 2\n---\n> X\n", far.Run("-B", "a", "b").Output);
        Assert.AreEqual("2c\nX\n.\n", far.Run("-B", "-e", "a", "b").Output);
    }

    [TestMethod]
    public void BriefComparison_LooksAtWhatIsIgnorable() =>
        Assert.AreEqual((0, string.Empty, string.Empty), Files("1\n", "1\n\n").Run("-B", "-q", "a", "b"));

    [TestMethod]
    [DataRow("\\(", "diff: '\\(': Unmatched ( or \\(\n")]
    [DataRow("[", "diff: '[': Invalid regular expression\n")]
    public void RefusedExpressions_AreWordedAsDiffDoes(string pattern, string expected)
    {
        Assert.AreEqual((2, string.Empty, expected), Files("1\n", "2\n").Run("-I", pattern, "a", "b"));
        Assert.AreEqual((2, string.Empty, expected), Files("1\n", "2\n").Run("-F", pattern, "a", "b"));
    }

    // A back reference needs an engine that backtracks, and this one would take longer than anyone would wait.
    [TestMethod]
    public void AnExpressionThatTakesTooLong_EndsTheRun() =>
        Assert.AreEqual(
            (2, string.Empty, "diff: regular expression takes too long\n"),
            Files(new string('a', 5000) + "!\n", "b\n").Run("-I", "^\\(a*\\)*\\1\\(a*\\)*\\2$", "a", "b"));

    [TestMethod]
    public void FromFile_ComparesItWithEveryOperand()
    {
        DiffRun run = new DiffRun().With("one", "1\n").With("a", "2\n").With("b", "1\n");

        Assert.AreEqual((1, "1c1\n< 1\n---\n> 2\nFiles one and b are identical\n", string.Empty), run.Run("-s", "--from-file=one", "a", "b"));
        Assert.AreEqual((1, "1c1\n< 2\n---\n> 1\n", string.Empty), run.Run("--to-file", "one", "a", "b"));
        Assert.AreEqual((0, string.Empty, string.Empty), run.Run("--from-file=one"));
        Assert.AreEqual((1, "1c1\n< 2\n---\n> 1\n", string.Empty), run.Run("--to-file=one", "a"));
    }

    // Each comparison complains for itself, and a directory named as the one file serves them all.
    [TestMethod]
    public void FromFile_ThatIsADirectory_IsComparedWithEveryOperand()
    {
        DiffRun run = new DiffRun().Folder("d").With("d/a", "1\n").With("d/b", "1\n").With("a", "2\n").With("b", "2\n");

        Assert.AreEqual("1c1\n< 1\n---\n> 2\n1c1\n< 1\n---\n> 2\n", run.Run("--from-file=d", "a", "b").Output);
        Assert.AreEqual(
            "diff: no: No such file or directory\ndiff: no: No such file or directory\n",
            run.Run("--from-file=no", "a", "b").Error);
    }

    [TestMethod]
    [DataRow("diff: --from-file and --to-file both specified\n", "--from-file=a", "--to-file=b")]
    [DataRow("diff: conflicting --from-file option value 'b'\ndiff: Try 'diff --help' for more information.\n", "--from-file=a", "--from-file=b")]
    [DataRow("diff: conflicting --to-file option value 'b'\ndiff: Try 'diff --help' for more information.\n", "--to-file=a", "--to-file=b")]
    [DataRow("diff: conflicting -S option value 'b'\ndiff: Try 'diff --help' for more information.\n", "-Sa", "-Sb")]
    public void ConflictingFileOptions_AreRefused(string expected, params string[] options) =>
        Assert.AreEqual((2, string.Empty, expected), Files("1\n", "2\n").Run(options));

    private static DiffRun Folders() => new DiffRun().Folder("o", "n", "o/Sub", "n/sub")
        .With("o/Sub/f", "1\n").With("n/sub/f", "2\n")
        .With("o/A", "1\n").With("o/a", "1\n").With("n/a", "1\n")
        .With("o/B", "1\n").With("n/b", "1\n")
        .With("o/_", "1\n").With("n/_", "1\n");

    [TestMethod]
    public void IgnoredFileNameCase_PairsAndOrdersNamesInSmallLetters()
    {
        const string Expected = "Only in o: A\nFiles o/B and n/b are identical\nFiles o/Sub/f and n/sub/f differ\n";

        (int code, string output, string _) = Folders().Run("-rqs", "--ignore-file-name-case", "o", "n");

        Assert.AreEqual(1, code);
        Assert.AreEqual("Files o/_ and n/_ are identical\nFiles o/a and n/a are identical\n" + Expected, output);
    }

    [TestMethod]
    public void NoIgnoreFileNameCase_TakesBackIgnoreFileNameCase()
    {
        DiffRun run = new DiffRun().Folder("o", "n").With("o/A", "1\n").With("n/a", "1\n");

        Assert.AreEqual((0, string.Empty, string.Empty), run.Run("--ignore-file-name-case", "o", "n"));
        Assert.AreEqual(
            (1, "Only in o: A\nOnly in n: a\n", string.Empty),
            run.Run("--ignore-file-name-case", "--no-ignore-file-name-case", "o", "n"));
    }

    [TestMethod]
    public void StartingFile_LeavesOutTheNamesBeforeItAtTheTopOnly()
    {
        DiffRun run = new DiffRun().Folder("o", "n", "o/z", "n/z").With("o/a", "1\n").With("o/c", "1\n").With("o/z/a", "1\n").With("n/z/b", "1\n")
            .With("n/0", "1\n");

        Assert.AreEqual("Only in o: c\nOnly in o/z: a\nOnly in n/z: b\n", run.Run("-r", "-S", "b", "o", "n").Output);
        Assert.AreEqual("Only in o: c\nCommon subdirectories: o/z and n/z\n", run.Run("--starting-file=C", "--ignore-file-name-case", "o", "n").Output);
    }

    [TestMethod]
    public void IgnoredFileNameCase_ExcludesInAnyCase() =>
        Assert.AreEqual(
            "Only in o: c\n",
            new DiffRun().Folder("o", "n").With("o/Skip", "1\n").With("o/c", "1\n").Run("--ignore-file-name-case", "-x", "sKIP", "o", "n").Output);

    [TestMethod]
    public void IgnoredFileNameCase_FindsTheFileBesideADirectory()
    {
        DiffRun run = new DiffRun().Folder("d").With("d/abc", "1\n").With("ABC", "2\n");

        Assert.AreEqual((1, "1c1\n< 2\n---\n> 1\n", string.Empty), run.Run("--ignore-file-name-case", "ABC", "d"));
        run.ListFailures["d"] = new UnauthorizedAccessException();
        Assert.AreEqual("diff: d/ABC: No such file or directory\n", run.Run("--ignore-file-name-case", "ABC", "d").Error);
    }
}
