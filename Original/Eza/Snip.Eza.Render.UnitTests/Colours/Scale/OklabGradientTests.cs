using Snip.Eza.Render.Colours.Environment;
using Snip.Eza.Render.Colours.Scale;
using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.UnitTests.Colours.Scale;

// Measured on eza 0.23.5 on Windows: eza -l --no-time --no-user --no-permissions --color=always --color-scale=size over files of
// 0 to 1000 bytes in steps of 100 (or 500 to 1000), with EZA_COLORS=nb=<colour> and EZA_MIN_LUMINANCE; the position of a file
// is its size's place in that range.
[TestClass]
public sealed class OklabGradientTests
{
    [TestMethod]
    [DataRow(0.0, "0;104;0")]
    [DataRow(0.1, "0;106;0")]
    [DataRow(0.2, "0;108;0")]
    [DataRow(0.3, "0;112;0")]
    [DataRow(0.4, "0;118;0")]
    [DataRow(0.5, "0;126;0")]
    [DataRow(0.6, "0;139;0")]
    [DataRow(0.7, "0;158;0")]
    [DataRow(0.8, "0;188;0")]
    [DataRow(0.9, "0;233;0")]
    [DataRow(1.0, "99;255;91")]
    public void Shade_GreenAtTheDefaultLuminance_GivesTheMeasuredColour(double position, string expected)
    {
        AnsiStyle shaded = OklabGradient.Shade(new AnsiStyle(AnsiAttributes.None, "32"), position, MinimumLuminance.Default);

        Assert.AreEqual("38;2;" + expected, shaded.Foreground);
    }

    [TestMethod]
    [DataRow(-1.0, 0.0, "0;11;0")]
    [DataRow(-1.0, 0.8, "0;11;0")]
    [DataRow(-1.0, 0.9, "0;82;0")]
    [DataRow(-0.5, 0.8, "0;33;0")]
    [DataRow(-0.5, 0.9, "0;134;0")]
    [DataRow(0.0, 0.0, "0;8;0")]
    [DataRow(0.0, 0.2, "0;7;0")]
    [DataRow(0.0, 0.5, "0;22;0")]
    [DataRow(0.0, 0.9, "0;188;0")]
    [DataRow(0.2, 0.0, "0;44;0")]
    [DataRow(0.2, 0.7, "0;114;0")]
    [DataRow(0.6, 0.0, "0;167;0")]
    [DataRow(0.6, 0.9, "4;255;3")]
    [DataRow(0.8, 0.0, "0;233;0")]
    [DataRow(0.8, 0.8, "35;255;31")]
    [DataRow(0.8, 0.9, "66;255;60")]
    [DataRow(1.0, 0.0, "99;255;91")]
    [DataRow(1.0, 0.5, "99;255;91")]
    public void Shade_GreenAtAnotherLuminance_GivesTheMeasuredColour(double minimumLuminance, double position, string expected)
    {
        AnsiStyle shaded = OklabGradient.Shade(new AnsiStyle(AnsiAttributes.None, "32"), position, minimumLuminance);

        Assert.AreEqual("38;2;" + expected, shaded.Foreground);
    }

    [TestMethod]
    [DataRow("31", 0.0, "173;0;0")]
    [DataRow("31", 0.2, "178;0;0")]
    [DataRow("31", 0.8, "255;41;29")]
    [DataRow("31", 0.9, "255;101;80")]
    [DataRow("31", 1.0, "255;173;146")]
    [DataRow("91", 0.0, "173;0;0")]
    [DataRow("92", 0.4, "0;118;0")]
    [DataRow("33", 0.0, "86;78;0")]
    [DataRow("93", 0.8, "160;156;0")]
    [DataRow("34", 0.0, "8;0;240")]
    [DataRow("94", 0.4, "0;4;255")]
    [DataRow("34", 0.9, "80;168;255")]
    [DataRow("34", 1.0, "142;239;255")]
    [DataRow("35", 0.0, "138;0;140")]
    [DataRow("35", 0.1, "140;0;142")]
    [DataRow("35", 0.7, "196;24;195")]
    [DataRow("35", 0.8, "227;67;225")]
    [DataRow("35", 0.9, "255;115;255")]
    [DataRow("95", 1.0, "255;183;255")]
    [DataRow("36", 0.0, "0;97;100")]
    [DataRow("96", 0.8, "0;177;178")]
    [DataRow("30", 0.0, "75;75;75")]
    [DataRow("37", 0.2, "78;78;78")]
    [DataRow("90", 0.0, "75;75;75")]
    [DataRow("97", 0.0, "75;75;75")]
    [DataRow("38;5;2", 0.0, "75;75;75")]
    [DataRow("38;5;9", 0.8, "149;149;149")]
    [DataRow("38;5;231", 0.0, "75;75;75")]
    [DataRow("38;2;0;0;0", 0.6, "105;105;105")]
    [DataRow("38;2;255;255;255", 0.0, "75;75;75")]
    [DataRow("38;2;128;0;128", 0.6, "175;0;176")]
    [DataRow("38;2;10;20;200", 0.0, "35;42;194")]
    [DataRow("38;2;10;20;200", 0.2, "38;47;199")]
    [DataRow("38;2;10;20;200", 0.4, "43;59;209")]
    [DataRow("38;2;10;20;200", 0.6, "58;82;232")]
    [DataRow("38;2;10;20;200", 0.8, "96;132;255")]
    public void Shade_AnotherForeground_GivesTheMeasuredColour(string foreground, double position, string expected)
    {
        AnsiStyle shaded = OklabGradient.Shade(new AnsiStyle(AnsiAttributes.None, foreground), position, MinimumLuminance.Default);

        Assert.AreEqual("38;2;" + expected, shaded.Foreground);
    }

    [TestMethod]
    public void Shade_StyleWithAttributesAndBackground_KeepsThemBeforeTheShadedForeground()
    {
        AnsiStyle style = ColourScheme.Create(null, "nb=1;33;44", null).Theme["nb"];

        AnsiStyle shaded = OklabGradient.Shade(style, 0, MinimumLuminance.Default);

        Assert.AreEqual("\u001b[1;44;38;2;86;78;0m", shaded.Prefix);
    }

    [TestMethod]
    public void Shade_StyleWithNoForeground_ReturnsItUnchanged()
    {
        AnsiStyle style = new(AnsiAttributes.Bold | AnsiAttributes.Underline);

        AnsiStyle shaded = OklabGradient.Shade(style, 0.5, MinimumLuminance.Default);

        Assert.AreSame(style, shaded);
    }

    [TestMethod]
    public void Shade_NullStyle_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => OklabGradient.Shade(null!, 0, MinimumLuminance.Default));
    }
}
