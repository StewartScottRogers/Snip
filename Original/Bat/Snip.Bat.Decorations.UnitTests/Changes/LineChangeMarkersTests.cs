using Snip.Bat.Decorations.Changes;

namespace Snip.Bat.Decorations.Tests.Changes;

/// <summary>Pins the changes column's glyphs and colours to bat 0.27.0's measured output.</summary>
[TestClass]
public sealed class LineChangeMarkersTests
{
    private static readonly Dictionary<int, LineChange> Changes = new()
    {
        [1] = LineChange.RemovedAbove,
        [2] = LineChange.Modified,
        [4] = LineChange.Added,
        [6] = LineChange.RemovedBelow,
    };

    [TestMethod]
    [DataRow(1, "‾")]
    [DataRow(2, "~")]
    [DataRow(3, " ")]
    [DataRow(4, "+")]
    [DataRow(6, "_")]
    public void MarkerFor_Line_IsBatsGlyph(int line, string expected)
    {
        Assert.AreEqual(expected, new LineChangeMarkers(Changes).MarkerFor(line));
    }

    [TestMethod]
    [DataRow(1, "\u001b[31m‾\u001b[0m")]
    [DataRow(2, "\u001b[33m~\u001b[0m")]
    [DataRow(3, " ")]
    [DataRow(4, "\u001b[32m+\u001b[0m")]
    [DataRow(6, "\u001b[31m_\u001b[0m")]
    public void ColouredMarkerFor_Line_IsBatsColouredGlyph(int line, string expected)
    {
        Assert.AreEqual(expected, new LineChangeMarkers(Changes).ColouredMarkerFor(line));
    }

    [TestMethod]
    public void ForColumn_NoChanges_LeavesTheColumnOut()
    {
        Assert.IsNull(LineChangeMarkers.ForColumn(null));
        Assert.IsNull(LineChangeMarkers.ForColumn(new Dictionary<int, LineChange>()));
        Assert.IsNotNull(LineChangeMarkers.ForColumn(Changes));
    }
}
