using Snip.Eza.Render.Grid;

namespace Snip.Eza.Render.UnitTests.Grid;

/// <summary>Pins <see cref="GridRows"/> to how eza 0.23.5 read and rejected <c>EZA_GRID_ROWS</c>, and the rejection to Snip's own message (ADR-0275).</summary>
[TestClass]
public sealed class GridRowsTests
{
    [TestMethod]
    [DataRow(null, 0UL)]
    [DataRow("0", 0UL)]
    [DataRow("+3", 3UL)]
    [DataRow("100", 100UL)]
    public void Resolve_UnsetOrNumber_GivesTheFewestLines(string? value, ulong minimum) =>
        Assert.AreEqual(new GridRowsResolution(minimum, null), GridRows.Resolve("EZA_GRID_ROWS", value));

    [TestMethod]
    [DataRow(" 3")]
    [DataRow("-1")]
    [DataRow("3.0")]
    public void Resolve_NoNumber_ExplainsItInSnipsOwnWords(string value) =>
        Assert.AreEqual(
            new GridRowsResolution(0, $"eza: set EZA_GRID_ROWS to the fewest lines a grid of -l -G must fill, a whole number, or unset it; its value \"{value}\" was refused: invalid digit found in string\n"),
            GridRows.Resolve("EZA_GRID_ROWS", value));
}
