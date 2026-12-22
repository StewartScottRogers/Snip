namespace Snip.Fzf.Actions.Mouse;

/// <summary>The thumb's size and place, computed by hand from fzf 0.76.0's <c>getScrollbar</c>.</summary>
[TestClass]
public sealed class FzfScrollbarThumbTests
{
    [TestMethod]
    [DataRow(1, 0, 8, 0, 0, 0)]
    [DataRow(1, 8, 8, 0, 0, 0)]
    [DataRow(1, 30, 8, 0, 2, 0)]
    [DataRow(1, 30, 8, 22, 2, 6)]
    [DataRow(1, 100, 1, 50, 1, 0)]
    [DataRow(2, 8, 8, 3, 4, 0)]
    public void For_AList_GivesLengthAndStart(int linesEach, int total, int height, int offset, int length, int start) =>
        Assert.AreEqual(new FzfScrollbarThumb(length, start), FzfScrollbarThumb.For(linesEach, total, height, offset));
}
