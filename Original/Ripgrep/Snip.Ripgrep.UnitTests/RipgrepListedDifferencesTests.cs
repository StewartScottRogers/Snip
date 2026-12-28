using System.Text;
using Snip.Ripgrep.Searcher.Preprocessing;

namespace Snip.Ripgrep;

/// <summary>Command lines where snip search once differed from rg 16.0.0, each pinned to what rg prints.</summary>
[TestClass]
public sealed class RipgrepListedDifferencesTests : IDisposable
{
    private readonly RipgrepFixture fixture = new();

    public RipgrepListedDifferencesTests()
    {
        fixture.Write("a.txt", "one\nbeta\ntwo one\nbeta x\nend\n");
        fixture.Write("z.txt", "one\0two\nthree\0");
        fixture.Write("v.txt", "\n\nx\ny\nz\n");
        fixture.Write("c.txt", [.. "caf"u8, 0xC3, 0xA9, (byte)'\n']);
        fixture.Write("r.txt", "ab \r\ncd\r\n\r\n");
        fixture.Write("h.txt", "hello 1\nline 2 filler\nhello 3\nhello 4\nline 5 filler\nhello 6\nhello 7\nline 8 filler\n");
        fixture.Write("s.txt", [(byte)'a', 0x80, (byte)'b', (byte)'\n']);
        fixture.Write("e.txt", "\n");
        fixture.Write("n.txt", "1\n2\n3\n4\n5\n6\n7\n");
        fixture.Write("after.txt", "b\n\u0080foo foo\n");
    }

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("-U --null-data -o ^t z.txt", 0, "t\0")]
    [DataRow("-U -o (?-m)d$ a.txt", 1, "")]
    [DataRow("-v -m2 -B1 \\S v.txt", 0, "\n\nx\n")]
    [DataRow("-U -v -m2 -B1 \\S v.txt", 0, "\n\nx\n")]
    [DataRow("--count-matches x* c.txt", 0, "6\n")]
    [DataRow("--crlf \\s$ r.txt", 0, "ab \r\n")]
    [DataRow("-v --stop-on-nonmatch hello h.txt", 0, "line 2 filler\n")]
    [DataRow("-o -b \\B s.txt", 0, "2:\n")]
    [DataRow("-o -b -w foo after.txt", 0, "3:foo\n7:foo\n")]
    [DataRow("-P -r <$0> \\d{0,2}^ e.txt", 0, "<>\n")]
    [DataRow("--crlf --engine=auto [\\r\\n] r.txt", 1, "")]
    [DataRow("-U -c x{0} n.txt", 0, "7\n")]
    [DataRow("-U -o x{0} n.txt", 0, "\n\n\n\n\n\n\n\n\n\n\n\n\n\n")]
    public void Run_CommandLine_PrintsWhatRgPrints(string arguments, int exitCode, string output) =>
        Assert.AreEqual(new RunResult(exitCode, output, string.Empty), fixture.Run(arguments));

    [TestMethod]
    [DataRow("-v --stop-on-nonmatch -m1 --stats hello h.txt", "\n0 matches\n1 matched lines\n", "\n14 bytes printed\n30 bytes searched\n")]
    [DataRow("--stats (?-m)^hello h.txt", "\n1 matches\n5 matched lines\n", "\n40 bytes printed\n82 bytes searched\n")]
    [DataRow("-P --stats -x (x{1})? e.txt", "\n1 matches\n1 matched lines\n", "\n1 bytes printed\n1 bytes searched\n")]
    public void Run_WithStats_CountsWhatRgCounts(string arguments, string counts, string bytes)
    {
        RunResult result = fixture.Run(arguments);

        StringAssert.Contains(result.Output, counts);
        StringAssert.Contains(result.Output, bytes);
    }

    [TestMethod]
    public void Run_HelloWithANewlineAcrossLinesPastTheLimit_CountsItsMatches()
    {
        RunResult result = fixture.Run(["-U", "-v", "-m2", "hello \\d+\\n", "--stats", "h.txt"]);

        StringAssert.Contains(result.Output, "\n3 matches\n6 matched lines\n");
        StringAssert.Contains(result.Output, "\n66 bytes printed\n82 bytes searched\n");
    }

    [TestMethod]
    public void Run_TextStartWithJson_GivesSubmatchesForTheFirstLineOnly()
    {
        RunResult result = fixture.Run("--json \\Ahello h.txt");

        StringAssert.Contains(result.Output, "\"submatches\":[{\"match\":{\"text\":\"hello\"},\"start\":0,\"end\":5}]");
        StringAssert.Contains(result.Output, "\"absolute_offset\":22,\"submatches\":[]");
        StringAssert.Contains(result.Output, "\"matched_lines\":5,\"matches\":1");
    }

    // The fake program's output arrives as through the 64 KiB pipe rg gives gzip: in the pieces of 32 KiB gzip writes.
    [TestMethod]
    [DataRow("-z hello a.gz", "binary file matches (found \"\\0\" byte around offset 20036)\n")]
    [DataRow("-z -v -m1 --stats hello a.gz", "\n58 bytes printed\n20074 bytes searched\n")]
    public void Run_NulByteBehindTheFirstReadsOfAProgram_ReadsAsFarAsRgDoes(string arguments, string output)
    {
        fixture.Write("a.gz", "compressed");
        string filler = "hello world filler filler filler\n";
        string text = string.Concat(Enumerable.Repeat(filler, 607)) + "hello\0nul\n" + string.Concat(Enumerable.Repeat(filler, 3_030));
        fixture.Environment = fixture.Environment with
        {
            Programs = new ExecutableResolver(false, null, _ => true),
            ProgramStarter = new PiecewiseStarter(Encoding.ASCII.GetBytes(text)),
        };

        RunResult result = fixture.Run(arguments);

        Assert.AreEqual(0, result.ExitCode, result.Error);
        StringAssert.Contains(result.Output, output);
    }

    private sealed class PiecewiseStarter(byte[] output) : IChildProcessStarter
    {
        public IChildProcess Start(ChildProcessCommand command) => new PiecewiseProcess(output);
    }

    private sealed class PiecewiseProcess(byte[] output) : IChildProcess
    {
        public Stream StandardOutput { get; } = new PiecewiseStream(output);

        public byte[] ReadStandardError() => [];

        public int CloseOutputAndWaitForExit() => 0;

        public void Dispose()
        {
        }
    }

    private sealed class PiecewiseStream(byte[] bytes) : MemoryStream(bytes)
    {
        private const int Piece = 32_768;

        public override int Read(byte[] buffer, int offset, int count) => base.Read(buffer, offset, Math.Min(count, Piece));

        public override int Read(Span<byte> buffer) => base.Read(buffer[..Math.Min(buffer.Length, Piece)]);
    }
}
