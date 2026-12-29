namespace Snip.Ripgrep;

/// <summary>
/// Command lines where what rg prints depends on whether it maps the file into memory. It maps a file named on the command line on Windows
/// and Linux, and never on macOS, where these lines print what <c>--no-mmap</c> prints elsewhere. Every expected text was measured on
/// rg 16.0.0 on Windows: the unmapped ones with <c>--no-mmap</c>.
/// </summary>
[TestClass]
public sealed class RipgrepMappedFileTests : IDisposable
{
    private readonly RipgrepFixture fixture = new();

    public RipgrepMappedFileTests()
    {
        fixture.Write("v.txt", "\n\nx\ny\nz\n");
        fixture.Write("after.txt", "b\n\u0080foo foo\n");
        fixture.Write("empties.txt", "\n\nabc\ndef\nghi\n");
        fixture.Write("blank.txt", "\nx\n\n");
        fixture.Write("empty.txt", string.Empty);
        fixture.Write("newlines.txt", "\n\n\n");
        fixture.Write("noend.txt", "a\n\nb");
        fixture.Write("crlf.txt", "\r\na\r\n\r\n");
    }

    public static IEnumerable<object[]> UnmappedLines =>
    [
        ["-v -m2 -B1 \\S v.txt", 0, "\n\n"],
        ["-U -v -m2 -B1 \\S v.txt", 0, "\n\n"],
        ["-o -b -w foo after.txt", 0, "7:foo\n"],
        ["-v -m2 -B1 \\S empties.txt", 0, "\n\n"],
        ["-v -m1 -B2 \\S empties.txt", 0, "\n"],
        ["-P -r <$0> \\d{0,2}^ blank.txt", 0, "<>\n<>x\n<>\n"],
        ["-P -r <$0> ^ blank.txt", 0, "<>\n<>x\n<>\n"],
        ["-P --vimgrep ^ blank.txt", 0, "blank.txt:1:1:\nblank.txt:2:1:x\nblank.txt:3:1:\n"],
        ["-P -n --column ^$ blank.txt", 0, "1:1:\n3:1:\n"],
    ];

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.OSX)]
    [DataRow("-v -m2 -B1 \\S v.txt", 0, "\n\nx\n")]
    [DataRow("-U -v -m2 -B1 \\S v.txt", 0, "\n\nx\n")]
    [DataRow("-o -b -w foo after.txt", 0, "3:foo\n7:foo\n")]
    [DataRow("-v -m2 -B1 \\S empties.txt", 0, "\n\nabc\n")]
    [DataRow("-v -m1 -B2 \\S empties.txt", 0, "\n\nabc\n")]
    [DataRow("-P -r <$0> \\d{0,2}^ blank.txt", 0, "<>\n<>x\n\n")]
    [DataRow("-P -r <$0> ^ blank.txt", 0, "<>\n<>x\n\n")]
    [DataRow("-P --vimgrep ^ blank.txt", 0, "blank.txt:1:1:\nblank.txt:2:1:x\nblank.txt:3:\n")]
    [DataRow("-P -n --column ^$ blank.txt", 0, "1:1:\n3:\n")]
    public void Run_FileThatIsMapped_PrintsWhatRgPrints(string arguments, int exitCode, string expected) =>
        AssertPrints(arguments, exitCode, expected);

    [TestMethod]
    [DynamicData(nameof(UnmappedLines))]
    public void Run_WithNoMmap_PrintsWhatRgPrints(string arguments, int exitCode, string expected) =>
        AssertPrints("--no-mmap " + arguments, exitCode, expected);

    [TestMethod]
    [OSCondition(OperatingSystems.OSX)]
    [DynamicData(nameof(UnmappedLines))]
    public void Run_OnMacOSWhereNoFileIsMapped_PrintsWhatRgPrints(string arguments, int exitCode, string expected)
    {
        AssertPrints(arguments, exitCode, expected);
        AssertPrints("--mmap " + arguments, exitCode, expected);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.OSX)]
    [DataRow("-P --stats -x (x{1})? blank.txt", "\n2 matches\n3 matched lines\n")]
    [DataRow("-P --stats ^$ blank.txt", "\n1 matches\n2 matched lines\n")]
    public void Run_FileThatIsMappedWithStats_CountsWhatRgCounts(string arguments, string expected) =>
        StringAssert.Contains(fixture.Run(arguments).Output, expected, StringComparison.Ordinal);

    [TestMethod]
    [DataRow("-P --stats -x (x{1})? blank.txt", "\n3 matches\n3 matched lines\n")]
    [DataRow("-P --stats ^$ blank.txt", "\n2 matches\n2 matched lines\n")]
    public void Run_WithNoMmapAndStats_CountsWhatRgCounts(string arguments, string expected) =>
        StringAssert.Contains(fixture.Run("--no-mmap " + arguments).Output, expected, StringComparison.Ordinal);

    [TestMethod]
    [OSCondition(OperatingSystems.OSX)]
    [DataRow("-P --stats -x (x{1})? blank.txt", "\n3 matches\n3 matched lines\n")]
    [DataRow("-P --stats ^$ blank.txt", "\n2 matches\n2 matched lines\n")]
    public void Run_OnMacOSWithStats_CountsWhatRgCounts(string arguments, string expected) =>
        StringAssert.Contains(fixture.Run(arguments).Output, expected, StringComparison.Ordinal);

    // Empty matches, and lines around them, in a file with nothing, only line feeds, no last line feed, or carriage returns.
    [TestMethod]
    [DataRow("-P -o -b ^ empty.txt", 1, "")]
    [DataRow("-P -o -b ^ newlines.txt", 0, "0:\n1:\n2:\n")]
    [DataRow("-P -o -b ^ noend.txt", 0, "0:\n2:\n3:\n")]
    [DataRow("-P -o -b ^ crlf.txt", 0, "0:\n2:\n5:\n")]
    [DataRow("-P -o -b ^$ newlines.txt", 0, "0:\n1:\n2:\n")]
    [DataRow("-P -o -b ^$ noend.txt", 0, "2:\n")]
    [DataRow("-o -b x* empty.txt", 1, "")]
    [DataRow("-o -b x* noend.txt", 0, "0:\n1:\n2:\n3:\n")]
    [DataRow("-o -b x* crlf.txt", 0, "0:\n1:\n2:\n3:\n4:\n5:\n6:\n")]
    [DataRow("-v -m1 -B2 \\S empty.txt", 1, "")]
    [DataRow("-v -m1 -B2 \\S newlines.txt", 0, "\n")]
    [DataRow("-v -m1 -B2 \\S noend.txt", 0, "a\n\n")]
    [DataRow("-P --count-matches x* noend.txt", 0, "4\n")]
    [DataRow("-P --count-matches x* crlf.txt", 0, "7\n")]
    public void Run_EmptyMatchesInAnUnmappedFile_PrintsWhatRgPrints(string arguments, int exitCode, string expected) =>
        AssertPrints("--no-mmap " + arguments, exitCode, expected);

    private void AssertPrints(string arguments, int exitCode, string expected) =>
        Assert.AreEqual(new RunResult(exitCode, expected, string.Empty), fixture.Run(arguments));
}
