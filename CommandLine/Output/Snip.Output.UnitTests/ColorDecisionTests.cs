namespace Snip.Output.UnitTests;

[TestClass]
public sealed class ColorDecisionTests
{
    [TestMethod]
    [DataRow(ColorMode.Always, "1", false, true)]
    [DataRow(ColorMode.Never, null, true, false)]
    [DataRow(ColorMode.Auto, null, true, true)]
    [DataRow(ColorMode.Auto, "", true, true)]
    [DataRow(ColorMode.Auto, "1", true, false)]
    [DataRow(ColorMode.Auto, null, false, false)]
    public void ShouldColor_ModeEnvironmentAndTerminal_Decide(ColorMode mode, string? noColor, bool isTerminal, bool expected)
    {
        bool color = ColorDecision.ShouldColor(mode, name => name == "NO_COLOR" ? noColor : null, isTerminal);

        Assert.AreEqual(expected, color);
    }

    [TestMethod]
    public void ShouldColor_NullEnvironmentReader_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ColorDecision.ShouldColor(ColorMode.Auto, null!, true));
    }
}
