namespace Snip.Diff;

// Each expected output was written by the pinned GNU diff 3.12 for the same lines. With -W 20 the left column is 5 wide, the
// mark is at column 6 and the right column starts at column 8.
[TestClass]
public sealed class DiffSideBySideTests
{
    private static (int ExitCode, string Output, string Error) Compare(string old, string @new, params string[] options) =>
        new DiffRun().With("a", old).With("b", @new).Run(["-y", "-W", "20", .. options, "a", "b"]);

    [TestMethod]
    [DataRow("a\nb\nc\n", "a\nB\nc\nd\n", "a\ta\nb     |\tB\nc\tc\n      >\td\n")]
    [DataRow("a\nb\n", "a\n", "a\ta\nb     <\n")]
    [DataRow("a\nb\nc\n", "x\n", "a     |\tx\nb     <\nc     <\n")]
    [DataRow("x\n", "a\nb\n", "x     |\ta\n      >\tb\n")]
    [DataRow("\nb\n", "\nc\n", "\nb     |\tc\n")]
    [DataRow("abcdefgh\n", "\n", "abcde |\n")]
    public void Lines_AreWrittenSideBySide(string old, string @new, string expected) =>
        Assert.AreEqual((1, expected, string.Empty), Compare(old, @new));

    [TestMethod]
    public void FilesThatAreTheSame_AreWrittenToo() =>
        Assert.AreEqual((0, "a\ta\nFiles a and b are identical\n", string.Empty), Compare("a\n", "a\n", "-s"));

    [TestMethod]
    [DataRow("--suppress-common-lines", 1, "b     |\tc\n")]
    [DataRow("--left-column", 1, "a     (\nb     |\tc\n")]
    public void CommonLines_CanBeLeftOutOrWrittenOnce(string option, int exitCode, string expected) =>
        Assert.AreEqual((exitCode, expected, string.Empty), Compare("a\nb\n", "a\nc\n", option));

    [TestMethod]
    [DataRow("a\n\nb\n", "a\nb\n\n\n", "", "a\ta\n\tb\nb\n      )\n")]
    [DataRow("a\nb\n\n\n", "a\nb\n", "", "a\ta\nb\tb\n      (\n      (\n")]
    [DataRow("a\nb\n", "a\nb\n\n\n", "--left-column", "a     (\nb     (\n")]
    [DataRow("a\nb\n", "a\nb\n\n\n", "--suppress-common-lines", "")]
    public void IgnoredChanges_AreWrittenAmongTheCommonLines(string old, string @new, string option, string expected) =>
        Assert.AreEqual((0, expected, string.Empty), Compare(old, @new, option.Length > 0 ? ["-B", option] : ["-B"]));

    [TestMethod]
    [DataRow("s\nnonl", "s\nother\n", "s\ts\nnonl  \\\tother\n")]
    [DataRow("s\nother\n", "s\nnonl", "s\ts\nother /\tnonl\n")]
    [DataRow("x\none", "x\ntwo", "x\tx\none   |\ttwo")]
    [DataRow("a\nsame", "a\n", "a\ta\nsame  <")]
    public void ALineWithoutANewline_IsShownByTheMark(string old, string @new, string expected) =>
        Assert.AreEqual((1, expected, string.Empty), Compare(old, @new));

    // The left column is 16 wide here, the mark at column 19 and the right column at 24.
    [TestMethod]
    [DataRow("\tb\tcd\n", "\tb\t   <\n")]
    [DataRow("0123456789abcdefXYZ\n", "0123456789abcdef   <\n")]
    [DataRow("abcdefghij\rkl\n", "abcdefghij\rkl\t\t   <\n")]
    [DataRow("\b\bab\bc\n", "ab\bc\t\t   <\n")]
    [DataRow("0123456789abcdefgh\b\b\bZZ\n", "0123456789abcdef\bZ   <\n")]
    [DataRow("0123456789abc\t\bZZ\n", "0123456789abc  Z   <\n")]
    [DataRow("0123456789abcdef\f\vg\u0001\n", "0123456789abcdef\f\v   <\n")]
    [DataRow("d\t\f\n", "d\t\f\t   <\n")]
    public void ALine_IsCutToItsColumn(string line, string expected) => Assert.AreEqual(
        (1, expected, string.Empty),
        new DiffRun().With("a", line).With("b", string.Empty).Run("-y", "-W", "40", "a", "b"));

    // With -t the left column is 18 wide, the mark at column 19 and the right column at 22.
    [TestMethod]
    [DataRow("\tb\n", "        b          <\n")]
    [DataRow("0123456789abcdefg\tZ\n", "0123456789abcdefg  <\n")]
    [DataRow("0123456789abcdefghi\t\b\b\b\b\b\b\bZ\n", "0123456789abcdefgh\bZ <\n")]
    public void WithExpandedTabs_ATabIsCutAtTheWidth(string line, string expected) => Assert.AreEqual(
        (1, expected, string.Empty),
        new DiffRun().With("a", line).With("b", string.Empty).Run("-y", "-t", "-W", "40", "a", "b"));

    [TestMethod]
    public void TheRightColumnsCarriageReturn_GoesBackToThatColumn() =>
        Assert.AreEqual((1, "      >\ta\r\tb\n", string.Empty), Compare(string.Empty, "a\rb\n"));

    [TestMethod]
    public void AByteThatIsNotUtf8_TakesAColumn()
    {
        DiffRun run = new DiffRun().With("b", string.Empty);
        run.Files["a"] = [(byte)'a', (byte)'b', (byte)'c', (byte)'d', 0xFF, (byte)'e', (byte)'\n'];
        run.Variables["LC_ALL"] = "C.UTF-8";

        Assert.AreEqual("abcd\ufffd <\n", run.Run("-y", "-W", "20", "a", "b").Output);
    }

    [TestMethod]
    [DataRow("1", "|\n")]
    [DataRow("3", " | \n")]
    public void ANarrowWidth_LeavesOnlyTheMarks(string width, string expected) => Assert.AreEqual(
        expected,
        new DiffRun().With("a", "x\n").With("b", "y\n").Run("-y", "-W", width, "a", "b").Output.Replace("\t", " ", StringComparison.Ordinal)
            .Replace("  |", " |", StringComparison.Ordinal));

    [TestMethod]
    public void TheDefaultWidth_Is130() => Assert.AreEqual(
        "x\t\t\t\t\t\t\t      |\ty\n",
        new DiffRun().With("a", "x\n").With("b", "y\n").Run("--side-by-side", "a", "b").Output);

    [TestMethod]
    public void TheWidestWidth_IsWritten()
    {
        (int exitCode, string output, _) = new DiffRun().With("a", "x\n").With("b", "y\n").Run("-y", "-t", "-W", "1000000", "a", "b");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(500_002, output.IndexOf('y', StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("1000001")]
    [DataRow("99999999999999999999")]
    public void AWiderOne_IsRefused(string width) => Assert.AreEqual(
        (2, string.Empty, "snip diff: a width over 1000000 is not written side by side.\n"),
        new DiffRun().Run("-y", "-W", width, "a", "b"));

    [TestMethod]
    [DataRow("0")]
    [DataRow("-1")]
    [DataRow("x")]
    [DataRow("")]
    public void AWidthThatIsNoPositiveNumber_IsRefused(string width) => Assert.AreEqual(
        (2, string.Empty, $"diff: invalid width '{width}'\ndiff: Try 'diff --help' for more information.\n"),
        new DiffRun().Run("-W", width, "a", "b"));

    [TestMethod]
    public void TwoWidths_AreRefused() => Assert.AreEqual(
        (2, string.Empty, "diff: conflicting width options\n"), new DiffRun().Run("-W", "4", "-W", "5", "a", "b"));

    [TestMethod]
    public void TheSameWidthTwice_IsTaken() => Assert.AreEqual(
        "x\tx\n", new DiffRun().With("a", "x\n").With("b", "x\n").Run("-y", "-W", "20", "--width= +20", "a", "b").Output);

    [TestMethod]
    public void InADirectory_FilesThatAreTheSameAreHeadedAndWritten()
    {
        DiffRun run = new DiffRun().Folder("a", "b").With("a/f", "1\n").With("b/f", "1\n");

        Assert.AreEqual((0, "diff -y -W 20 a/f b/f\n1\t1\n", string.Empty), run.Run("-y", "-W", "20", "a", "b"));
        Assert.AreEqual((0, string.Empty, string.Empty), run.Run("-y", "--suppress-common-lines", "a", "b"));
        Assert.AreEqual((0, string.Empty, string.Empty), run.Run("-y", "-q", "-i", "a", "b"));
    }

    // Tab stops further apart than any line is long: -E still tells a tab's columns from fewer spaces.
    [TestMethod]
    [DataRow("\tx\n", "                                                                                                    x\n", 0)]
    [DataRow("\tx\n", "        x\n", 1)]
    [DataRow("a\t\n", "a\n", 1)]
    [DataRow("\0\t\n", "\0 100 \n", 1)]
    public void WideTabStops_AreComparedByTheColumnsTheyTake(string old, string @new, int exitCode) => Assert.AreEqual(
        exitCode, new DiffRun().With("a", old).With("b", @new).Run("-a", "-E", "--tabsize=100", "a", "b").ExitCode);

    [TestMethod]
    [DataRow("-E")]
    [DataRow("-Ew")]
    [DataRow("-Eb")]
    public void AHugeTabSize_TakesNoMemoryToCompare(string options) => Assert.AreEqual(
        0, new DiffRun().With("a", "\t\t\tx\n").With("b", "\t\t\tx\n").Run(options, "--tabsize=2147483647", "a", "b").ExitCode);
}
