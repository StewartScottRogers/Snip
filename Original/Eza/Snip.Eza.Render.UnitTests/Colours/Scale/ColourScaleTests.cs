using Snip.Eza.Render.Colours.Environment;
using Snip.Eza.Render.Colours.Scale;

namespace Snip.Eza.Render.UnitTests.Colours.Scale;

// Measured on eza 0.23.5 on Windows: eza -l --no-user --no-permissions --color=always with --color-scale and
// --color-scale-mode over files of 0, 1, 500, 1023, 1024, 5000, 99999, 1048576, 5000000 and 1073741824 bytes, and over files
// modified 1 second, 1 hour, 1, 7, 30, 365 and 3650 days ago.
[TestClass]
public sealed class ColourScaleTests
{
    private const string Escape = "\u001b";
    private const long Gibibyte = 1073741824;

    [TestMethod]
    [DataRow(0, 0L, "[38;2;0;104;0m")]
    [DataRow(0, 500L, "[38;2;0;104;0m")]
    [DataRow(1, 99999L, "[1;38;2;0;104;0m")]
    [DataRow(2, 5000000L, "[38;2;86;78;0m")]
    [DataRow(3, Gibibyte, "[38;2;255;173;146m")]
    public void SizeStyles_GradientOverTheListing_ShadesTheWholeCellByItsNumberKey(int magnitude, long size, string expected)
    {
        ColourScale scale = Scale(ColourScaleFields.Size, ColourScaleMode.Gradient, null);

        SizeCellStyles styles = scale.SizeStyles(magnitude, size, 0, Gibibyte);

        Assert.AreEqual(Escape + expected, styles.Number.Prefix);
        Assert.AreEqual(Escape + expected, styles.Unit.Prefix);
    }

    [TestMethod]
    [DataRow(500L, "[38;2;0;104;0m")]
    [DataRow(700L, "[38;2;0;118;0m")]
    [DataRow(900L, "[38;2;0;188;0m")]
    public void SizeStyles_GradientOverARangeNotStartingAtZero_TakesThePositionFromTheSmallest(long size, string expected)
    {
        ColourScale scale = Scale(ColourScaleFields.All, ColourScaleMode.Gradient, null);

        SizeCellStyles styles = scale.SizeStyles(0, size, 500, 1000);

        Assert.AreEqual(Escape + expected, styles.Number.Prefix);
    }

    [TestMethod]
    public void SizeStyles_GradientWhenEverySizeIsTheSame_TakesTheTopOfTheGradient()
    {
        ColourScale scale = Scale(ColourScaleFields.Size, ColourScaleMode.Gradient, null);

        SizeCellStyles styles = scale.SizeStyles(0, 500, 500, 500);

        Assert.AreEqual(Escape + "[38;2;99;255;91m", styles.Number.Prefix);
    }

    [TestMethod]
    [DataRow("sn=35", 0, "[38;2;138;0;140m")]
    [DataRow("sn=35", 1, "[38;2;138;0;140m")]
    [DataRow("nb=35:sn=36", 0, "[38;2;0;97;100m")]
    [DataRow("ub=36", 0, "[38;2;0;104;0m")]
    [DataRow("nb=1;4", 0, "[1;4m")]
    public void SizeStyles_GradientWithEzaColors_ShadesTheNumberKeyTheVariableSet(string ezaColors, int magnitude, string expected)
    {
        ColourScale scale = new(ColourScaleFields.Size, ColourScaleMode.Gradient, MinimumLuminance.Default, ColourScheme.Create(null, ezaColors, null));

        SizeCellStyles styles = scale.SizeStyles(magnitude, 0, 0, 1000);

        Assert.AreEqual(Escape + expected, styles.Number.Prefix);
        Assert.AreEqual(Escape + expected, styles.Unit.Prefix);
    }

    [TestMethod]
    [DataRow("-100", 900L, "[38;2;0;82;0m")]
    [DataRow("60", 0L, "[38;2;0;167;0m")]
    [DataRow("100", 0L, "[38;2;99;255;91m")]
    public void SizeStyles_GradientWithEzaMinLuminance_StartsFromThatLightness(string variable, long size, string expected)
    {
        ColourScale scale = new(ColourScaleFields.Size, ColourScaleMode.Gradient, MinimumLuminance.FromVariable(variable), ColourScheme.Create(null, null, null));

        SizeCellStyles styles = scale.SizeStyles(0, size, 0, 1000);

        Assert.AreEqual(Escape + expected, styles.Number.Prefix);
    }

    [TestMethod]
    [DataRow(null, 0, "[1;32m", "[32m")]
    [DataRow(null, 3, "[1;32m", "[32m")]
    [DataRow(null, 7, "[1;32m", "[32m")]
    [DataRow("nb=32", 0, "[32m", "[32m")]
    [DataRow("nb=35:ub=36:nk=34:uk=33", 0, "[35m", "[36m")]
    [DataRow("nb=35:ub=36:nk=34:uk=33", 1, "[34m", "[33m")]
    [DataRow("nk=35", 0, "[1;32m", "[32m")]
    [DataRow("nk=35", 1, "[35m", "[32m")]
    [DataRow("uk=36", 1, "[1;32m", "[36m")]
    [DataRow("sn=35:sb=36", 4, "[35m", "[36m")]
    [DataRow("reset:nb=35", 0, "[35m", "[32m")]
    public void SizeStyles_Fixed_TakesTheSizeKeysAVariableSetAndOtherwiseBoldGreenAndGreen(string? ezaColors, int magnitude, string number, string unit)
    {
        ColourScale scale = new(ColourScaleFields.Size, ColourScaleMode.Fixed, MinimumLuminance.Default, ColourScheme.Create(null, ezaColors, null));

        SizeCellStyles styles = scale.SizeStyles(magnitude, 0, 0, Gibibyte);

        Assert.AreEqual(Escape + number, styles.Number.Prefix);
        Assert.AreEqual(Escape + unit, styles.Unit.Prefix);
    }

    [TestMethod]
    [DataRow(0, "[32m")]
    [DataRow(1, "[1;32m")]
    [DataRow(2, "[33m")]
    [DataRow(3, "[31m")]
    public void SizeStyles_SizeNotScaled_GivesTheThemeStylesOfTheMagnitude(int magnitude, string expected)
    {
        ColourScale scale = Scale(ColourScaleFields.Age, ColourScaleMode.Gradient, null);

        SizeCellStyles styles = scale.SizeStyles(magnitude, 0, 0, Gibibyte);

        Assert.AreEqual(Escape + expected, styles.Number.Prefix);
        Assert.AreEqual(Escape + expected, styles.Unit.Prefix);
    }

    [TestMethod]
    public void SizeStyles_NegativeMagnitude_Throws()
    {
        ColourScale scale = Scale(ColourScaleFields.Size, ColourScaleMode.Gradient, null);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => scale.SizeStyles(-1, 0, 0, 1));
    }

    [TestMethod]
    [DataRow(null, 0L, "[38;2;8;0;240m")]
    [DataRow(null, 3285L, "[38;2;80;168;255m")]
    [DataRow(null, 3650L, "[38;2;142;239;255m")]
    [DataRow("da=31", 0L, "[38;2;173;0;0m")]
    [DataRow("da=31", 3285L, "[38;2;255;101;80m")]
    [DataRow("da=31", 3650L, "[38;2;255;173;146m")]
    public void DateStyle_AgeGradient_ShadesDaWithTheNewestBrightest(string? ezaColors, long day, string expected)
    {
        ColourScale scale = Scale(ColourScaleFields.Age, ColourScaleMode.Gradient, ezaColors);

        string prefix = scale.DateStyle(day, 0, 3650).Prefix;

        Assert.AreEqual(Escape + expected, prefix);
    }

    [TestMethod]
    public void DateStyle_GradientWhenEveryTimeIsTheSame_TakesTheTopOfTheGradient()
    {
        ColourScale scale = Scale(ColourScaleFields.All, ColourScaleMode.Gradient, null);

        string prefix = scale.DateStyle(5, 5, 5).Prefix;

        Assert.AreEqual(Escape + "[38;2;142;239;255m", prefix);
    }

    [TestMethod]
    [DataRow(ColourScaleFields.Age, ColourScaleMode.Fixed)]
    [DataRow(ColourScaleFields.All, ColourScaleMode.Fixed)]
    [DataRow(ColourScaleFields.Size, ColourScaleMode.Gradient)]
    [DataRow(ColourScaleFields.None, ColourScaleMode.Gradient)]
    public void DateStyle_AgeNotShaded_GivesDa(ColourScaleFields fields, ColourScaleMode mode)
    {
        ColourScale scale = Scale(fields, mode, null);

        string prefix = scale.DateStyle(0, 0, 3650).Prefix;

        Assert.AreEqual(Escape + "[34m", prefix);
    }

    [TestMethod]
    public void Constructor_NullScheme_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new ColourScale(ColourScaleFields.All, ColourScaleMode.Gradient, MinimumLuminance.Default, null!));
    }

    private static ColourScale Scale(ColourScaleFields fields, ColourScaleMode mode, string? ezaColors) =>
        new(fields, mode, MinimumLuminance.Default, ColourScheme.Create(null, ezaColors, null));
}
