using System.Text;

namespace Snip.Ripgrep;

/// <summary>Pins the line ends <c>--crlf</c> prints. Every expected text was measured on rg 16.0.0; <c>&lt;x&gt;</c> stands for <c>ESC[xm</c>.</summary>
[TestClass]
public sealed class RipgrepLineEndingTests : IDisposable
{
    private const string NotSeenWhenMapped = "null when mapped";

    private readonly RipgrepFixture fixture = new();

    public RipgrepLineEndingTests()
    {
        fixture.Write("lf.txt", "one\nsay hello now hello\n  hello\nend\nq\nhello");
        fixture.Write("cr.txt", "one\r\nsay hello now hello\r\n  hello\r\nend\r\nq\r\nhello\r\n");
        fixture.Write("no.txt", "one\r\nhello");
        fixture.Write("twice.txt", "hello\r\r\n");
    }

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("hello lf.txt", "say hello now hello\n  hello\nhello\r\n")]
    [DataRow("hello cr.txt", "say hello now hello\r\n  hello\r\nhello\r\n")]
    [DataRow("hello no.txt", "hello\r\n")]
    [DataRow("-o hello lf.txt", "hello\r\nhello\r\nhello\r\nhello\r\n")]
    [DataRow("-o hello cr.txt", "hello\r\nhello\r\nhello\r\nhello\r\n")]
    [DataRow("-o hello no.txt", "hello\r\n")]
    [DataRow("-U -o hello cr.txt", "hello\r\nhello\r\nhello\r\nhello\r\n")]
    [DataRow("-o .* no.txt", "one\r\nhello\r\n")]
    [DataRow("-o ^ cr.txt", "\r\n\r\n\r\n\r\n\r\n\r\n")]
    [DataRow("-r Y $ no.txt", "oneY\r\nhello\r\n")]
    [DataRow("-r Y hello lf.txt", "say Y now Y\n  Y\nY\r\n")]
    [DataRow("-c hello lf.txt", "3\r\n")]
    [DataRow("-l hello lf.txt", "lf.txt\r\n")]
    [DataRow("-0 -l hello lf.txt", "lf.txt\0")]
    [DataRow("-M5 hello lf.txt", "[Omitted long matching line]\r\n[Omitted long matching line]\r\nhello\r\n")]
    [DataRow("--color=always hello lf.txt", "say <0><1><31>hello<0> now <0><1><31>hello<0>\r\n  <0><1><31>hello<0>\r\n<0><1><31>hello<0>\r\n")]
    [DataRow("--color=always --colors highlight:bg:yellow hello no.txt", "<0><43><0><1><31>hello<0><43><0>\r\n")]
    [DataRow("--no-crlf -o hello no.txt", "hello\n")]
    [DataRow("-j1 -I -A1 say lf.txt no.txt", "say hello now hello\n  hello\n")]
    [DataRow("-j1 -I -A1 one lf.txt no.txt", "one\nsay hello now hello\n--\r\none\r\nhello\r\n")]
    [DataRow("-j1 --heading one lf.txt no.txt", "lf.txt\r\none\n\r\nno.txt\r\none\r\n")]
    [DataRow("-H hel bin.dat", "bin.dat: binary file matches (found \"\\0\" byte around offset 3)\n")]
    [DataRow("--files lf.txt", "lf.txt\n")]
    [DataRow("--null-data --files lf.txt", "lf.txt\n")]
    [DataRow("-M5 --max-columns-preview --color=always hello no.txt", "<0><1><31>hello<0>\r\n")]
    [DataRow("-M7 --max-columns-preview hello twice.txt", "hello\r [... omitted end of long line]\r\n")]
    [DataRow("-o hel bin.dat", "binary file matches (found \"\\0\" byte around offset 3)\n")]
    public void Run_Crlf_EndsLinesAsRgDoes(string arguments, string expected) =>
        Assert.AreEqual(new RunResult(0, Escapes(expected), string.Empty), fixture.Run("--crlf " + arguments));

    [TestMethod]
    [DataRow("\\s$", "one \r\nthree\t\r\nend \nlast \r\n")]
    [DataRow("-n \\s$", "1:one \r\n4:three\t\r\n6:end \n7:last \r\n")]
    [DataRow("-o -b \\s$", "3: \r\n18:\t\r\n29: \r\n35: \r\n")]
    [DataRow("-v \\s$", "two\r\n\r\nx\ry\r\n")]
    [DataRow("-r <$0> \\s$", "one< >\r\nthree<\t>\r\nend< >\nlast< >\r\n")]
    [DataRow("--count-matches [^a]", "23\r\n")]
    [DataRow("-n ^$", "3:\r\n")]
    [DataRow("-c -v ^$", "6\r\n")]
    [DataRow("-n -x \\s*", "3:\r\n")]
    [DataRow("--passthru -n \\s$", "1:one \r\n2-two\r\n3-\r\n4:three\t\r\n5-x\ry\r\n6:end \n7:last \r\n")]
    [DataRow("-n [^\\S]$", "1:one \r\n4:three\t\r\n6:end \n7:last \r\n")]
    [DataRow("-o -b (?s).$", "3: \r\n8:o\r\n18:\t\r\n21:x\r\n23:y\r\n29: \r\n35: \r\n")]
    [DataRow("-n (?-m)\\s$", "1:one \r\n4:three\t\r\n7:last \r\n")]
    [DataRow("-n e\\s\\z", "1:one \r\n4:three\t\r\n")]
    [DataRow("-n -P \\s$", "1:one \r\n4:three\t\r\n6:end \n7:last \r\n")]
    [DataRow("-n -P ^$", "3:\r\n")]
    [DataRow("-U -c [\\r]", "5\r\n")]
    [DataRow("-U -o -b \\s+$", "3: \r\n18:\t\r\n29: \r\n35: \r\n")]
    [DataRow("--no-unicode -n \\s$", "1:one \r\n4:three\t\r\n6:end \n7:last \r\n")]
    [DataRow("-i -n [^E\\s]$", "2:two\r\n5:x\ry\r\n")]
    public void Run_CrlfPatternForBlanksOrLineEnds_DoesNotTakeTheLineEndForABlank(string arguments, string expected)
    {
        fixture.Write("ws.txt", "one \r\ntwo\r\n\r\nthree\t\r\nx\ry\r\nend \nlast ");

        Assert.AreEqual(new RunResult(0, expected, string.Empty), fixture.Run($"--crlf {arguments} ws.txt"));
    }

    [TestMethod]
    public void Run_CrlfOnSeveralThreads_SeparatesFilesWithALineFeed()
    {
        fixture.Write("same/a", "one\ntwo\n");
        fixture.Write("same/b", "one\ntwo\n");

        Assert.AreEqual("one\ntwo\n--\none\ntwo\n", fixture.Run("--crlf -j4 -I -A1 one same").Output);
    }

    [TestMethod]
    [DataRow("--vimgrep --no-column g f.txt", "f.txt:7:g\nf.txt:8:x g g\nf.txt:8:x g g\n")]
    [DataRow("--vimgrep --column --no-column g f.txt", "f.txt:7:g\nf.txt:8:x g g\nf.txt:8:x g g\n")]
    [DataRow("--no-column --vimgrep g f.txt", "f.txt:7:g\nf.txt:8:x g g\nf.txt:8:x g g\n")]
    [DataRow("--vimgrep --no-column --column g f.txt", "f.txt:7:1:g\nf.txt:8:3:x g g\nf.txt:8:5:x g g\n")]
    [DataRow("--vimgrep -N g f.txt", "f.txt:1:g\nf.txt:3:x g g\nf.txt:5:x g g\n")]
    [DataRow("--vimgrep -N --no-column g f.txt", "f.txt:g\nf.txt:x g g\nf.txt:x g g\n")]
    [DataRow("--column --no-column g f.txt", "g\nx g g\n")]
    [DataRow("--no-column --column g f.txt", "7:1:g\n8:3:x g g\n")]
    public void Run_NoColumnOrNoLineNumber_LeavesTheFieldOutUnderVimgrepToo(string arguments, string expected)
    {
        fixture.Write("f.txt", "a\nb\nc\nd\ne\nf\ng\nx g g\n");

        Assert.AreEqual(new RunResult(0, expected, string.Empty), fixture.Run(arguments));
    }

    [TestMethod]
    [DataRow("--json hel bin.dat", "3")]
    [DataRow("--json hello docs/readme.md", "null")]
    [DataRow("--json hello first.bin", "0")]
    [DataRow("--json --no-mmap hello first.bin", "0")]
    [DataRow("--json hello far.bin", NotSeenWhenMapped, DisplayName = "mapped except on macOS, the NUL past the first buffer in a line that is not reported")]
    [DataRow("--json --mmap hello far.bin", NotSeenWhenMapped)]
    [DataRow("--json --no-mmap hello far.bin", "140007")]
    [DataRow("--json hello far-match.bin", "140012")]
    [DataRow("--json --no-mmap hello far-match.bin", "140012")]
    [DataRow("--json -a hello far-match.bin", "null")]
    public void Run_JsonOfAFileWithANul_TellsWhereItIs(string arguments, string expected)
    {
        if (expected == NotSeenWhenMapped)
        {
            // rg never maps files on macOS, even with --mmap (crates/searcher/src/searcher/mmap.rs), and so sees the NUL there.
            expected = OperatingSystem.IsMacOS() ? "140007" : "null";
        }

        string filler = string.Concat(Enumerable.Repeat("filler\n", 20_000));
        fixture.Write("first.bin", "\0hello\nx hello\n");
        fixture.Write("far.bin", "hello\n" + filler + "a\0b\nhello z\n");
        fixture.Write("far-match.bin", "hello\n" + filler + "hello \0b\nhello z\n");

        RunResult result = fixture.Run(arguments);

        Assert.AreEqual(0, result.ExitCode);
        StringAssert.Contains(result.Output, "\"binary_offset\":" + expected + ",\"stats\"");
    }

    private static string Escapes(string text) =>
        new StringBuilder(text).Replace("<", "\u001b[").Replace(">", "m").ToString();
}
