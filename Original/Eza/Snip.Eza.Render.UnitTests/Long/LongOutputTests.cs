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

        Assert.AreEqual(GridDetailsLayout.Render(listing, 200), LongOutput.Render(listing, grid: true, 200));
    }

    [TestMethod]
    public void Render_GridWithoutWidth_UsesTheLongTable()
    {
        LongListing listing = Windows(WindowsRows(), header: false);

        Assert.AreEqual(LongLayout.Render(listing), LongOutput.Render(listing, grid: true, null));
    }

    [TestMethod]
    public void Render_AcrossWithWidth_UsesTheLongTable()
    {
        LongListing listing = Windows(WindowsRows(), header: false);

        Assert.AreEqual(LongLayout.Render(listing), LongOutput.Render(listing, grid: false, 200));
    }
}
