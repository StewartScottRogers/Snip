using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Platform.Unix;

namespace Snip.Fzf.Terminal.UnitTests.Platform.Unix;

[TestClass]
public sealed class SttyArgumentsTests
{
    [TestMethod]
    public void ParseSize_RowsThenColumns_IsTheSize() =>
        Assert.AreEqual(new TerminalSize(100, 30), SttyArguments.ParseSize("30 100\n"));

    [TestMethod]
    [DataRow("")]
    [DataRow("0 0\n")]
    [DataRow("30 0\n")]
    [DataRow("30\n")]
    [DataRow("x 100\n")]
    public void ParseSize_NotTwoPositiveNumbers_IsNull(string output) =>
        Assert.IsNull(SttyArguments.ParseSize(output));
}
