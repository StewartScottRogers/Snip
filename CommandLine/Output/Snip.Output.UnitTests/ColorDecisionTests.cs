namespace Snip.Output.UnitTests;

[TestClass]
public sealed class ColorDecisionTests
{
    [TestMethod]
    [DataRow(null, true, true)]
    [DataRow(null, false, false)]
    [DataRow("1", true, false)]
    [DataRow("", true, false)]
    public void UseColor_Auto_ColoursOnlyOnATerminalWithoutNoColor(string? noColor, bool terminal, bool expected)
    {
        ColorDecision decision = new(name => name == ColorDecision.NoColorVariable ? noColor : "set", () => terminal);

        bool useColor = decision.UseColor(ColorChoice.Auto);

        Assert.AreEqual(expected, useColor);
    }

    [TestMethod]
    [DataRow(null, false)]
    [DataRow("1", true)]
    public void UseColor_Always_ColoursWhateverTheEnvironment(string? noColor, bool terminal)
    {
        ColorDecision decision = new(_ => noColor, () => terminal);

        bool useColor = decision.UseColor(ColorChoice.Always);

        Assert.IsTrue(useColor);
    }

    [TestMethod]
    public void UseColor_Never_DoesNotColourOnATerminal()
    {
        ColorDecision decision = new(_ => null, () => true);

        bool useColor = decision.UseColor(ColorChoice.Never);

        Assert.IsFalse(useColor);
    }
}
