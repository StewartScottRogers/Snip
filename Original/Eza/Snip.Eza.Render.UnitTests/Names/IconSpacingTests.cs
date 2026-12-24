using Snip.Eza.Render.Names;

namespace Snip.Eza.Render.UnitTests.Names;

[TestClass]
public sealed class IconSpacingTests
{
    [TestMethod]
    [DataRow(null, 1u)]
    [DataRow("0", 0u)]
    [DataRow("3", 3u)]
    [DataRow("+2", 2u)]
    [DataRow("007", 7u)]
    [DataRow("4294967295", 4294967295u)]
    public void Resolve_ValidValue_ReturnsSpaces(string? value, uint expected)
    {
        IconSpacingResolution resolution = IconSpacing.Resolve("EZA_ICON_SPACING", value);

        Assert.AreEqual(new IconSpacingResolution(expected, null), resolution);
    }

    [TestMethod]
    [DataRow("x", "invalid digit found in string")]
    [DataRow("-1", "invalid digit found in string")]
    [DataRow("+", "invalid digit found in string")]
    [DataRow("1x", "invalid digit found in string")]
    [DataRow("", "cannot parse integer from empty string")]
    [DataRow("4294967296", "number too large to fit in target type")]
    [DataRow("99999999999", "number too large to fit in target type")]
    public void Resolve_InvalidValue_ExplainsItInSnipsOwnWords(string value, string reason)
    {
        IconSpacingResolution resolution = IconSpacing.Resolve("EZA_ICON_SPACING", value);

        Assert.AreEqual($"eza: set EZA_ICON_SPACING to the number of spaces to print after an icon, or unset it; its value \"{value}\" was refused: {reason}", resolution.Error);
        Assert.AreEqual(3, IconSpacing.InvalidValueExitCode);
    }

    [TestMethod]
    public void Resolve_InvalidValueOfTheExaVariable_NamesThatVariable()
    {
        IconSpacingResolution resolution = IconSpacing.Resolve("EXA_ICON_SPACING", "y");

        Assert.AreEqual("eza: set EXA_ICON_SPACING to the number of spaces to print after an icon, or unset it; its value \"y\" was refused: invalid digit found in string", resolution.Error);
    }
}
