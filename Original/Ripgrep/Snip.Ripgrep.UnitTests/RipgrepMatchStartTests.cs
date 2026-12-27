namespace Snip.Ripgrep;

/// <summary>Pins what rg 16.0.0 -P prints for patterns with <c>\K</c> (ADR-0034).</summary>
[TestClass]
public sealed class RipgrepMatchStartTests : IDisposable
{
    private readonly RipgrepFixture fixture = new();

    public RipgrepMatchStartTests() => fixture.Write("k.txt", "aaab ab\n");

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("-P -o -b a\\Kb k.txt", "3:b\n6:b\n")]
    [DataRow("-P -r <$0> a\\Kb k.txt", "aaa<b> a<b>\n")]
    [DataRow("-P -o -b \\Ka k.txt", "0:a\n1:a\n2:a\n5:a\n")]
    [DataRow("-P -r <$0> \\Ka k.txt", "<a><a><a>b <a>b\n")]
    [DataRow("-P -o -b (?:a\\K)*b k.txt", "3:b\n6:b\n")]
    [DataRow("-P -r <$0> (?:a\\K)*b k.txt", "aaa<b> a<b>\n")]
    public void Run_MatchStart_PrintsWhatRgPrints(string arguments, string output) =>
        Assert.AreEqual(new RunResult(0, output, string.Empty), fixture.Run(arguments));

    [TestMethod]
    [DataRow("a\\Kb", "{\"match\":{\"text\":\"b\"},\"start\":3,\"end\":4},{\"match\":{\"text\":\"b\"},\"start\":6,\"end\":7}")]
    [DataRow(
        "\\Ka",
        "{\"match\":{\"text\":\"a\"},\"start\":0,\"end\":1},{\"match\":{\"text\":\"a\"},\"start\":1,\"end\":2},"
        + "{\"match\":{\"text\":\"a\"},\"start\":2,\"end\":3},{\"match\":{\"text\":\"a\"},\"start\":5,\"end\":6}")]
    [DataRow("(?:a\\K)*b", "{\"match\":{\"text\":\"b\"},\"start\":3,\"end\":4},{\"match\":{\"text\":\"b\"},\"start\":6,\"end\":7}")]
    public void Run_MatchStartWithJson_PrintsRgsSubmatches(string pattern, string submatches)
    {
        RunResult result = fixture.Run(["-P", "--json", pattern, "k.txt"]);

        Assert.AreEqual(0, result.ExitCode, result.Error);
        StringAssert.Contains(result.Output, $"\"submatches\":[{submatches}]");
    }
}
