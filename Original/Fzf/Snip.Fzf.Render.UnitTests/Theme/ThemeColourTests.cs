using Snip.Fzf.Options.Typed.Theme;

namespace Snip.Fzf.Render.Theme;

/// <summary><see cref="ThemeColour"/> translates fzf 0.76.0's <c>ColorAttr</c> and <c>Attr.Merge</c> (src/tui/tui.go).</summary>
[TestClass]
public sealed class ThemeColourTests
{
    private const int Bold = (int)FzfTextAttributes.Bold;
    private const int Italic = (int)FzfTextAttributes.Italic;
    private const int Curly = (int)FzfTextAttributes.UnderlineCurly;
    private const int Double = (int)FzfTextAttributes.UnderlineDouble;

    [TestMethod]
    public void IsUndefined_OnlyBoldForce_IsTrue()
    {
        ThemeColour value = new(FzfColor.Undefined, ThemeColour.BoldForce);

        Assert.IsTrue(value.IsUndefined);
        Assert.IsFalse(value.IsAttributeDefined);
    }

    [TestMethod]
    public void IsUndefined_ColourSet_IsFalse()
    {
        ThemeColour value = new(FzfColor.Default, 0);

        Assert.IsFalse(value.IsUndefined);
    }

    [TestMethod]
    public void IsUndefined_AttributeSet_IsFalse()
    {
        ThemeColour value = new(FzfColor.Undefined, ThemeColour.Dim);

        Assert.IsFalse(value.IsUndefined);
    }

    [TestMethod]
    public void Overlay_UnsetOver_KeepsWhatIsUnder()
    {
        ThemeColour under = new(FzfColor.Ansi(3), Bold);

        ThemeColour result = ThemeColour.Overlay(under, ThemeColour.Undefined);

        Assert.AreEqual(under, result);
    }

    [TestMethod]
    public void Overlay_SetOver_ReplacesColourAndAttributes()
    {
        ThemeColour over = new(FzfColor.Ansi(4), Italic);

        ThemeColour result = ThemeColour.Overlay(new ThemeColour(FzfColor.Ansi(3), Bold), over);

        Assert.AreEqual(over, result);
    }

    [TestMethod]
    public void Merge_Attributes_CombinesThem()
    {
        ThemeColour result = new ThemeColour(FzfColor.Ansi(3), Bold).Merge(new ThemeColour(FzfColor.Undefined, Italic));

        Assert.AreEqual(new ThemeColour(FzfColor.Ansi(3), Bold | Italic), result);
    }

    [TestMethod]
    public void Merge_Unset_KeepsThisValue()
    {
        ThemeColour value = new(FzfColor.Ansi(3), Bold);

        ThemeColour result = value.Merge(ThemeColour.Undefined);

        Assert.AreEqual(value, result);
    }

    [TestMethod]
    public void MergeAttributes_Regular_KeepsOnlyBoldForceFromUnder()
    {
        int result = ThemeColour.MergeAttributes(Bold | ThemeColour.BoldForce, ThemeColour.Regular | Italic);

        Assert.AreEqual(Italic | ThemeColour.BoldForce, result);
    }

    [TestMethod]
    public void MergeAttributes_UnderRegular_DropsItsRegular()
    {
        int result = ThemeColour.MergeAttributes(ThemeColour.Regular | Bold, Italic);

        Assert.AreEqual(Bold | Italic, result);
    }

    [TestMethod]
    public void MergeAttributes_Underline_TakesTheNewUnderlineStyle()
    {
        int result = ThemeColour.MergeAttributes(ThemeColour.Underline | Curly, ThemeColour.Underline | Double);

        Assert.AreEqual(ThemeColour.Underline | Double, result);
    }
}
