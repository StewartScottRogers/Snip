using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Rendering;
using static Snip.Eza.Render.UnitTests.Rendering.RenderingFixture;

namespace Snip.Eza.Render.UnitTests.Rendering;

/// <summary>Pins <see cref="PaintedSpans"/>.</summary>
[TestClass]
public sealed class PaintedSpansTests
{
    [TestMethod]
    public void Paint_Plain_WritesNoEscape()
    {
        GridCell cell = PaintedSpans.Paint("abc", AnsiStyle.Plain);

        Assert.AreEqual(new GridCell("abc", 3), cell);
    }

    [TestMethod]
    public void Paint_Styled_WrapsInPrefixAndReset()
    {
        GridCell cell = PaintedSpans.Paint("5", new AnsiStyle(AnsiAttributes.None, "32"));

        Assert.AreEqual(new GridCell(E + "[32m5" + E + "[0m", 1), cell);
    }

    [TestMethod]
    public void Join_PlainAfterStyled_ResetsBetween()
    {
        AnsiStyle grey = new(AnsiAttributes.Bold, "90");

        GridCell cell = PaintedSpans.Join([("-", grey), ("a", AnsiStyle.Plain), ("-", grey), ("-", grey)]);

        Assert.AreEqual(new GridCell($"{E}[1;90m-{E}[0ma{E}[1;90m--{E}[0m", 4), cell);
    }
}
