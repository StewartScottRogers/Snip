namespace Snip.Fzf.Render.Borders;

[TestClass]
public sealed class FzfLabelPositionTests
{
    [TestMethod]
    [DataRow(null, 0, false)]
    [DataRow("", 0, false)]
    [DataRow("0", 0, false)]
    [DataRow("center", 0, false)]
    [DataRow("3", 3, false)]
    [DataRow("-3", -3, false)]
    [DataRow("bottom", 0, true)]
    [DataRow("2:bottom", 2, true)]
    [DataRow("BOTTOM,-4", -4, true)]
    [DataRow("2:bottom:top", 2, false)]
    [DataRow("5:center", 0, false)]
    [DataRow("3,,bottom", 3, true)]
    public void Parse_Value_ReadsColumnAndLineAsFzfDoes(string? value, int column, bool bottom)
    {
        FzfLabelPosition position = FzfLabelPosition.Parse(value);

        Assert.AreEqual(new FzfLabelPosition(column, bottom), position);
    }

    [TestMethod]
    public void Parse_NotAWordOrNumber_Throws()
    {
        Assert.ThrowsExactly<FormatException>(() => FzfLabelPosition.Parse("left"));
    }
}
