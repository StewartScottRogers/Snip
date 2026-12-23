using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Theme;

namespace Snip.Fzf.Render.Preview;

/// <summary><see cref="FzfPreviewSettings.From"/>: the options fzf 0.76.0's <c>NewTerminal</c> reads for the preview.</summary>
[TestClass]
public sealed class FzfPreviewSettingsTests
{
    [TestMethod]
    public void From_NoOptions_GivesFzfsDefaults()
    {
        FzfPreviewSettings settings = From();

        Assert.AreEqual(FzfPreviewSettings.Default, settings);
        Assert.AreEqual("↳ ", settings.WrapSign);
        Assert.AreEqual("│", settings.Scrollbar);
    }

    [TestMethod]
    public void From_NoUnicode_GivesAsciiSigns()
    {
        FzfPreviewSettings settings = From("--no-unicode");

        Assert.IsFalse(settings.Unicode);
        Assert.AreEqual("> ", settings.WrapSign);
        Assert.AreEqual("|", settings.Scrollbar);
        Assert.AreEqual("..", settings.Ellipsis);
        Assert.IsTrue(From("--no-unicode", "--unicode").Unicode);
    }

    [TestMethod]
    public void From_LabelTabstopAndEllipsis_AreTaken()
    {
        FzfPreviewSettings settings = From("--preview-label=L", "--preview-label-pos=-2:bottom", "--tabstop=4", "--ellipsis=~");

        Assert.AreEqual("L", settings.Label);
        Assert.AreEqual(new FzfLabelPosition(-2, true), settings.LabelPosition);
        Assert.AreEqual(4, settings.Tabstop);
        Assert.AreEqual("~", settings.Ellipsis);
    }

    [TestMethod]
    public void From_WrapSigns_PrefersThePreviewsAndExpandsTabs()
    {
        Assert.AreEqual("A", From("--wrap-sign=A").WrapSign);
        Assert.AreEqual("B", From("--wrap-sign=A", "--preview-wrap-sign=B").WrapSign);
        Assert.AreEqual("a   ", From("--wrap-sign=a\t", "--tabstop=4").WrapSign);
        Assert.AreEqual(4, From("--wrap-sign=a\t", "--tabstop=4").WrapSignWidth);
    }

    [TestMethod]
    [DataRow("--scrollbar=x", "x")]
    [DataRow("--scrollbar=xy", "y")]
    [DataRow("--no-scrollbar", "")]
    [DataRow("--scrollbar", "│")]
    [DataRow("--no-scrollbar --scrollbar", "│")]
    [DataRow("--no-unicode --no-scrollbar --scrollbar", "|")]
    [DataRow("--style=minimal", "")]
    [DataRow("--scrollbar=xy --style=minimal", "")]
    [DataRow("--scrollbar=xy --style=full", "│")]
    [DataRow("--no-scrollbar --style=default", "│")]
    [DataRow("--style=minimal --scrollbar=xy", "y")]
    public void From_Scrollbar_TakesThePreviewsCharacter(string arguments, string expected) =>
        Assert.AreEqual(expected, From(arguments.Split(' ')).Scrollbar);

    [TestMethod]
    public void From_NoColorVariable_TurnsColoursOff() =>
        Assert.IsFalse(FzfPreviewSettings.From(FzfStylesMeasured.OptionsOf(), name => name == FzfTheme.NoColorVariable ? "1" : null).Colored);

    private static FzfPreviewSettings From(params string[] arguments) => FzfPreviewSettings.From(FzfStylesMeasured.OptionsOf(arguments), _ => null);
}
