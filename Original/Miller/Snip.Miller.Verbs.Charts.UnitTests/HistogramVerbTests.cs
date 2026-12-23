using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Charts;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0, but the limit of ADR-0287.</summary>
[TestClass]
public sealed class HistogramVerbTests
{
    [TestMethod]
    [DataRow("a=0\na=1.5\na=0x4\na=5\na=-1\na=\nb=1\n", "-f a --lo 0 --hi 4 --nbins 2", "bin_lo=0,bin_hi=2,a_count=2\nbin_lo=2,bin_hi=4,a_count=1\n", DisplayName = "a value equal to --hi is in the last bin")]
    [DataRow("a=1,b=3\na=2\n", "-f a,b --lo 0 --hi 4 --nbins 2 -o p_", "p_bin_lo=0,p_bin_hi=2,p_a_count=1,p_b_count=0\np_bin_lo=2,p_bin_hi=4,p_a_count=1,p_b_count=1\n", DisplayName = "two fields and a prefix")]
    [DataRow("a=1\n", "-f a,a --lo 0 --hi 3 --nbins 3 -s", "field=a,lo=0,hi=3,sparkline=\u2581\u2588\u2581\nfield=a,lo=0,hi=3,sparkline=\u2581\u2588\u2581\n", DisplayName = "-s with a field named twice")]
    [DataRow("a=1\n", "-f a,a --lo 0 --hi 2 --nbins 1", "bin_lo=0,bin_hi=2,a_count=2\n", DisplayName = "a field named twice counts twice")]
    [DataRow("a=1\n", "-f a,a --auto --nbins 1", "bin_lo=1,bin_hi=1,a_count=4\n", DisplayName = "--auto with a field named twice counts four times")]
    [DataRow("a=1\n", "-f a --lo 5 --hi 1 --nbins 2", "bin_lo=5,bin_hi=3,a_count=0\nbin_lo=3,bin_hi=1,a_count=1\n", DisplayName = "--lo above --hi")]
    [DataRow("a=1\n", "-f a --lo nan --hi 1 --nbins 2", "bin_lo=NaN,bin_hi=NaN,a_count=0\nbin_lo=NaN,bin_hi=NaN,a_count=1\n", DisplayName = "--lo nan")]
    [DataRow("a=1\n", "-f a --lo 0 --hi inf --nbins 2", "bin_lo=NaN,bin_hi=+Inf,a_count=1\nbin_lo=+Inf,bin_hi=+Inf,a_count=0\n", DisplayName = "--hi inf")]
    [DataRow("a=1\nb=3\na=2\na=\n", "-f a,b --auto --nbins 2", "bin_lo=1,bin_hi=2,a_count=1,b_count=0\nbin_lo=2,bin_hi=3,a_count=1,b_count=1\n", DisplayName = "--auto takes its limits from all the fields")]
    [DataRow("a=2\n", "-f a --auto --nbins 2 -s", "field=a,lo=2,hi=2,sparkline=\u2581\u2588\n", DisplayName = "--auto with one value")]
    [DataRow("", "-f a --auto --nbins 2", "bin_lo=0,bin_hi=0.5,a_count=0\nbin_lo=0.5,bin_hi=1,a_count=0\n", DisplayName = "--auto with no records")]
    public void Run_Flags_CountsInBins(string input, string flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(HistogramVerb.Entry).Run(input, flags.Split(' ')));

    [TestMethod]
    public void Run_NoFlags_MakesTwentyBins() =>
        Assert.HasCount(20, new VerbTestRun(HistogramVerb.Entry).RunOn([], "-f", "a", "--auto"));

    [TestMethod]
    [DataRow("a=abc\n", "--lo 0 --hi 1", "mlr histogram: cannot parse \"abc\" as float.\n")]
    [DataRow("a=abc\n", "--auto", "mlr: couldn't parse \"abc\" as number.")]
    public void Run_TextValue_StopsAsMlr(string input, string flags, string expected)
    {
        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(HistogramVerb.Entry).Run(input, ["-f", "a", .. flags.Split(' ')]));

        Assert.AreEqual((1, expected), (exception.ExitCode, exception.StandardErrorText));
    }

    /// <summary>The message holds the text, which grows with the square of the depth, so this goes less deep than the other verbs' tests.</summary>
    [TestMethod]
    [DataRow("--lo 0 --hi 1", "mlr histogram: cannot parse \"\" as float.\n")]
    [DataRow("--auto", "mlr: couldn't parse \"\" as number.")]
    public void Run_DeepValue_StopsWithItsText(string flags, string messageAround)
    {
        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(
            () => new VerbTestRun(HistogramVerb.Entry).RunOn(VerbTestRun.DeepRecords(3_000), ["-f", "a", .. flags.Split(' ')]));

        Assert.AreEqual((2 * 3_000 * 3_000) + messageAround.Length, exception.StandardErrorText.Length);
    }

    [TestMethod]
    [DataRow("a=0\n", "--lo 0 --hi 1e-320 --nbins 3", "panic: runtime error: index out of range [-9223372036854775808]\n", DisplayName = "infinitely many bins a unit")]
    [DataRow("a=0.8999999999999999\n", "--lo 0 --hi 0.9 --nbins 2", "panic: runtime error: index out of range [2] with length 2\n", DisplayName = "a value just below --hi whose bin rounds up")]
    public void Run_ValueWhoseBinIsNotThere_PanicsAsMlr(string input, string flags, string expected)
    {
        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(HistogramVerb.Entry).Run(input, ["-f", "a", .. flags.Split(' ')]));

        Assert.AreEqual((2, expected), (exception.ExitCode, exception.StandardErrorText));
    }

    [TestMethod]
    [DataRow("1048577")]
    [DataRow("2000000000")]
    [DataRow("9223372036854775807")]
    public void Run_MoreThanTheMostBins_IsRefusedBeforeARecord(string binCount)
    {
        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(HistogramVerb.Entry).Run(string.Empty, "-f", "a", "--auto", "--nbins", binCount));

        Assert.AreEqual((1, $"mlr histogram: --nbins {binCount} is more than 1048576 bins, the most snip data makes.\n"), (exception.ExitCode, exception.StandardErrorText));
    }

    [TestMethod]
    public void Run_TheMostBins_AreAllDrawn() =>
        Assert.AreEqual(1_048_576, new VerbTestRun(HistogramVerb.Entry).RunOn([], "-f", "a", "--auto", "-s", "--nbins", "1048576").Single().Get("sparkline").OutputText.Length);

    [TestMethod]
    [DataRow("", "mlr histogram: -f field names required\n", 1)]
    [DataRow("-o", "mlr histogram: option \"-o\" missing argument(s)\n", 1)]
    [DataRow("-f a --lo 0 --hi 4 --nbins 0", "mlr histogram: number of bins must be positive\n", 1)]
    [DataRow("-f a --lo 0 --hi 4 --nbins -3", "mlr histogram: number of bins must be positive\n", 1)]
    [DataRow("-f a", "mlr histogram: lo and hi must differ, or use --auto\n", 1)]
    [DataRow("-f a --nbins", "panic: runtime error: index out of range [5] with length 5\n", 2)]
    public void Parse_BadFlags_AreRefused(string flags, string expected, int expectedExitCode)
    {
        VerbParseResult result = new VerbTestRun(HistogramVerb.Entry).Parse(flags.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        Assert.AreEqual((expected, expectedExitCode), (result.StandardError, result.ExitCode));
    }
}
