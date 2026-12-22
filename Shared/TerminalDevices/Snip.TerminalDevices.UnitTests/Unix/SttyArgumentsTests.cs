using Snip.TerminalDevices.Unix;

namespace Snip.TerminalDevices.UnitTests.Unix;

[TestClass]
public sealed class SttyArgumentsTests
{
    [TestMethod]
    public void ParseSize_RowsThenColumns_IsTheSize() =>
        Assert.AreEqual(new TerminalDeviceSize(100, 30), SttyArguments.ParseSize("30 100\n"));

    [TestMethod]
    [DataRow("")]
    [DataRow("0 0\n")]
    [DataRow("30 0\n")]
    [DataRow("30\n")]
    [DataRow("x 100\n")]
    public void ParseSize_NotTwoPositiveNumbers_IsNull(string output) =>
        Assert.IsNull(SttyArguments.ParseSize(output));
}
