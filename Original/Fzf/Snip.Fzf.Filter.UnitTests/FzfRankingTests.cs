using Snip.Fzf.Options;

namespace Snip.Fzf.Filter;

// Candidates whose scores tie, so only the tiebreak orders them; measured with the pinned fzf 0.76.0.
[TestClass]
public sealed class FzfRankingTests
{
    [TestMethod]
    [DataRow(FzfTiebreak.Pathname, " ab/c\nc/ ab\n", "c/ ab\n ab/c\n")]
    [DataRow(FzfTiebreak.Pathname, "x ab yy\nx/ ab\n", "x/ ab\nx ab yy\n")]
    [DataRow(FzfTiebreak.Begin, "xx ab y\nx ab yy\n", "x ab yy\nxx ab y\n")]
    [DataRow(FzfTiebreak.Begin, " xab\nab\n", "ab\n xab\n")]
    [DataRow(FzfTiebreak.End, "x ab yy\nxx ab y\n", "xx ab y\nx ab yy\n")]
    [DataRow(FzfTiebreak.Chunk, "abcd ef\nab cdef\n", "ab cdef\nabcd ef\n")]
    [DataRow(FzfTiebreak.Chunk, "zzab\nxab\n", "xab\nzzab\n")]
    [DataRow(FzfTiebreak.Chunk, "a-zz ab\nzzz ab\n", "a-zz ab\nzzz ab\n")]
    [DataRow(FzfTiebreak.Begin, "a-zz ab\nzzz ab\n", "zzz ab\na-zz ab\n")]
    [DataRow(FzfTiebreak.Length, "xy ab\nx ab   \n", "x ab   \nxy ab\n")]
    public async Task Points_Tiebreak_OrdersEqualScoresAsFzf(FzfTiebreak tiebreak, string input, string expected)
    {
        (int _, string output) = await FzfFilterRun.RunAsync(input, "ab", new FzfFilterSettings { Tiebreak = [tiebreak] });

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task Points_PathnameOnWindows_TreatsBackslashAsAPathDelimiter()
    {
        (int _, string output) = await FzfFilterRun.RunAsync(" ab\\c\nc\\ ab\n", "ab", new FzfFilterSettings { Tiebreak = [FzfTiebreak.Pathname] });

        Assert.AreEqual("c\\ ab\n ab\\c\n", output);
    }

    [TestMethod]
    [DataRow(FzfTiebreak.Chunk)]
    [DataRow(FzfTiebreak.Pathname)]
    [DataRow(FzfTiebreak.Begin)]
    [DataRow(FzfTiebreak.End)]
    public async Task Points_OnlyInverseTerms_KeepInputOrder(FzfTiebreak tiebreak)
    {
        (int _, string output) = await FzfFilterRun.RunAsync("abc\nab\n", "!zz", new FzfFilterSettings { Tiebreak = [tiebreak, FzfTiebreak.Length] });

        Assert.AreEqual("abc\nab\n", output);
    }

    [TestMethod]
    public async Task Points_InverseAndPlainTerms_RankByThePlainTerm()
    {
        (int _, string output) = await FzfFilterRun.RunAsync("abc\nab\n", "!zz ab", new FzfFilterSettings { Tiebreak = [FzfTiebreak.End, FzfTiebreak.Length] });

        Assert.AreEqual("ab\nabc\n", output);
    }

    [TestMethod]
    [DataRow("", 0)]
    [DataRow("  ", 0)]
    [DataRow(" a b ", 3)]
    public void TrimLength_Text_CountsBetweenTheOuterNonBlanks(string text, int expected)
    {
        ushort length = FzfRanking.TrimLength([.. text.EnumerateRunes().Select(rune => rune.Value)]);

        Assert.AreEqual(expected, (int)length);
    }
}
