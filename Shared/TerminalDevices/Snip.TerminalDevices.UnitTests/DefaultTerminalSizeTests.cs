using Snip.TerminalDevices;

namespace Snip.TerminalDevices.UnitTests;

[TestClass]
public sealed class DefaultTerminalSizeTests
{
    [TestMethod]
    [DataRow("132", "50", 132, 50)]
    [DataRow(null, null, 80, 24)]
    [DataRow("0", "x", 80, 24)]
    public void From_TakesPositiveNumbersElse80By24(string? columns, string? lines, int expectedColumns, int expectedRows)
    {
        TerminalDeviceSize size = DefaultTerminalSize.From(name => name == "COLUMNS" ? columns : name == "LINES" ? lines : "7");

        Assert.AreEqual(new TerminalDeviceSize(expectedColumns, expectedRows), size);
    }
}
