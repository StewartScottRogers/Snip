using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Names.Links;

namespace Snip.Eza.Render.UnitTests.Names.Links;

[TestClass]
public sealed class LinkStylesTests
{
    [TestMethod]
    public void FromTheme_DefaultTheme_MatchesEzaDefaults()
    {
        LinkStyles styles = LinkStyles.FromTheme(EzaTheme.CreateDefault());

        Assert.AreEqual("\u001b[1;90m", styles.Arrow.Prefix);
        Assert.AreEqual("\u001b[31m", styles.BrokenArrow.Prefix);
        Assert.AreEqual("\u001b[36m", styles.TargetDirectory.Prefix);
        Assert.AreEqual("\u001b[4;31m", styles.BrokenTarget.Prefix);
    }

    [TestMethod]
    public void FromTheme_OverlayWithColour_AddsAttributesAndReplacesTheForeground()
    {
        EzaTheme theme = EzaTheme.CreateDefault();
        theme["or"] = new AnsiStyle(AnsiAttributes.Bold, "32");
        theme["bO"] = new AnsiStyle(AnsiAttributes.Underline, "35");

        LinkStyles styles = LinkStyles.FromTheme(theme);

        Assert.AreEqual("\u001b[1;32m", styles.BrokenArrow.Prefix);
        Assert.AreEqual("\u001b[1;4;35m", styles.BrokenTarget.Prefix);
    }

    // Measured on eza 0.23.5 (Linux x86_64) with EZA_COLORS="cc=1;35:or=33;44:bO=4" and "cc=0".
    [TestMethod]
    [DataRow(AnsiAttributes.Bold, "35", "\u001b[1;35m", "\u001b[1;4;35m")]
    [DataRow(AnsiAttributes.None, null, "", "\u001b[4m")]
    public void FromTheme_EscapeStyle_IsOverlaidInABrokenTarget(AnsiAttributes attributes, string? foreground, string escape, string brokenTargetEscape)
    {
        EzaTheme theme = EzaTheme.CreateDefault();
        theme["or"] = new AnsiStyle(AnsiAttributes.None, "33", "44");
        theme["cc"] = new AnsiStyle(attributes, foreground);

        LinkStyles styles = LinkStyles.FromTheme(theme);

        Assert.AreEqual(escape, styles.Escape.Prefix);
        Assert.AreEqual(brokenTargetEscape, styles.BrokenTargetEscape.Prefix);
    }

    [TestMethod]
    public void FromTheme_PlainOverlay_LeavesTheBrokenStyle()
    {
        EzaTheme theme = EzaTheme.CreateDefault();
        theme["bO"] = AnsiStyle.Plain;

        LinkStyles styles = LinkStyles.FromTheme(theme);

        Assert.AreEqual(new AnsiStyle(AnsiAttributes.None, "31"), styles.BrokenTarget);
    }

    [TestMethod]
    public void FromTheme_Backgrounds_OverlayWinsWhereItHasOne()
    {
        EzaTheme withOverlayBackground = EzaTheme.CreateDefault();
        withOverlayBackground["or"] = new AnsiStyle(AnsiAttributes.None, "31", "42");
        withOverlayBackground["bO"] = new AnsiStyle(AnsiAttributes.None, null, "41");
        EzaTheme withoutOverlayBackground = EzaTheme.CreateDefault();
        withoutOverlayBackground["or"] = new AnsiStyle(AnsiAttributes.None, "31", "42");

        AnsiStyle overlaid = LinkStyles.FromTheme(withOverlayBackground).BrokenTarget;
        AnsiStyle kept = LinkStyles.FromTheme(withoutOverlayBackground).BrokenTarget;

        Assert.AreEqual(new AnsiStyle(AnsiAttributes.None, "31", "41"), overlaid);
        Assert.AreEqual(new AnsiStyle(AnsiAttributes.Underline, "31", "42"), kept);
    }

    [TestMethod]
    public void Plain_EveryPart_IsPlain()
    {
        LinkStyles styles = LinkStyles.Plain;

        Assert.IsTrue(styles.Arrow.IsPlain && styles.BrokenArrow.IsPlain && styles.TargetDirectory.IsPlain && styles.BrokenTarget.IsPlain);
    }

    [TestMethod]
    public void FromTheme_NullTheme_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LinkStyles.FromTheme(null!));
    }
}
