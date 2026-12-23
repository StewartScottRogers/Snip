using Snip.Eza.Render.Grid;

namespace Snip.Eza.Render.UnitTests.Grid;

/// <summary>Pins <see cref="GridWidth"/> to how eza 0.23.5 chose its width and rejected <c>COLUMNS</c>.</summary>
[TestClass]
public sealed class GridWidthTests
{
    [TestMethod]
    public void Resolve_WidthOptionAndInvalidColumns_UsesTheOptionWithoutReadingColumns()
    {
        GridWidthResolution resolution = GridWidth.Resolve(20, "abc", 120);

        Assert.AreEqual(new GridWidthResolution(20, null), resolution);
    }

    [TestMethod]
    public void Resolve_ColumnsAndTerminal_UsesColumns()
    {
        GridWidthResolution resolution = GridWidth.Resolve(null, "20", 120);

        Assert.AreEqual(new GridWidthResolution(20, null), resolution);
    }

    [TestMethod]
    public void Resolve_ColumnsWithPlusSign_ReadsTheNumber()
    {
        GridWidthResolution resolution = GridWidth.Resolve(null, "+20", null);

        Assert.AreEqual(new GridWidthResolution(20, null), resolution);
    }

    [TestMethod]
    public void Resolve_ColumnsZero_IsAWidthOfZero()
    {
        GridWidthResolution resolution = GridWidth.Resolve(null, "0", null);

        Assert.AreEqual(new GridWidthResolution(0, null), resolution);
    }

    [TestMethod]
    public void Resolve_NoOptionNoColumns_UsesTheTerminalWidth()
    {
        GridWidthResolution resolution = GridWidth.Resolve(null, null, 120);

        Assert.AreEqual(new GridWidthResolution(120, null), resolution);
    }

    [TestMethod]
    public void Resolve_NothingSetAndNoTerminal_HasNoWidth()
    {
        GridWidthResolution resolution = GridWidth.Resolve(null, null, null);

        Assert.AreEqual(new GridWidthResolution(null, null), resolution);
    }

    [TestMethod]
    [DataRow("abc", "invalid digit found in string")]
    [DataRow("-5", "invalid digit found in string")]
    [DataRow(" 20", "invalid digit found in string")]
    [DataRow("20 ", "invalid digit found in string")]
    [DataRow("+", "invalid digit found in string")]
    [DataRow("", "cannot parse integer from empty string")]
    [DataRow("99999999999999999999", "number too large to fit in target type")]
    public void Resolve_InvalidColumns_ExplainsItInSnipsOwnWords(string columns, string reason)
    {
        GridWidthResolution resolution = GridWidth.Resolve(null, columns, 120);

        Assert.AreEqual(new GridWidthResolution(null, $"eza: set COLUMNS to the width to list in, a whole number of columns, or unset it; its value \"{columns}\" was refused: {reason}\n"), resolution);
        Assert.AreEqual(3, GridWidth.InvalidColumnsExitCode);
    }
}
