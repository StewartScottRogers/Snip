using Snip.Eza.Render.Colours.Scale;

namespace Snip.Eza.Render.UnitTests.Colours.Scale;

// Measured on eza 0.23.5 on Windows: the gradient of --color-scale=size under each EZA_MIN_LUMINANCE value.
[TestClass]
public sealed class MinimumLuminanceTests
{
    [TestMethod]
    [DataRow("40", 0.4)]
    [DataRow("-100", -1.0)]
    [DataRow("100", 1.0)]
    [DataRow("0", 0.0)]
    [DataRow("-50", -0.5)]
    [DataRow("+60", 0.6)]
    [DataRow("060", 0.6)]
    [DataRow(null, 0.4)]
    [DataRow("", 0.4)]
    [DataRow("abc", 0.4)]
    [DataRow("150", 0.4)]
    [DataRow("-150", 0.4)]
    [DataRow("101", 0.4)]
    [DataRow("60.5", 0.4)]
    [DataRow(" 30", 0.4)]
    [DataRow("60 ", 0.4)]
    public void FromVariable_Value_GivesTheMeasuredLuminance(string? value, double expected)
    {
        double luminance = MinimumLuminance.FromVariable(value);

        Assert.AreEqual(expected, luminance, 1e-12);
    }
}
