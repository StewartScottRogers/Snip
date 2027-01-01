namespace Snip.Fzf.Options;

/// <summary>
/// <c>--threads</c>, <c>--bench</c>, <c>--ambidouble</c>, <c>--tty-default</c> and <c>--no-tty-default</c>. The messages were measured
/// on fzf 0.76.0 (2027-01-01, Windows).
/// </summary>
[TestClass]
public sealed class FzfBenchThreadsWidthTtyOptionsTests
{
    [TestMethod]
    [DataRow("--threads=0", 0)]
    [DataRow("--threads=+3", 3)]
    [DataRow("--threads=2000000000", 2000000000)]
    [DataRow("--threads=9223372036854775807", int.MaxValue)]
    public void Parse_Threads_KeepsTheNumber(string argument, int threads) => Assert.AreEqual(threads, Parsed(argument).Threads);

    [TestMethod]
    [DataRow(new[] { "--threads" }, "number of threads required")]
    [DataRow(new[] { "--threads=" }, "number of threads required")]
    [DataRow(new[] { "--threads", "abc" }, "number of threads required")]
    [DataRow(new[] { "--threads=99999999999999999999" }, "number of threads required")]
    [DataRow(new[] { "--threads=-1" }, "--threads must be a positive integer")]
    [DataRow(new[] { "--bench" }, "duration required (e.g. 3s, 500ms)")]
    [DataRow(new[] { "--bench=" }, "invalid duration for --bench: ")]
    [DataRow(new[] { "--bench", "-f" }, "invalid duration for --bench: -f")]
    [DataRow(new[] { "--bench=5" }, "invalid duration for --bench: 5")]
    [DataRow(new[] { "--bench=+" }, "invalid duration for --bench: +")]
    [DataRow(new[] { "--bench=.s" }, "invalid duration for --bench: .s")]
    [DataRow(new[] { "--bench=1.2.3s" }, "invalid duration for --bench: 1.2.3s")]
    [DataRow(new[] { "--bench=1d" }, "invalid duration for --bench: 1d")]
    [DataRow(new[] { "--bench=1h-1m" }, "invalid duration for --bench: 1h-1m")]
    [DataRow(new[] { "--bench=1s\n" }, "invalid duration for --bench: 1s\n")]
    [DataRow(new[] { "--bench=3000000h" }, "invalid duration for --bench: 3000000h")]
    [DataRow(new[] { "--bench=99999999999999999999h" }, "invalid duration for --bench: 99999999999999999999h")]
    [DataRow(new[] { "--bench=99999999999999999999999999999999ns" }, "invalid duration for --bench: 99999999999999999999999999999999ns")]
    [DataRow(new[] { "--bench=2000000h2000000h" }, "invalid duration for --bench: 2000000h2000000h")]
    [DataRow(new[] { "--tty-default" }, "tty device name required")]
    [DataRow(new[] { "--ambidouble=1" }, "unexpected value for --ambidouble: 1")]
    [DataRow(new[] { "--no-bench" }, "unknown option: --no-bench")]
    [DataRow(new[] { "--no-threads" }, "unknown option: --no-threads")]
    public void Parse_ABadValue_GivesFzfsMessage(string[] arguments, string message) =>
        Assert.AreEqual(message, Parse(null, arguments).ErrorMessage);

    [TestMethod]
    [DataRow("0", 0L)]
    [DataRow("+0", 0L)]
    [DataRow("-0", 0L)]
    [DataRow("0s", 0L)]
    [DataRow("10ms", 100_000L)]
    [DataRow("+5ms", 50_000L)]
    [DataRow(".5ms", 5_000L)]
    [DataRow("5.ms", 50_000L)]
    [DataRow("1.5s", 15_000_000L)]
    [DataRow("1h1m1s", 36_610_000_000L)]
    [DataRow("1us", 10L)]
    [DataRow("1µs", 10L)]
    [DataRow("1μs", 10L)]
    [DataRow("1ns", 1L)]
    [DataRow("-1ns", -1L)]
    [DataRow("-1s", -10_000_000L)]
    [DataRow("2562047h", 92_233_692_000_000_000L)]
    public void Parse_Bench_ReadsAGoDuration(string text, long ticks) => Assert.AreEqual(TimeSpan.FromTicks(ticks), Parsed("--bench=" + text).Bench);

    [TestMethod]
    public void Parse_Ambidouble_IsSetAndUnset()
    {
        Assert.IsFalse(Parsed().Ambidouble);
        Assert.IsTrue(Parsed("--ambidouble").Ambidouble);
        Assert.IsFalse(Parsed("--ambidouble", "--no-ambidouble").Ambidouble);
    }

    [TestMethod]
    [DataRow("1", true)]
    [DataRow("0", false)]
    public void Parse_RunewidthEastasian_TurnsAmbidoubleOnWhenItIsOne(string value, bool expected)
    {
        Assert.AreEqual(expected, Parse(value).Options!.Ambidouble);
        Assert.IsFalse(Parse(value, "--no-ambidouble").Options!.Ambidouble);
    }

    [TestMethod]
    public void Parse_TtyDefault_NamesTheDeviceOrNone()
    {
        Assert.AreEqual("/dev/tty", Parsed().TtyDefault);
        Assert.AreEqual("/dev/pts/3", Parsed("--tty-default=/dev/pts/3").TtyDefault);
        Assert.AreEqual("/dev/pts/4", Parsed("--tty-default", "/dev/pts/4").TtyDefault);
        Assert.AreEqual(string.Empty, Parsed("--no-tty-default").TtyDefault);
    }

    private static FzfOptions Parsed(params string[] arguments) => Parse(null, arguments).Options!;

    private static FzfOptionsParseResult Parse(string? eastasian, params string[] arguments) => FzfOptionsParser.Parse(
        arguments,
        name => name == "RUNEWIDTH_EASTASIAN" ? eastasian : null,
        path => throw new AssertFailedException(path),
        _ => false);
}
