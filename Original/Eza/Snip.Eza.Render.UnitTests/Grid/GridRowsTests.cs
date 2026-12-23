using Snip.Eza.Render.Grid;

namespace Snip.Eza.Render.UnitTests.Grid;

/// <summary>Pins <see cref="GridRows"/> to how eza 0.23.5 read and rejected <c>EZA_GRID_ROWS</c>.</summary>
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
    public void Resolve_NoNumber_IsEzasError(string value) =>
        Assert.AreEqual(
            new GridRowsResolution(0, $"eza: Value \"{value}\" not valid for environment variable EZA_GRID_ROWS: invalid digit found in string\n"),
            GridRows.Resolve("EZA_GRID_ROWS", value));
}
