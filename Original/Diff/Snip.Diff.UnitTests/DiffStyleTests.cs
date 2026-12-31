namespace Snip.Diff;

[TestClass]
public sealed class DiffStyleTests
{
    private const string Dates = "*** a\tWed Mar  4 05:06:07 2026\n--- b\tWed Mar  4 05:06:07 2026\n";
    private const string Old = "a\nb\nc\nd\ne\nf\ng\nh\ni\nj\nk\nl\n";
    private const string New = "a\nB\nc\nd\ne\nf\ng\nh\ni\nk\nl\nm\n";

    private static DiffRun Files(string old, string @new) => new DiffRun().With("a", old).With("b", @new);

    [TestMethod]
    public void Context_ShowsEachSidesLinesMarked()
    {
        const string Expected = Dates + "***************\n*** 1,3 ****\n  a\n! b\n  c\n--- 1,3 ----\n  a\n! B\n  c\n"
            + "***************\n*** 9,12 ****\n  i\n- j\n  k\n  l\n--- 9,12 ----\n  i\n  k\n  l\n+ m\n";

        Assert.AreEqual((1, Expected, string.Empty), Files(Old, New).Run("-C1", "a", "b"));
    }

    // A side the hunk does not change shows no lines, and an empty side names the line before.
    [TestMethod]
    public void Context_LeavesOutASideItDoesNotChange()
    {
        Assert.AreEqual(Dates + "***************\n*** 0 ****\n--- 1,2 ----\n+ x\n+ y\n", Files(string.Empty, "x\ny\n").Run("-c", "a", "b").Output);
        Assert.AreEqual(Dates + "***************\n*** 1 ****\n- x\n--- 0 ----\n", Files("x\n", string.Empty).Run("-c", "a", "b").Output);
    }

    [TestMethod]
    [DataRow(null, "*** a\tWed Mar  4 05:06:07 2026")]
    [DataRow("POSIX", "*** a\tWed Mar  4 05:06:07 2026")]
    [DataRow("C.UTF-8", "*** a\t2026-03-04 05:06:07.000000000 +0000")]
    public void Context_DatesByTheLocaleOfTimes(string? locale, string expected)
    {
        DiffRun run = Files("1\n", "2\n");
        if (locale is not null)
        {
            run.Variables["LC_TIME"] = locale;
        }

        Assert.AreEqual(expected, run.Run("-c", "a", "b").Output.Split('\n')[0]);
    }

    [TestMethod]
    public void Context_ShowsLabelsForTheNamesAndTimes() =>
        Assert.AreEqual("*** one\n--- two", string.Join('\n', Files("1\n", "2\n").Run("-c", "-Lone", "-Ltwo", "a", "b").Output.Split('\n').Take(2)));

    [TestMethod]
    [DataRow("-2", "@@ -8,5 +8,5 @@")]
    [DataRow("-U4 -2", "@@ -6,9 +6,9 @@")]
    [DataRow("-1 -s -2 -u", "@@ -8,5 +8,5 @@")]
    [DataRow("-1 -2", "@@ -1,20 +1,20 @@")]
    [DataRow("-u12", "@@ -1,20 +1,20 @@")]
    [DataRow("-u -0", "@@ -10 +10 @@")]
    public void DigitsAreALengthOfContext(string options, string expected)
    {
        string old = string.Concat(Enumerable.Range(1, 20).Select(number => $"{number}\n"));
        DiffRun run = Files(old, old.Replace("10\n", "x\n", StringComparison.Ordinal));
        string[] arguments = options.Contains('u', StringComparison.Ordinal) ? options.Split(' ') : [.. options.Split(' '), "-u"];

        string output = run.Run([.. arguments, "a", "b"]).Output;

        Assert.AreEqual(expected, output.Split('\n').First(line => line.StartsWith("@@", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void TheCFunctionOptionAlone_AsksForTheContextFormat()
    {
        const string Code = "f()\n{\n  1\n  2\n  3\n  4\n  5\n}\n";

        string output = Files(Code, Code.Replace('4', 'x')).Run("-p", "a", "b").Output;

        Assert.Contains("*************** f()\n*** 3,8 ****", output);
        Assert.AreEqual("6c6\n<   4\n---\n>   x\n", Files(Code, Code.Replace('4', 'x')).Run("-p", "--normal", "a", "b").Output);
    }

    // The heading is the last match before the hunk, without white space at its ends and cut to 40 bytes; a hunk with no
    // match of its own is headed as the one before it was.
    [TestMethod]
    public void Headings_AreTheLastMatchingLineBeforeEachHunk()
    {
        const string Code = "\t  head 0123456789012345678901234567890123456789\n1\n2\n3\n4\n5\n6\n";

        string output = Files(Code, Code.Replace('2', 'x').Replace("\n6", "\ny", StringComparison.Ordinal)).Run("-U0", "-F", "^.*head", "a", "b").Output;

        Assert.Contains("@@ -3 +3 @@ head 01234567890123456789012345678901234\n", output);
        Assert.Contains("@@ -7 +7 @@ head 01234567890123456789012345678901234\n", output);
    }

    [TestMethod]
    public void Headings_OfAnEmptyLine_AreASpaceAlone()
    {
        string output = Files("\n1\n2\n", "\n1\nx\n").Run("-U0", "-F", "^ *$", "a", "b").Output;

        Assert.Contains("@@ -3 +3 @@ \n", output);
        Assert.Contains("@@ -3 +3 @@\n", Files("0\n1\n2\n", "0\n1\nx\n").Run("-U0", "-F", "z", "a", "b").Output);
    }

    [TestMethod]
    [DataRow("-e", "6a\n..\n.\ns/.//\na\n..\ng\n.\n4d\n2c\n..\n.\ns/.//\n")]
    [DataRow("-f", "c2\n.\n.\nd4\na6\n.\n..\ng\n.\n")]
    [DataRow("-n", "d2 1\na2 1\n.\nd4 1\na6 3\n.\n..\ng\n")]
    public void Scripts_AreWrittenForAnEditor(string option, string expected) =>
        Assert.AreEqual((1, expected, string.Empty), Files("a\nb\nc\nd\ne\nf\n", "a\n.\nc\ne\nf\n.\n..\ng\n").Run(option, "a", "b"));

    [TestMethod]
    public void Scripts_NameRangesOfLines()
    {
        Assert.AreEqual("1,2d\n", Files("1\n2\n", string.Empty).Run("--ed", "a", "b").Output);
        Assert.AreEqual("d1 2\n", Files("1\n2\n", string.Empty).Run("--forward-ed", "a", "b").Output);
        Assert.AreEqual("d1 2\n", Files("1\n2\n", string.Empty).Run("--rcs", "a", "b").Output);
        Assert.AreEqual("a0 2\n1\n2", Files(string.Empty, "1\n2").Run("-n", "a", "b").Output);
    }

    // ed reads whole lines: a missing newline is given, is no difference, and is complained of for each file.
    [TestMethod]
    [DataRow("-e", "1,2c\ny\n.\n")]
    [DataRow("-f", "c1 2\ny\n.\n")]
    public void Scripts_OfIncompleteFiles_ComplainOfEach(string option, string expected) =>
        Assert.AreEqual(
            (2, expected, "diff: a: No newline at end of file\n\ndiff: two: No newline at end of file\n\n"),
            Files("x\nn", "y").Run(option, "-L", "a", "-L", "two", "a", "b"));

    [TestMethod]
    public void Scripts_OfFilesThatDifferInTheNewlineAlone_AreNotCalledIdentical()
    {
        Assert.AreEqual((2, string.Empty, "diff: a: No newline at end of file\n\n"), Files("x", "x\n").Run("-e", "-s", "a", "b"));
        Assert.AreEqual((0, "Files a and b are identical\n", string.Empty), Files("x\n", "x\n").Run("-e", "-s", "a", "b"));
    }

    [TestMethod]
    public void BriefScripts_ReadTheLinesOnWindowsAsItsBuildDoes()
    {
        DiffRun windows = new DiffRun { Windows = true }.With("a", "x").With("b", "x\n");

        Assert.AreEqual(2, windows.Run("-e", "-q", "a", "b").ExitCode);
        Assert.AreEqual((1, "Files a and b differ\n", string.Empty), windows.Run("-e", "-q", "--binary", "a", "b"));
        Assert.AreEqual((1, "Files a and b differ\n", string.Empty), Files("x", "x\n").Run("-e", "-q", "a", "b"));
    }

    [TestMethod]
    [DataRow("-t", "<         b       c\n")]
    [DataRow("-T", "<\t\tb\tc\n")]
    [DataRow("-tT", "<\t        b       c\n")]
    [DataRow("-t --tabsize=2", "<   b c\n")]
    [DataRow("-t --tabsize 5000", null)]
    public void TabsCanBeExpandedOrLinedUp(string options, string? expected)
    {
        string output = Files("\tb\tc\n", "x\n").Run([.. options.Split(' '), "a", "b"]).Output;

        Assert.Contains(expected ?? "< " + new string(' ', 5000) + "b" + new string(' ', 4999) + "c\n", output);
    }

    // A backspace goes back a column and none before the first; after a CR inside a line the mark is written again.
    [TestMethod]
    [DataRow("\b\bab\b\tz\n", "< ab\b       z\n")]
    [DataRow("a\r\tz\r\n", "< a\r<         z\r\n")]
    [DataRow("a\r", "< a\r\n")]
    [DataRow("\u0001\u007f\f\tz\n", "< \u0001\u007f\f        z\n")]
    public void ExpandedTabs_CountColumnsAsTheTerminalWould(string line, string expected) =>
        Assert.Contains(expected, Files(line, "x\n").Run("-t", "a", "b").Output);

    [TestMethod]
    public void TheUnifiedFormat_DoesNotWriteItsMarkAgainAfterACr() =>
        Assert.Contains("-a\r        z\n", Files("a\r\tz\n", "x\n").Run("-t", "-u", "a", "b").Output);

    // In the C locale each byte takes a column, but the Windows build's 0x80 to 0x9F take none.
    [TestMethod]
    [DataRow("C", false, 5)]
    [DataRow("C", true, 6)]
    [DataRow("C.UTF-8", false, 6)]
    public void ExpandedTabs_CountCharactersByTheLocale(string locale, bool windows, int spaces)
    {
        DiffRun run = new DiffRun { Windows = windows }.With("a", "\u65e5\tz\n").With("b", "x\n");
        run.Variables["LC_ALL"] = locale;

        Assert.Contains("\u65e5" + new string(' ', spaces) + "z", run.Run("-t", "a", "b").Output);
    }

    [TestMethod]
    [DataRow("e\u0301", 7)]
    [DataRow("\u00e9", 7)]
    [DataRow("\ud83d\ude00", 6)]
    [DataRow("\u0085", 8)]
    public void ExpandedTabs_GiveWideCharactersTwoColumnsAndCombiningOnesNone(string text, int spaces)
    {
        DiffRun run = Files(text + "\tz\n", "x\n");
        run.Variables["LC_ALL"] = "C.UTF-8";

        Assert.Contains(text + new string(' ', spaces) + "z", run.Run("-t", "a", "b").Output);
    }

    // A byte that is no UTF-8 takes one column, as the pinned diff counts it.
    [TestMethod]
    public void ExpandedTabs_GiveABrokenByteOneColumn()
    {
        DiffRun run = new DiffRun().With("b", "x\n");
        run.Files["a"] = [0xFF, (byte)'\t', (byte)'z', (byte)'\n'];
        run.Variables["LC_ALL"] = "C.UTF-8";

        Assert.Contains("\ufffd       z", run.Run("-t", "a", "b").Output);
    }

    [TestMethod]
    public void InitialTabs_FollowAUnifiedMarkAndStandForItsSpace() =>
        Assert.EndsWith("@@ -1,2 +1,2 @@\n\ts\n-\t1\n+\t2\n", Files("s\n1\n", "s\n2\n").Run("-T", "-u", "a", "b").Output);

    [TestMethod]
    public void NoWhiteSpaceGoesBeforeAnEmptyLine_WhenThatIsAsked()
    {
        DiffRun run = Files("1\n\n", "2\n\n");

        Assert.EndsWith("@@ -1,2 +1,2 @@\n-1\n+2\n\n", run.Run("--suppress-blank-empty", "-u", "a", "b").Output);
        Assert.EndsWith("--- 1,2 ----\n! 2\n\n", run.Run("--suppress-blank-empty", "-c", "a", "b").Output);
        Assert.AreEqual("0a1\n>\n", Files(string.Empty, "\n").Run("--suppress-blank-empty", "-T", "a", "b").Output);
    }

    [TestMethod]
    [DataRow("diff: conflicting output style options\ndiff: Try 'diff --help' for more information.\n", "-e", "-f")]
    [DataRow("diff: conflicting output style options\ndiff: Try 'diff --help' for more information.\n", "-c", "-u")]
    [DataRow("diff: invalid context length 'x'\ndiff: Try 'diff --help' for more information.\n", "-C", "x")]
    [DataRow("diff: invalid horizon length 'x'\ndiff: Try 'diff --help' for more information.\n", "--horizon-lines=x")]
    [DataRow("diff: invalid tabsize '0'\ndiff: Try 'diff --help' for more information.\n", "--tabsize=0")]
    [DataRow("diff: invalid tabsize 'x'\ndiff: Try 'diff --help' for more information.\n", "--tabsize=x")]
    [DataRow("diff: conflicting tabsize options\n", "--tabsize=4", "--tabsize=5")]
    public void RefusedValues_AreWordedAsDiffDoes(string expected, params string[] options) =>
        Assert.AreEqual((2, string.Empty, expected), Files("1\n", "2\n").Run([.. options, "a", "b"]));

    [TestMethod]
    public void RepeatedEqualValues_AreAllowed() =>
        Assert.AreEqual(1, Files("1\n", "2\n").Run("--tabsize=4", "--tabsize=+4", "-S", "x", "-Sx", "--horizon-lines=9", "a", "b").ExitCode);

    // Each option changes which of two answers is written; the expected output is the pinned GNU diff 3.12's.
    [TestMethod]
    [DataRow("-d", "b\na\na\nc\n", "d\na\n", "1c1\n< b\n---\n> d\n3,4d2\n< a\n< c\n", "1,2c1\n< b\n< a\n---\n> d\n4d2\n< c\n")]
    [DataRow("--horizon-lines=100", "c\na\n", "b\nc\na\na\n", "0a1\n> b\n1a3\n> a\n", "0a1\n> b\n2a4\n> a\n")]
    public void TheMinimalSearchAndTheHorizon_ChangeWhichLinesAreShown(string option, string old, string @new, string without, string with)
    {
        Assert.AreEqual(without, Files(old, @new).Run("a", "b").Output);
        Assert.AreEqual(with, Files(old, @new).Run(option, "a", "b").Output);
    }

    [TestMethod]
    public void TheHorizonAndTheMinimalSearchChangeNothingWhereThereIsOneAnswer() =>
        Assert.AreEqual("2c2\n< b\n---\n> B\n", Files("a\nb\nc\n", "a\nB\nc\n").Run("-d", "--horizon-lines=2", "a", "b").Output);
}
