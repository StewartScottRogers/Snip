using Snip.Fzf.Options;
using Snip.Fzf.Query;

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

    // Measured with the pinned fzf 0.76.0 on Windows, 2026-12-24, the lines on standard input:
    //   fzf --tiebreak=begin --filter="'aaa 'b" ranks by the earliest match end;
    //   fzf --tiebreak=pathname --filter="'ab" counts runes, not bytes, up to the last delimiter.
    [TestMethod]
    [DataRow(FzfTiebreak.Begin, "'aaa 'b", "aaa b\nb aaa\n", "b aaa\naaa b\n")]
    [DataRow(FzfTiebreak.Pathname, "'ab", "\u00e9\u00e9/ab\nzz/ab\n", "\u00e9\u00e9/ab\nzz/ab\n")]
    public async Task Points_EarliestEndOrRunesToTheDelimiter_OrderEqualScoresAsFzf(FzfTiebreak tiebreak, string query, string input, string expected)
    {
        (int _, string output) = await FzfFilterRun.RunAsync(input, query, new FzfFilterSettings { Tiebreak = [tiebreak] });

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

    [TestMethod]
    [DataRow(false, -1)]
    [DataRow(true, 1)]
    public void Compare_EqualPoints_OrdersByInputPositionReversedUnderTac(bool tac, int expectedSign)
    {
        FzfRankedItem first = new(new FzfFilterItem(0, "ab", [0x61, 0x62]), [7, 3]);
        FzfRankedItem second = new(new FzfFilterItem(1, "ab", [0x61, 0x62]), [7, 3]);

        int comparison = FzfRanking.Compare(first, second, tac);

        Assert.AreEqual(expectedSign, Math.Sign(comparison));
    }

    [TestMethod]
    public void Compare_SmallerPoint_RanksFirst()
    {
        FzfRankedItem better = new(new FzfFilterItem(1, "ab", [0x61, 0x62]), [7, 2]);
        FzfRankedItem worse = new(new FzfFilterItem(0, "ab", [0x61, 0x62]), [7, 3]);

        int comparison = FzfRanking.Compare(better, worse, tac: false);

        Assert.IsLessThan(0, comparison);
    }

    [TestMethod]
    public void Points_MatchAtTheStart_ScoreFirstThenLength()
    {
        FzfQueryMatch match = new(Score: 56, Offsets: [new FzfQueryOffset(0, 2)], Positions: null);

        IReadOnlyList<ushort> points = FzfRanking.Points("ab c", match, [FzfTiebreak.Length, FzfTiebreak.Index, FzfTiebreak.Begin]);

        CollectionAssert.AreEqual(new ushort[] { ushort.MaxValue - 56, 4 }, points.ToArray());
    }

    [TestMethod]
    public void PublicMembers_NullArgument_Throw()
    {
        FzfRankedItem item = new(new FzfFilterItem(0, "ab", [0x61, 0x62]), [1]);
        FzfQueryMatch match = new(1, [], null);

        Assert.ThrowsExactly<ArgumentNullException>(() => FzfRanking.Points(null!, match, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfRanking.Points("ab", null!, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfRanking.Points("ab", match, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfRanking.Compare(null!, item, tac: false));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfRanking.Compare(item, null!, tac: false));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfRanking.TrimLength(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfFilterItem.Create(0, null!, new FzfFilterSettings()));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfFilterItem.Create(0, [], null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfMatchOrder.Select(null!, FzfQuery.Parse("ab", new FzfQuerySettings()), new FzfFilterSettings()));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfMatchOrder.Select([], null!, new FzfFilterSettings()));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfMatchOrder.Select([], FzfQuery.Parse("ab", new FzfQuerySettings()), null!));
    }
}
