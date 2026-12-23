using Snip.Eza.Render.Long;
using static Snip.Eza.Render.UnitTests.Long.LongFixture;

namespace Snip.Eza.Render.UnitTests.Long;

/// <summary>Pins <see cref="LongOutput"/>'s choice between the long and grid-details views.</summary>
[TestClass]
public sealed class LongOutputTests
{
    [TestMethod]
    public void Render_GridWithWidth_UsesGridDetails()
    {
        LongListing listing = Windows(WindowsRows(), header: false);

        Assert.AreEqual(GridDetailsLayout.Render(listing, 200), LongOutput.Render(listing, listing, 200));
    }

    [TestMethod]
    public void Render_GridWithoutWidth_UsesTheLongTable()
    {
        LongListing listing = Windows(WindowsRows(), header: false);

        Assert.AreEqual(LongLayout.Render(listing), LongOutput.Render(listing, listing, null));
    }

    [TestMethod]
    public void Render_AcrossWithWidth_UsesTheLongTable()
    {
        LongListing listing = Windows(WindowsRows(), header: false);

        Assert.AreEqual(LongLayout.Render(listing), LongOutput.Render(listing, grid: null, 200));
    }

    // Measured on eza 0.23.5 with EZA_GRID_ROWS and "-l -G -w 60" over six files: a grid of one line is used up to 1.
    [TestMethod]
    [DataRow(200UL, 0UL, true)]
    [DataRow(200UL, 1UL, true)]
    [DataRow(200UL, 2UL, false)]
    [DataRow(1UL, 4UL, true)]
    [DataRow(1UL, 5UL, false)]
    [DataRow(1UL, ulong.MaxValue, false)]
    public void Render_MinimumGridRows_UsesTheLongTableForAShorterGrid(ulong width, ulong minimum, bool grid)
    {
        LongListing listing = Windows(WindowsRows(), header: true);

        string expected = grid ? GridDetailsLayout.Render(listing, width)! : LongLayout.Render(listing);

        Assert.AreEqual(expected, LongOutput.Render(listing, listing, width, minimum));
    }
}
