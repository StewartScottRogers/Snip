using System.Globalization;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Charts;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0, but the limit of ADR-0287.</summary>
[TestClass]
public sealed class BarVerbTests
{
    private const string Mixed = "a=1\na=\na=3\na=abc\na=0x4\na=-1\na=4.5\nb=2\n";

    [TestMethod]
    [DataRow(Mixed, "-f a --lo 0 --hi 4 -w 8", "a=**......\na=\na=******..\na=abc\na=*******#\na=#.......\na=*******#\nb=2\n", DisplayName = "below, at and above the limits")]
    [DataRow(Mixed, "-f a --lo 4 --hi 0 -w 8", "a=******..\na=\na=**......\na=abc\na=#.......\na=*******#\na=#.......\nb=2\n", DisplayName = "--lo above --hi")]
    [DataRow("a=1\na=4\na=9\n", "-f a --lo 4 --hi 4 -w 4", "a=#...\na=#...\na=#...\n", DisplayName = "--lo equal to --hi")]
    [DataRow("a=1\n", "-f a --lo nan --hi 4 -w 4", "a=#...\n", DisplayName = "--lo nan")]
    [DataRow("a=1\n", "-f a", "a=#.......................................\n", DisplayName = "the defaults")]
    [DataRow("a=1\n", "-f a -w 1", "a=#\n", DisplayName = "width 1")]
    [DataRow("a=1,b=4\n", "-f a,b,a -w 3 -c 1 -x 2 -b 3 --hi 4", "a=233,b=112\n", DisplayName = "a field named twice is drawn once")]
    [DataRow(Mixed, "-f a --auto -w 8", "a=[-1]**......[4.5]\na=\na=[-1]*****...[4.5]\na=abc\na=[-1]*******.[4.5]\na=[-1]#.......[4.5]\na=[-1]*******#[4.5]\nb=2\n", DisplayName = "--auto")]
    [DataRow("a=1,b=2\n", "-f a,b,a --auto -w 3 -c xy -x 12 -b z", "a=[1]12zz[1],b=[2]12zz[2]\n", DisplayName = "--auto with one value and longer texts")]
    [DataRow("a=1e7\na=0.00001\na=1e300\n", "-f a --auto -w 2", "a=[1e-05]#.[1e+300]\na=[1e-05]#.[1e+300]\na=[1e-05]*#[1e+300]\n", DisplayName = "--auto writes its limits as Go's %g")]
    [DataRow("", "-f a --auto", "", DisplayName = "--auto with no records")]
    public void Run_Flags_DrawsBars(string input, string flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(BarVerb.Entry).Run(input, flags.Split(' ')));

    [TestMethod]
    [DataRow(1, double.NaN, "[1]#....[3] [1]#....[3] [1]****#[3]", DisplayName = "NaN in the middle")]
    [DataRow(0, double.NaN, "[NaN]#....[NaN] [NaN]#....[NaN] [NaN]#....[NaN]", DisplayName = "NaN first")]
    [DataRow(1, double.PositiveInfinity, "[1]#....[+Inf] [1]#....[+Inf] [1]#....[+Inf]", DisplayName = "infinity")]
    [DataRow(1, double.NegativeInfinity, "[-Inf]#....[3] [-Inf]#....[3] [-Inf]#....[3]", DisplayName = "minus infinity")]
    public void Run_AutoWithFloatsThatAreNotFinite_DrawsAsMlr(int index, double replacement, string expected)
    {
        MillerValue[] values = [MillerValue.FromInt(1), MillerValue.FromInt(2), MillerValue.FromInt(3)];
        values[index] = MillerValue.FromFloat(replacement);

        IReadOnlyList<MillerMap> records = new VerbTestRun(BarVerb.Entry).RunOn(values.Select(RecordOf), "--auto", "-w", "5", "-f", "a");

        Assert.AreEqual(expected, string.Join(' ', records.Select(record => record.Get("a").OutputText)));
    }

    [TestMethod]
    public void Run_BarOfDigits_StaysAString() =>
        Assert.AreEqual(MillerValueKind.String, new VerbTestRun(BarVerb.Entry).RunOn([RecordOf(MillerValue.FromInt(50))], "-f", "a", "-c", "1", "-b", "2").Single().Get("a").Kind);

    [TestMethod]
    public void Run_Auto_RecordsGoOnWithTheirOwnContext()
    {
        VerbTestRun run = new(BarVerb.Entry);

        run.Run("a=1\na=2\n", "-f", "a", "--auto");

        Assert.AreSequenceEqual(new[] { 1L, 2L }, run.Contexts.Select(context => context.RecordNumber));
    }

    [TestMethod]
    [DataRow("--auto")]
    [DataRow("--lo 0")]
    public void Run_DeepValue_PassesUnchanged(string flags)
    {
        MillerMap record = VerbTestRun.DeepRecords(100_000).Single();
        MillerValue deep = record.Get("a");

        Assert.AreSame(deep, new VerbTestRun(BarVerb.Entry).RunOn([record], ["-f", "a", .. flags.Split(' ')]).Single().Get("a"));
    }

    [TestMethod]
    [DataRow("0", "panic: strings: negative Repeat count\n")]
    [DataRow("-2", "panic: runtime error: makeslice: len out of range\n")]
    [DataRow("-9223372036854775808", "panic: runtime error: makeslice: len out of range\n")]
    [DataRow("-1", "panic: runtime error: index out of range [-1]\n")]
    public void Run_WidthMlrPanicsOn_PanicsAlike(string width, string expected)
    {
        foreach (string[] limits in new string[][] { [], ["--auto"] })
        {
            VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(BarVerb.Entry).Run("a=1\n", ["-f", "a", "-w", width, .. limits]));

            Assert.AreEqual((2, expected), (exception.ExitCode, exception.StandardErrorText));
        }
    }

    [TestMethod]
    public void Run_WidthOfMinusOneWithoutANumber_PassesTheRecord() =>
        Assert.AreEqual("a=x\n", new VerbTestRun(BarVerb.Entry).Run("a=x\n", "-f", "a", "-w", "-1"));

    [TestMethod]
    [DataRow(1_048_577L, "*", ".", "#")]
    [DataRow(long.MaxValue, "*", ".", "#")]
    [DataRow(2_000_000_000L, "", "", "")]
    [DataRow(524_289L, "**", ".", "#")]
    [DataRow(524_289L, "*", "..", "#")]
    [DataRow(1_048_575L, "*", ".", "###")]
    public void Run_BarsLongerThanTheLongest_AreRefusedBeforeARecord(long width, string fill, string blank, string outOfBounds)
    {
        string text = width.ToString(CultureInfo.InvariantCulture);

        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(BarVerb.Entry).Run(string.Empty, "-f", "a", "-w", text, "-c", fill, "-b", blank, "-x", outOfBounds));

        Assert.AreEqual((1, $"mlr bar: -w {text} makes bars longer than 1048576 characters, the most snip data draws.\n"), (exception.ExitCode, exception.StandardErrorText));
    }

    [TestMethod]
    [DataRow("1048576", "*", 1_048_576)]
    [DataRow("524288", "**", 1_048_576)]
    public void Run_LongestBars_AreDrawn(string width, string fill, int expectedLength) =>
        Assert.AreEqual(expectedLength + "a=\n".Length, new VerbTestRun(BarVerb.Entry).Run("a=100\n", "-f", "a", "-w", width, "-c", fill, "-x", fill).Length);

    [TestMethod]
    [DataRow("", "mlr bar: -f field names required\n", 1)]
    [DataRow("-f", "mlr bar: option \"-f\" missing argument(s)\n", 1)]
    [DataRow("-c", "mlr bar: option \"-c\" missing argument(s)\n", 1)]
    [DataRow("-w x", "mlr bar: could not scan flag \"x\" argument \"x\" as int\n", 1)]
    [DataRow("--lo x", "mlr bar: could not scan flag \"x\" argument \"x\" as float\n", 1)]
    [DataRow("-f a --hi", "panic: runtime error: index out of range [5] with length 5\n", 2)]
    public void Parse_BadFlags_AreRefused(string flags, string expected, int expectedExitCode)
    {
        VerbParseResult result = new VerbTestRun(BarVerb.Entry).Parse(flags.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        Assert.AreEqual((expected, expectedExitCode), (result.StandardError, result.ExitCode));
    }

    private static MillerMap RecordOf(MillerValue value)
    {
        MillerMap record = new();
        record.Put("a", value);
        return record;
    }
}
