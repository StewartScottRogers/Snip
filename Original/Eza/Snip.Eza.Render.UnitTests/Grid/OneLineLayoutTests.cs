using Snip.Eza.Render.Grid;

namespace Snip.Eza.Render.UnitTests.Grid;

/// <summary>Pins <see cref="OneLineLayout"/> to eza 0.23.5's <c>-1</c> output.</summary>
[TestClass]
public sealed class OneLineLayoutTests
{
    [TestMethod]
    public void Render_EzaFixture_PrintsOneNamePerLine()
    {
        string text = OneLineLayout.Render([new("a.txt", 5), new("big.bin", 7), new("src", 3)]);

        Assert.AreEqual("a.txt\nbig.bin\nsrc\n", text);
    }

    [TestMethod]
    public void Render_NoCells_PrintsNothing()
    {
        string text = OneLineLayout.Render([]);

        Assert.AreEqual(string.Empty, text);
    }
}
