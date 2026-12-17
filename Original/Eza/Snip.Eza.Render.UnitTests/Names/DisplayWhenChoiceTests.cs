using Snip.Eza.Render.Names;

namespace Snip.Eza.Render.UnitTests.Names;

[TestClass]
public sealed class DisplayWhenChoiceTests
{
    [TestMethod]
    [DataRow(DisplayWhen.Always, false, true)]
    [DataRow(DisplayWhen.Always, true, true)]
    [DataRow(DisplayWhen.Never, true, false)]
    [DataRow(DisplayWhen.Never, false, false)]
    [DataRow(DisplayWhen.Auto, true, true)]
    [DataRow(DisplayWhen.Auto, false, false)]
    public void IsShown_WhenAndTerminal_MatchesEza(DisplayWhen when, bool outputIsTerminal, bool expected)
    {
        bool shown = DisplayWhenChoice.IsShown(when, outputIsTerminal);

        Assert.AreEqual(expected, shown);
    }
}
