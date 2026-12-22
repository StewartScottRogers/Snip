namespace Snip.Fzf.Render.ListAdvanced;

[TestClass]
public sealed class FzfItemLineCounterTests
{
    private static readonly FzfAdvancedListSettings MultiLine = FzfAdvancedListSettings.Default with { MultiLine = true };
    private static readonly FzfAdvancedListSettings Wrapping = MultiLine with { Wrap = true };

    [TestMethod]
    [DataRow("a\nb\nc", 5, 3, false)]
    [DataRow("a\nb\nc", 3, 3, false)]
    [DataRow("a\nb\nc", 2, 2, true)]
    [DataRow("a\n", 5, 2, false)]
    [DataRow("", 5, 1, false)]
    public void Of_MultiLineText_CountsItsLines(string text, int atMost, int lines, bool overflows) =>
        Assert.AreEqual((lines, overflows), FzfItemLineCounter.Of(text, atMost, 10, MultiLine));

    [TestMethod]
    [DataRow("abcdefghij", 5, 1, false)]
    [DataRow("abcdefghijk", 5, 2, false)]
    [DataRow("abcdefghijklmnopqrs", 5, 3, false)]
    [DataRow("abcdefghijklmnopqrs", 2, 2, true)]
    public void Of_WrappedText_CountsTheWrapSign(string text, int atMost, int lines, bool overflows) =>
        Assert.AreEqual((lines, overflows), FzfItemLineCounter.Of(text, atMost, 10, Wrapping));

    [TestMethod]
    public void Of_Gap_IsCounted()
    {
        FzfAdvancedListSettings settings = MultiLine with { Gap = 2 };

        Assert.AreEqual((3, false), FzfItemLineCounter.Of("a", 3, 10, settings));
        Assert.AreEqual((3, true), FzfItemLineCounter.Of("a", 2, 10, settings));
    }

    [TestMethod]
    public void Average_MixedResults_RoundsDown() =>
        Assert.AreEqual(2, FzfItemLineCounter.Average(index => index == 0 ? "a\nb\nc\nd" : "a", 2, 0, 8, 10, MultiLine));

    [TestMethod]
    public void Average_OffsetNearTheEnd_CountsFromEarlier()
    {
        List<int> asked = [];

        int average = FzfItemLineCounter.Average(
            index =>
            {
                asked.Add(index);
                return "a";
            },
            10,
            9,
            3,
            10,
            MultiLine);

        Assert.AreEqual(1, average);
        CollectionAssert.AreEqual(new[] { 6, 7, 8 }, asked);
    }

    [TestMethod]
    public void Average_NoResults_IsOne() =>
        Assert.AreEqual(1, FzfItemLineCounter.Average(_ => string.Empty, 0, 0, 3, 10, MultiLine));

    [TestMethod]
    [DataRow(false, 1)]
    [DataRow(true, 5)]
    public void Average_SingleLineResultsWithAGap_CountsTheGapOnlyWhenWrapping(bool wrap, int average)
    {
        FzfAdvancedListSettings settings = FzfAdvancedListSettings.Default with { Wrap = wrap, Gap = 4 };

        Assert.AreEqual(average, FzfItemLineCounter.Average(_ => "a", 9, 0, 3, 10, settings));
    }

    [TestMethod]
    [DataRow(40, 1, 37)]
    [DataRow(2, 1, 1)]
    public void WrapColumns_ListColumns_LeavesOutTheSigns(int columns, int scrollbarColumns, int expected) =>
        Assert.AreEqual(expected, FzfItemLineCounter.WrapColumns(columns, scrollbarColumns, FzfAdvancedListSettings.Default));
}
