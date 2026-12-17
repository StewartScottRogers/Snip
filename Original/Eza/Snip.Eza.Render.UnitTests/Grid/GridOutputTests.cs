using Snip.Eza.Render.Grid;

namespace Snip.Eza.Render.UnitTests.Grid;

/// <summary>Pins <see cref="GridOutput"/>'s choice between the one-line and grid layouts.</summary>
[TestClass]
public sealed class GridOutputTests
{
    private static readonly GridCell[] Fixture = [new("a.txt", 5), new("big.bin", 7), new("src", 3)];

    [TestMethod]
    public void Render_OneLineWithWidth_PrintsOneNamePerLine()
    {
        string text = GridOutput.Render(Fixture, oneLine: true, GridDirection.Down, 20);

        Assert.AreEqual("a.txt\nbig.bin\nsrc\n", text);
    }

    [TestMethod]
    public void Render_NoWidth_PrintsOneNamePerLine()
    {
        string text = GridOutput.Render(Fixture, oneLine: false, GridDirection.Down, null);

        Assert.AreEqual("a.txt\nbig.bin\nsrc\n", text);
    }

    [TestMethod]
    public void Render_GridWithWidth_LaysOutTheGrid()
    {
        string text = GridOutput.Render(Fixture, oneLine: false, GridDirection.Across, 20);

        Assert.AreEqual("a.txt  big.bin\nsrc\n", text);
    }
}
