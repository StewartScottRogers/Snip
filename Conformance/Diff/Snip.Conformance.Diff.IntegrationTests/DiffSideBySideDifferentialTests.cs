using System.Text;

namespace Snip.Conformance.Diff;

/// <summary>The side by side format.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class DiffSideBySideDifferentialTests : DiffDifferentialCases
{
    private const string Old =
        "same\n\n\tb\tcd\te\n0123456789ab\tZ\n012345678\tZZ\nabc   \n\t\t\t\tx\ngone\nabcdefgh\rij\n\r\nab\bcd\n\b\bxy\n"
        + "0123456789abcdefgh\b\b\bZZ\n0123456789abcdefgh\b\b\b\b\b\b\b\bZZ\n0123456789abc\t\bZZ\na\fb\vc\u0001d\u007f\n"
        + "0123456789abc\f\f\fX\u0001\nkept\n0123456789012345678901234567890123456789012345678901234567890123456789\nlast";

    private const string New =
        "same\n\n\tb\tCD\te\n0123456789a\tZ\n012345678\tZZ\nabc  \n\t\t\t\tx\nabcdefgh\rIJ\n\r\nab\bcd\nxy\n"
        + "0123456789abcdefgh\b\b\bZZ\n0123456789abc\t\bZZ\na\fb\vc\u0001d\u007f\nadded\n\nkept\n\tshort\nlast\n";

    // Characters that take two columns, none and one, in a UTF-8 locale.
    private const string Wide =
        "aaaaaaaaaaaa\u65e5Z\naaaaaaaaaaa\u65e5Z\na\u0301b\u00e9c\n\ud83d\ude000123456789abc\n"
        + "aaaaaaaaaaaa\u65e5\u0301\u0001Z\naaaaaaaaaaaaa\u0301\u0001Z\n\u65e5\u672c\u8a9e\t\u65e5\n";

    [TestMethod]
    [DataRow(8, false)]
    [DataRow(8, true)]
    [DataRow(1, false)]
    [DataRow(2, false)]
    [DataRow(3, false)]
    [DataRow(4, false)]
    [DataRow(4, true)]
    [DataRow(5, false)]
    [DataRow(16, false)]
    [DataRow(40, false)]
    public async Task Widths_MatchDiff(int tabSize, bool expand)
    {
        string[] options = expand ? ["-y", "-t", "--tabsize", $"{tabSize}"] : ["-y", "--tabsize", $"{tabSize}"];
        foreach (int width in new[] { 1, 2, 3, 5, 8, 12, 17, 24, 30, 31, 40, 61, 130, 200 })
        {
            await AssertMatchesDiffAsync(Files(Old, New), [.. options, "-W", $"{width}", "old", "new"]);
            await AssertMatchesDiffAsync(Files(Old, New), [.. options, "-W", $"{width}", "new", "old"]);
        }
    }

    [TestMethod]
    [DataRow("-y")]
    [DataRow("--side-by-side")]
    [DataRow("-y", "--left-column")]
    [DataRow("-y", "--suppress-common-lines")]
    [DataRow("-y", "--left-column", "--suppress-common-lines")]
    [DataRow("-y", "-s")]
    [DataRow("-y", "-q")]
    [DataRow("-y", "-T", "--suppress-blank-empty")]
    [DataRow("-y", "-y", "-p")]
    [DataRow("-y", "-2", "--width=+40")]
    [DataRow("-y", "-W40", "--width", "40")]
    [DataRow("-y", "-w")]
    [DataRow("-y", "-b", "--left-column")]
    [DataRow("-y", "-E", "--tabsize=4")]
    [DataRow("-y", "--strip-trailing-cr", "-i")]
    [DataRow("-y", "--tabsize=2147483647")]
    [DataRow("-E", "--tabsize=100000")]
    [DataRow("--left-column")]
    [DataRow("--suppress-common-lines", "-W", "20")]
    [DataRow("-W", "99999999999999999999")]
    public async Task Options_MatchDiff(params string[] options)
    {
        await AssertMatchesDiffAsync(Files(Old, New), [.. options, "old", "new"]);
        await AssertMatchesDiffAsync(Files(Old, Old), [.. options, "old", "new"]);
    }

    // Ignored changes are written among the common lines, and a last line may have no newline on either side.
    [TestMethod]
    [DataRow("-B")]
    [DataRow("-B", "-I", "^#")]
    [DataRow("-B", "--left-column")]
    [DataRow("-B", "--suppress-common-lines", "-s")]
    [DataRow("-B", "-s")]
    [DataRow("-w")]
    [DataRow("-w", "--left-column")]
    [DataRow("-i")]
    public async Task IgnoredChangesAndMissingNewlines_MatchDiff(params string[] options)
    {
        foreach ((string old, string @new) in new[]
        {
            ("a\n\nb\nc\nd\n#x\ne\n", "a\nb\n\n\nc\nd\n#y\n#z\ne\n"), ("a\nb\n\n\n", "a\nb\n"), ("a\nsame ", "a\nsame\n"),
            ("a\nsame", "a\n"), ("a\nsame", "a\nsame"), ("s\nnonl", "s\nother\n"), ("x\none", "x\ntwo"), ("A\n", "a"),
            (string.Empty, "a\nb"), (string.Empty, string.Empty),
        })
        {
            await AssertMatchesDiffAsync(Files(old, @new), ["-y", "-W", "20", .. options, "old", "new"]);
            await AssertMatchesDiffAsync(Files(old, @new), ["-y", "-W", "20", .. options, "new", "old"]);
        }
    }

    [TestMethod]
    [DataRow("C")]
    [DataRow("C.UTF-8")]
    public async Task CharactersBeyondAscii_MatchDiff(string locale)
    {
        DiffRunCase run = new(Files(Wide, "q\n"), Locale: locale);
        foreach (int width in new[] { 28, 29, 30, 31, 32, 60 })
        {
            await AssertMatchesDiffAsync(run, "-y", "--tabsize=4", "-W", $"{width}", "old", "new");
            await AssertMatchesDiffAsync(run, "-y", "-t", "-W", $"{width}", "new", "old");
        }
    }

    [TestMethod]
    [DataRow("C")]
    [DataRow("C.UTF-8")]
    public async Task BytesThatAreNotUtf8_InColumns_MatchDiff(string locale)
    {
        byte[] old =
        [
            .. "aaaaaaaaaaaa"u8, 0xFF, 0xFE, .. "ZZ\n"u8, 0x80, 0x9F, 0xA0, 0x85, .. "0123456789abcde\n"u8,
            0xE6, 0x97, .. "Z\u0001\u0002\u007f0123456789abcdef\naaaaaaaaaaaa"u8, 0xE6, 0x97, .. "ZZ\n"u8, 0x80, .. "\tz\n"u8, 0xFF, .. "\tz\n"u8,
        ];
        DiffRunCase run = new(new FixtureTreeBuilder().AddFile("old", old).AddFile("new", "q\n"), Locale: locale);

        foreach (string[] options in new string[][] { ["-y", "-W", "30"], ["-y", "-t", "-W", "30"], ["-t"] })
        {
            await AssertMatchesDiffAsync(run, [.. options, "old", "new"]);
        }
    }

    [TestMethod]
    public async Task ALongLine_MatchesDiff()
    {
        string line = new string('x', 200_000) + string.Concat(Enumerable.Repeat("\t\b\ry", 2000));

        await AssertMatchesDiffAsync(Files(line + "\n", line + "z\n"), "-y", "old", "new");
    }

    [TestMethod]
    [DataRow("-y")]
    [DataRow("-y", "-r", "-s")]
    [DataRow("-y", "-N")]
    [DataRow("-y", "-q")]
    [DataRow("-y", "-B")]
    [DataRow("-y", "--suppress-common-lines")]
    [DataRow("-y", "--suppress-common-lines", "-B")]
    public async Task Directories_MatchDiff(params string[] options)
    {
        FixtureTreeBuilder fixture = new FixtureTreeBuilder()
            .AddFile("a/same", "s\n").AddFile("b/same", "s\n")
            .AddFile("a/changed", "1\n").AddFile("b/changed", "2\n")
            .AddFile("a/blank", "a\n").AddFile("b/blank", "a\n\n")
            .AddFile("a/empty", string.Empty).AddFile("b/empty", string.Empty)
            .AddFile("a/binary", Encoding.ASCII.GetBytes("\0")).AddFile("b/binary", Encoding.ASCII.GetBytes("\0"))
            .AddFile("a/only", "1\n");

        await AssertMatchesDiffAsync(fixture, [.. options, "-W", "20", "a", "b"]);
    }

    [TestMethod]
    [DataRow("-y", "-u")]
    [DataRow("-y", "-c")]
    [DataRow("-y", "-e")]
    [DataRow("--normal", "-y")]
    [DataRow("-y", "-C1")]
    [DataRow("-y", "-W", "0")]
    [DataRow("-W", "x")]
    [DataRow("-W", "-5")]
    [DataRow("-W", "0x10")]
    [DataRow("--width=")]
    [DataRow("-W", "40", "-W", "41")]
    [DataRow("--left-column=1")]
    [DataRow("-W")]
    public async Task Refusals_MatchDiff(params string[] options) =>
        await AssertMatchesDiffAsync(Files("1\n", "2\n"), [.. options, "old", "new"]);
}
