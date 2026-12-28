namespace Snip.Ripgrep;

/// <summary>
/// Pins where ripgrep looks for matches beside the line it looks in, what <c>-v</c> reports around <c>-m</c>'s limit and
/// <c>--stop-on-nonmatch</c>, and the empty matches between the bytes of a character. Every expected text was measured on rg 16.0.0.
/// </summary>
[TestClass]
public sealed class RipgrepMatchPlaceTests : IDisposable
{
    private readonly RipgrepFixture fixture = new();

    public RipgrepMatchPlaceTests()
    {
        fixture.Write("rec.txt", "two\0top\0x\nten\0tip\0a\ntop\ntan\0");
        fixture.Write("empties.txt", "\n\nabc\ndef\nghi\n");
        fixture.Write("blocks.txt", "hit 0\na\nb\nc\nhit 4\nd\ne\nf\nhit 8\ng\n");
        fixture.Write("anchor.txt", "hello 0\nline\nhello 4\nhello 6\n");
        fixture.Write("blank.txt", "\nx\n\n");
        fixture.Write("wide.txt", "a\u00E9\u20ACb\n"u8.ToArray());
        fixture.Write("noend.txt", "a\u00E9"u8.ToArray());
        fixture.Write("skip.txt", "line 0 filler\nhello 1\nhello 2\n");
    }

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("-U --null-data -o -b ^t rec.txt", 0, "0:t\04:top\010:t\014:tip\020:t\024:t\0")]
    [DataRow("-U --null-data -b ^t rec.txt", 0, "0:two\04:top\08:x\nten\014:tip\018:a\ntop\ntan\0")]
    [DataRow("-U --null-data -c ^t rec.txt", 0, "5\0")]
    [DataRow("-U --null-data --count-matches ^t rec.txt", 0, "6\0")]
    [DataRow("-U --null-data -o -b p$ rec.txt", 0, "22:p\0")]
    [DataRow("-U --null-data -b p$ rec.txt", 0, "18:a\ntop\ntan\0")]
    [DataRow("-U --null-data -o -b (?-m)^t rec.txt", 0, "0:t\04:top\0")]
    [DataRow("-U --null-data -r <$0> ^t rec.txt", 0, "<t>wo\0top\0x\n<t>en\0tip\0a\n<t>op\n<t>an\0")]
    [DataRow("-P --null-data -o -b ^t rec.txt", 0, "0:t\04:top\010:t\014:tip\020:t\024:t\0")]
    [DataRow("-v -m2 -B1 \\S empties.txt", 0, "\n\nabc\n")]
    [DataRow("-v -m1 -B2 \\S empties.txt", 0, "\n\nabc\n")]
    [DataRow("-v -m2 -B1 -n hit blocks.txt", 0, "1-hit 0\n2:a\n3:b\n--\n5-hit 4\n")]
    [DataRow("-v -m4 -B2 -n hit blocks.txt", 0, "1-hit 0\n2:a\n3:b\n4:c\n5-hit 4\n6:d\n--\n8-f\n9-hit 8\n")]
    [DataRow("-v -m3 -B1 -A1 -n hit blocks.txt", 0, "1-hit 0\n2:a\n3:b\n4:c\n5-hit 4\n")]
    [DataRow("-v --stop-on-nonmatch -n hit blocks.txt", 0, "2:a\n3:b\n4:c\n6:d\n7:e\n8:f\n")]
    [DataRow("-v --stop-on-nonmatch -n -C2 hit blocks.txt", 0, "1-hit 0\n2:a\n3:b\n4:c\n5-hit 4\n6:d\n7:e\n8:f\n9-hit 8\n")]
    [DataRow("-v --stop-on-nonmatch -n -m2 -A3 hit blocks.txt", 0, "2:a\n3:b\n6-d\n")]
    [DataRow("-v --stop-on-nonmatch -n -m2 -B2 hit blocks.txt", 0, "1-hit 0\n2:a\n3:b\n")]
    [DataRow("-v --stop-on-nonmatch -n -m1 -A2 hit blocks.txt", 0, "2:a\n6-d\n")]
    [DataRow("-v --stop-on-nonmatch -n -m5 -A2 hit blocks.txt", 0, "2:a\n3:b\n4:c\n--\n6:d\n7:e\n8-f\n")]
    [DataRow("-v --stop-on-nonmatch -n --no-mmap -m2 -A3 hit blocks.txt", 0, "2:a\n3:b\n6-d\n")]
    [DataRow("-o \\Ahello anchor.txt", 0, "hello\nhello 4\nhello 6\n")]
    [DataRow("-b --column \\Ahello anchor.txt", 0, "1:1:0:hello 0\n3:13:hello 4\n4:21:hello 6\n")]
    [DataRow("-n -r <$0> (?-m)^hello anchor.txt", 0, "1:<hello> 0\n3:hello 4\n4:hello 6\n")]
    [DataRow("--count-matches \\Ahello anchor.txt", 0, "3\n")]
    [DataRow("-P -r <$0> \\d{0,2}^ blank.txt", 0, "<>\n<>x\n\n")]
    [DataRow("-P -r <$0> ^ blank.txt", 0, "<>\n<>x\n\n")]
    [DataRow("-P -n --column ^$ blank.txt", 0, "1:1:\n3:\n")]
    [DataRow("-P --vimgrep ^ blank.txt", 0, "blank.txt:1:1:\nblank.txt:2:1:x\nblank.txt:3:\n")]
    [DataRow("-P -o -n ^$ blank.txt", 0, "1:\n3:\n")]
    [DataRow("-P --count-matches ^$ blank.txt", 0, "2\n")]
    [DataRow("-U -v -m2 --count-matches hello\\x20\\d+\\n anchor.txt", 0, "2\n")]
    [DataRow("--null-data -n -r <$0> \\At|^x rec.txt", 0, "1:<t>wo\02:top\03:<x>\nten\04:tip\0")]
    [DataRow("-o -b \\xC3\\xA9|x* wide.txt", 0, "0:\n1:\n2:\n3:\n4:\n5:\n6:\n7:\n")]
    [DataRow("-o -b \\b{start}x* wide.txt", 0, "0:\n6:\n")]
    [DataRow("-o -b x* noend.txt", 0, "0:\n1:\n2:\n")]
    [DataRow("-o -b b|x* wide.txt", 0, "0:\n1:\n2:\n3:\n4:\n5:\n6:b\n")]
    [DataRow("-o -b \\u{20AC}|x* wide.txt", 0, "0:\n1:\n2:\n3:\u20AC\n7:\n")]
    [DataRow("-r <$0> \\u{e9}\\u{20AC}|x* wide.txt", 0, "<>a<\u00E9\u20AC>b<>\n")]
    [DataRow("--null-data -n -r <$0> \\At|p$ rec.txt", 0, "1:<t>wo\02:to<p>\04:ti<p>\0")]
    [DataRow("--null-data -c \\At|p$ rec.txt", 0, "3\0")]
    public void Run_LinesBesideTheMatch_PrintsWhatRgPrints(string arguments, int exitCode, string expected) =>
        Assert.AreEqual(new RunResult(exitCode, expected, string.Empty), fixture.Run(arguments));

    [TestMethod]
    [DataRow("-o -b x* wide.txt", "0:\n1:\n2:\n3:\n4:\n5:\n6:\n7:\n")]
    [DataRow("-P -o -b x* wide.txt", "0:\n1:\n2:\n3:\n4:\n5:\n6:\n7:\n")]
    [DataRow("-U -o -b x* wide.txt", "0:\n1:\n2:\n3:\n4:\n5:\n6:\n7:\n")]
    [DataRow("--count-matches x{0} wide.txt", "8\n")]
    [DataRow("-r <$0> a*|b wide.txt", "<a>\uFFFD<>\uFFFD<>\uFFFD<>\uFFFD<>\uFFFD<>b<>\n")]
    [DataRow("-o -b \u00E9* wide.txt", "0:\n1:\u00E9\n4:\n5:\n6:\n7:\n")]
    public void Run_PatternThatMatchesNoText_MatchesBetweenTheBytesOfACharacter(string arguments, string expected) =>
        Assert.AreEqual(new RunResult(0, expected, string.Empty), fixture.Run(arguments));

    [TestMethod]
    [DataRow("-w -o -b x* wide.txt")]
    [DataRow("-o -b \\b{start}x* wide.txt")]
    public void Run_PatternThatMatchesNoTextOnlyAtSomePlaces_FindsNoneInsideACharacter(string arguments) =>
        Assert.IsFalse(fixture.Run(arguments).Output.Contains("\n2:", StringComparison.Ordinal));

    [TestMethod]
    [DataRow("-U -v -m1 --stats hello\\x20\\d+\\n anchor.txt", "\n2 matches\n3 matched lines\n")]
    [DataRow("-P --stats -x (x{1})? blank.txt", "\n2 matches\n3 matched lines\n")]
    [DataRow("-P --stats ^$ blank.txt", "\n1 matches\n2 matched lines\n")]
    [DataRow("-v --stop-on-nonmatch -m1 --stats hello skip.txt", "\n22 bytes searched\n")]
    public void Run_Stats_CountsWhatRgCounts(string arguments, string expected) =>
        StringAssert.Contains(fixture.Run(arguments).Output, expected, StringComparison.Ordinal);
}
