using System.Collections.Generic;
using Snip.Fzf.Options.Typed.Theme;
using A = Snip.Fzf.Options.Typed.Theme.FzfTextAttributes;
using E = Snip.Fzf.Options.Typed.Theme.FzfThemeElement;

namespace Snip.Fzf.Options.Typed;

/// <summary>
/// <see cref="FzfTheme.From"/> rebuilds fzf 0.76.0's <c>Options.Theme</c> and <c>BaseTheme</c> from every
/// <c>--color</c>, <c>--no-color</c>, <c>+2</c> and <c>--style</c>, translating <c>parseTheme</c> and the
/// themes of <c>src/tui/tui.go</c>. Measured on the pinned fzf 0.76.0: neither <c>NO_COLOR</c> nor
/// <c>--no-color</c> stops <c>--color</c> being checked (<c>NO_COLOR=1 fzf --color=fg:zzz</c> and
/// <c>fzf --no-color --color=fg:zzz</c> both fail with <c>invalid color specification: fg:zzz</c>, exit 2).
/// The colours themselves show only on a screen, so they are taken from the source.
/// </summary>
[TestClass]
public sealed class ThemeTypedTests
{
    private static FzfTheme ThemeOf(params string[] arguments) => ThemeWithNoColor(null, arguments);

    private static FzfTheme ThemeWithNoColor(string? noColor, params string[] arguments)
    {
        FzfOptionsParseResult result = FzfOptionsParser.Parse(
            arguments, _ => null, path => throw new AssertFailedException(path), _ => false);
        Assert.IsNull(result.ErrorMessage);
        Dictionary<string, string> environment = noColor is null ? [] : new() { [FzfTheme.NoColorVariable] = noColor };
        return FzfTheme.From(result.Options!, name => environment.GetValueOrDefault(name));
    }

    private static FzfColorAttribute Ansi(int index, A attributes = A.None) => new(FzfColor.Ansi(index), attributes);

    [TestMethod]
    public void From_NoColorOption_IsTheEmptyThemeOverTheTerminalDefault()
    {
        FzfTheme theme = ThemeOf("--prompt=> ");

        Assert.IsNull(theme.BaseTheme);
        Assert.AreSame(FzfColorTheme.Empty, theme.Theme);
        Assert.IsTrue(theme.Theme.Colored);
        Assert.AreEqual(FzfColorAttribute.Undefined, theme.Theme[E.Fg]);
        Assert.AreSame(FzfColorTheme.Dark256, theme.BaseThemeOr(FzfColorTheme.ForColorDepth(256)));
    }

    [TestMethod]
    public void From_Dark_PinsDark256()
    {
        FzfTheme theme = ThemeOf("--color=dark");

        Assert.AreSame(FzfColorTheme.Dark256, theme.BaseTheme);
        Assert.AreSame(FzfColorTheme.Dark256, theme.BaseThemeOr(FzfColorTheme.Default16));
        FzfColorTheme dark = theme.Theme;
        Assert.AreEqual(FzfColorAttribute.DefaultColor, dark[E.Input]);
        Assert.AreEqual(FzfColorAttribute.DefaultColor, dark[E.Fg]);
        Assert.AreEqual(FzfColorAttribute.DefaultColor, dark[E.Bg]);
        Assert.AreEqual(Ansi(236), dark[E.CurrentBg]);
        Assert.AreEqual(Ansi(110), dark[E.Prompt]);
        Assert.AreEqual(Ansi(108), dark[E.Highlight]);
        Assert.AreEqual(Ansi(254), dark[E.CurrentFg]);
        Assert.AreEqual(Ansi(151), dark[E.CurrentHighlight]);
        Assert.AreEqual(Ansi(148), dark[E.Spinner]);
        Assert.AreEqual(Ansi(144), dark[E.Info]);
        Assert.AreEqual(Ansi(161), dark[E.Pointer]);
        Assert.AreEqual(Ansi(168), dark[E.Marker]);
        Assert.AreEqual(Ansi(109), dark[E.Header]);
        Assert.AreEqual(Ansi(109), dark[E.Footer]);
        Assert.AreEqual(Ansi(59), dark[E.Border]);
        Assert.AreEqual(Ansi(145), dark[E.Label]);
        Assert.AreEqual(FzfColorAttribute.Undefined, dark[E.Gutter]);
        Assert.IsTrue(dark.Colored);
    }

    [TestMethod]
    public void From_Light_PinsLight256()
    {
        FzfColorTheme light = ThemeOf("--color=light").Theme;

        Assert.AreSame(FzfColorTheme.Light256, light);
        Assert.AreEqual(FzfColorAttribute.DefaultColor, light[E.Fg]);
        Assert.AreEqual(Ansi(251), light[E.CurrentBg]);
        Assert.AreEqual(Ansi(25), light[E.Prompt]);
        Assert.AreEqual(Ansi(66), light[E.Highlight]);
        Assert.AreEqual(Ansi(237), light[E.CurrentFg]);
        Assert.AreEqual(Ansi(23), light[E.CurrentHighlight]);
        Assert.AreEqual(Ansi(65), light[E.Spinner]);
        Assert.AreEqual(Ansi(101), light[E.Info]);
        Assert.AreEqual(Ansi(161), light[E.Pointer]);
        Assert.AreEqual(Ansi(168), light[E.Marker]);
        Assert.AreEqual(Ansi(31), light[E.Header]);
        Assert.AreEqual(Ansi(31), light[E.Footer]);
        Assert.AreEqual(Ansi(145), light[E.Border]);
        Assert.AreEqual(Ansi(59), light[E.Label]);
    }

    [TestMethod]
    [DataRow("16")]
    [DataRow("base16")]
    public void From_Sixteen_PinsDefault16(string scheme)
    {
        FzfTheme theme = ThemeOf($"--color={scheme}");

        Assert.AreSame(FzfColorTheme.Default16, theme.BaseTheme);
        FzfColorTheme sixteen = theme.Theme;
        Assert.AreEqual(FzfColorAttribute.DefaultColor, sixteen[E.Fg]);
        Assert.AreEqual(Ansi(8), sixteen[E.CurrentBg]);
        Assert.AreEqual(Ansi(4), sixteen[E.Prompt]);
        Assert.AreEqual(Ansi(2), sixteen[E.Highlight]);
        Assert.AreEqual(Ansi(15), sixteen[E.CurrentFg]);
        Assert.AreEqual(Ansi(10), sixteen[E.CurrentHighlight]);
        Assert.AreEqual(Ansi(2), sixteen[E.Spinner]);
        Assert.AreEqual(Ansi(3), sixteen[E.Info]);
        Assert.AreEqual(Ansi(1), sixteen[E.Pointer]);
        Assert.AreEqual(Ansi(5), sixteen[E.Marker]);
        Assert.AreEqual(Ansi(6), sixteen[E.Header]);
        Assert.AreEqual(Ansi(6), sixteen[E.Footer]);
        Assert.AreEqual(FzfColorAttribute.Undefined, sixteen[E.Border]);
        Assert.AreEqual(FzfColorAttribute.DefaultColor, sixteen[E.Label]);
    }

    [TestMethod]
    [DataRow("bw")]
    [DataRow("no")]
    public void From_Bw_PinsTheUncolouredTheme(string scheme)
    {
        FzfTheme theme = ThemeOf($"--color={scheme}");

        Assert.AreSame(FzfColorTheme.NoColor, theme.BaseTheme);
        FzfColorTheme bw = theme.Theme;
        Assert.IsFalse(bw.Colored);
        foreach (E root in new[] { E.Input, E.Fg, E.Bg, E.CurrentBg, E.Prompt, E.Highlight, E.Spinner, E.Info, E.Pointer, E.Marker, E.Header, E.Footer, E.Label })
        {
            Assert.AreEqual(FzfColorAttribute.DefaultColor, bw[root], root.ToString());
        }

        Assert.AreEqual(FzfColorAttribute.Undefined, bw[E.CurrentFg]);
        Assert.AreEqual(FzfColorAttribute.Undefined, bw[E.Border]);
    }

    [TestMethod]
    public void From_ElementsOverTheDefault_SetsColourAndAttributes()
    {
        FzfTheme theme = ThemeOf("--color=fg:1,bg:#102030:bold");

        Assert.IsNull(theme.BaseTheme);
        Assert.AreEqual(Ansi(1), theme.Theme[E.Fg]);
        Assert.AreEqual(new FzfColorAttribute(FzfColor.Rgb(0x102030), A.Bold), theme.Theme[E.Bg]);
        Assert.AreEqual(FzfColorKind.Rgb, theme.Theme[E.Bg].Color.Kind);
        Assert.AreEqual(0x102030, theme.Theme[E.Bg].Color.Value);
        Assert.AreEqual(FzfColorAttribute.Undefined, theme.Theme[E.Highlight]);
    }

    [TestMethod]
    public void From_TwoColorOptions_MergeInOrder()
    {
        FzfTheme theme = ThemeOf("--color=fg:1,hl:2", "--color", "fg:bold hl:3");

        Assert.AreEqual(Ansi(1, A.Bold), theme.Theme[E.Fg]);
        Assert.AreEqual(Ansi(3), theme.Theme[E.Highlight]);
    }

    [TestMethod]
    public void From_ElementsAfterABaseScheme_MergeOntoIt()
    {
        FzfTheme theme = ThemeOf("--color=light", "--color=prompt:3,dark,fg:5");

        Assert.AreSame(FzfColorTheme.Dark256, theme.BaseTheme);
        Assert.AreEqual(Ansi(5), theme.Theme[E.Fg]);
        Assert.AreEqual(Ansi(110), theme.Theme[E.Prompt]);
    }

    [TestMethod]
    public void From_ColorWithoutValue_EmptiesTheThemeAndKeepsTheBase()
    {
        FzfTheme theme = ThemeOf("--color=dark,fg:1", "--color", "--color=");

        Assert.AreSame(FzfColorTheme.Dark256, theme.BaseTheme);
        Assert.AreSame(FzfColorTheme.Empty, theme.Theme);
    }

    [TestMethod]
    [DataRow("1")]
    [DataRow("yes")]
    public void From_NoColorVariable_StartsUncoloured(string value)
    {
        FzfTheme theme = ThemeWithNoColor(value, "--color=fg:2");

        Assert.AreSame(FzfColorTheme.NoColor, theme.BaseTheme);
        Assert.IsFalse(theme.Theme.Colored);
        Assert.AreEqual(Ansi(2), theme.Theme[E.Fg]);
        Assert.AreEqual(FzfColorAttribute.DefaultColor, theme.Theme[E.Prompt]);
    }

    [TestMethod]
    public void From_EmptyNoColorVariable_IsIgnored()
    {
        FzfTheme theme = ThemeWithNoColor(string.Empty);

        Assert.IsNull(theme.BaseTheme);
        Assert.AreSame(FzfColorTheme.Empty, theme.Theme);
    }

    [TestMethod]
    [DataRow("--no-color")]
    [DataRow("+c")]
    public void From_NoColorAfterColor_TurnsColourOff(string noColor)
    {
        FzfTheme theme = ThemeOf("--color=dark,fg:1", noColor);

        Assert.AreSame(FzfColorTheme.NoColor, theme.BaseTheme);
        Assert.AreSame(FzfColorTheme.NoColor, theme.Theme);
    }

    [TestMethod]
    public void From_ColorAfterNoColor_MergesOntoNoColour()
    {
        FzfTheme theme = ThemeOf("--no-color", "--color=fg:1");

        Assert.AreSame(FzfColorTheme.NoColor, theme.BaseTheme);
        Assert.IsFalse(theme.Theme.Colored);
        Assert.AreEqual(Ansi(1), theme.Theme[E.Fg]);
    }

    [TestMethod]
    public void From_Plus2_ReplacesTheThemeWithDefault16AndKeepsTheBase()
    {
        FzfTheme after = ThemeOf("--color=light,fg:1", "+2");
        FzfTheme before = ThemeOf("+2", "--color=fg:1");

        Assert.AreSame(FzfColorTheme.Light256, after.BaseTheme);
        Assert.AreSame(FzfColorTheme.Default16, after.Theme);
        Assert.IsNull(before.BaseTheme);
        Assert.AreEqual(Ansi(1), before.Theme[E.Fg]);
        Assert.AreEqual(Ansi(4), before.Theme[E.Prompt]);
    }

    [TestMethod]
    [DataRow("default")]
    [DataRow("minimal")]
    [DataRow("full:double")]
    public void From_StyleAfterGutterColour_UnsetsTheGutter(string preset)
    {
        FzfTheme after = ThemeOf("--color=gutter:1,fg:2", $"--style={preset}");
        FzfTheme before = ThemeOf($"--style={preset}", "--color=gutter:1");

        Assert.AreEqual(FzfColorAttribute.Undefined, after.Theme[E.Gutter]);
        Assert.AreEqual(Ansi(2), after.Theme[E.Fg]);
        Assert.AreEqual(Ansi(1), before.Theme[E.Gutter]);
    }

    [TestMethod]
    [DataRow("bold", A.Bold)]
    [DataRow("strong", A.Bold)]
    [DataRow("dim", A.Dim)]
    [DataRow("strip", A.Strip)]
    [DataRow("italic", A.Italic)]
    [DataRow("underline", A.Underline)]
    [DataRow("underline-double", A.Underline | A.UnderlineDouble)]
    [DataRow("underline-curly", A.Underline | A.UnderlineCurly)]
    [DataRow("underline-dotted", A.Underline | A.UnderlineDotted)]
    [DataRow("underline-dashed", A.Underline | A.UnderlineDashed)]
    [DataRow("blink", A.Blink)]
    [DataRow("reverse", A.Reverse)]
    [DataRow("strikethrough", A.StrikeThrough)]
    [DataRow("regular", A.Regular)]
    [DataRow("bold:regular", A.Regular)]
    [DataRow("regular:bold", A.Regular | A.Bold)]
    [DataRow("bold:dim:italic", A.Bold | A.Dim | A.Italic)]
    [DataRow("underline-double:underline-curly", A.Underline | A.UnderlineDotted)]
    [DataRow("", A.None)]
    public void From_Attributes_AreCombinedAsFzfDoes(string attributes, A expected)
    {
        FzfColorAttribute pointer = ThemeOf($"--color=pointer:{attributes}").Theme[E.Pointer];

        Assert.AreEqual(expected, pointer.Attributes);
        Assert.AreEqual(FzfColor.Undefined, pointer.Color);
        Assert.IsFalse(pointer.Color.IsDefined);
    }

    [TestMethod]
    [DataRow("black", 0)]
    [DataRow("red", 1)]
    [DataRow("green", 2)]
    [DataRow("yellow", 3)]
    [DataRow("blue", 4)]
    [DataRow("magenta", 5)]
    [DataRow("cyan", 6)]
    [DataRow("white", 7)]
    [DataRow("bright-black", 8)]
    [DataRow("gray", 8)]
    [DataRow("grey", 8)]
    [DataRow("bright-red", 9)]
    [DataRow("bright-green", 10)]
    [DataRow("bright-yellow", 11)]
    [DataRow("bright-blue", 12)]
    [DataRow("bright-magenta", 13)]
    [DataRow("bright-cyan", 14)]
    [DataRow("bright-white", 15)]
    [DataRow("0", 0)]
    [DataRow("+17", 17)]
    [DataRow("255", 255)]
    public void From_AnsiColours_AreTheirIndex(string color, int index)
    {
        FzfColorAttribute fg = ThemeOf($"--color=FG:{color.ToUpperInvariant()}").Theme[E.Fg];

        Assert.AreEqual(Ansi(index), fg);
        Assert.AreEqual(FzfColorKind.Ansi, fg.Color.Kind);
        Assert.IsTrue(fg.Color.IsDefined);
    }

    [TestMethod]
    public void From_MinusOne_IsTheTerminalDefault()
    {
        FzfColorAttribute fg = ThemeOf("--color=dark,fg:#AbCdEf,fg:-1:italic").Theme[E.Fg];

        Assert.AreEqual(new FzfColorAttribute(FzfColor.Default, A.Italic), fg);
        Assert.AreEqual(FzfColorKind.Default, fg.Color.Kind);
    }

    [TestMethod]
    [DataRow("query", E.Input)]
    [DataRow("input", E.Input)]
    [DataRow("input-fg", E.Input)]
    [DataRow("ghost", E.Ghost)]
    [DataRow("disabled", E.Disabled)]
    [DataRow("fg", E.Fg)]
    [DataRow("bg", E.Bg)]
    [DataRow("list-fg", E.ListFg)]
    [DataRow("list-bg", E.ListBg)]
    [DataRow("preview-fg", E.PreviewFg)]
    [DataRow("preview-bg", E.PreviewBg)]
    [DataRow("current-fg", E.CurrentFg)]
    [DataRow("fg+", E.CurrentFg)]
    [DataRow("current-bg", E.CurrentBg)]
    [DataRow("bg+", E.CurrentBg)]
    [DataRow("alt-bg", E.AltBg)]
    [DataRow("selected-fg", E.SelectedFg)]
    [DataRow("selected-bg", E.SelectedBg)]
    [DataRow("nomatch", E.Nomatch)]
    [DataRow("gutter", E.Gutter)]
    [DataRow("alt-gutter", E.AltGutter)]
    [DataRow("hl", E.Highlight)]
    [DataRow("current-hl", E.CurrentHighlight)]
    [DataRow("hl+", E.CurrentHighlight)]
    [DataRow("selected-hl", E.SelectedHighlight)]
    [DataRow("border", E.Border)]
    [DataRow("preview-border", E.PreviewBorder)]
    [DataRow("separator", E.Separator)]
    [DataRow("scrollbar", E.Scrollbar)]
    [DataRow("preview-scrollbar", E.PreviewScrollbar)]
    [DataRow("label", E.Label)]
    [DataRow("list-label", E.ListLabel)]
    [DataRow("list-border", E.ListBorder)]
    [DataRow("preview-label", E.PreviewLabel)]
    [DataRow("prompt", E.Prompt)]
    [DataRow("input-bg", E.InputBg)]
    [DataRow("input-border", E.InputBorder)]
    [DataRow("input-label", E.InputLabel)]
    [DataRow("header-border", E.HeaderBorder)]
    [DataRow("header-label", E.HeaderLabel)]
    [DataRow("footer-border", E.FooterBorder)]
    [DataRow("footer-label", E.FooterLabel)]
    [DataRow("spinner", E.Spinner)]
    [DataRow("info", E.Info)]
    [DataRow("pointer", E.Pointer)]
    [DataRow("marker", E.Marker)]
    [DataRow("header", E.Header)]
    [DataRow("header-fg", E.Header)]
    [DataRow("header-bg", E.HeaderBg)]
    [DataRow("footer", E.Footer)]
    [DataRow("footer-fg", E.Footer)]
    [DataRow("footer-bg", E.FooterBg)]
    [DataRow("gap-line", E.GapLine)]
    public void From_ElementName_SetsItsElement(string name, E element)
    {
        FzfColorTheme theme = ThemeOf($"--color={name}:#000001:underline").Theme;

        Assert.AreEqual(new FzfColorAttribute(FzfColor.Rgb(1), A.Underline), theme[element]);
    }

    [TestMethod]
    public void From_NthElement_SetsItsAttributesWithoutAColor()
    {
        // fzf refuses a colour for nth.
        FzfColorTheme theme = ThemeOf("--color=nth:underline").Theme;

        Assert.AreEqual(new FzfColorAttribute(FzfColor.Undefined, A.Underline), theme[E.Nth]);
    }

    [TestMethod]
    [DataRow(256, true)]
    [DataRow(16777216, true)]
    [DataRow(255, false)]
    [DataRow(8, false)]
    public void ForColorDepth_PicksDark256FromTwoHundredFiftySixColours(int colors, bool dark)
    {
        FzfColorTheme theme = FzfColorTheme.ForColorDepth(colors);

        Assert.AreSame(dark ? FzfColorTheme.Dark256 : FzfColorTheme.Default16, theme);
    }

    [TestMethod]
    public void With_LeavesTheOriginalUnchanged()
    {
        FzfColorTheme changed = FzfColorTheme.Dark256.With(E.Fg, Ansi(9));

        Assert.AreEqual(Ansi(9), changed[E.Fg]);
        Assert.AreEqual(FzfColorAttribute.DefaultColor, FzfColorTheme.Dark256[E.Fg]);
        Assert.IsTrue(changed.Colored);
    }

    [TestMethod]
    [DataRow("invalid color specification: fg:zzz", "--color=fg:zzz")]
    [DataRow("invalid color specification: fg:zzz", "--no-color", "--color=fg:zzz")]
    [DataRow("invalid color specification: bad:2", "--color=bw,fg:1,bad:2")]
    public void Parse_BadSpecification_FailsEvenWithoutColour(string message, params string[] arguments)
    {
        FzfOptionsParseResult result = FzfOptionsParser.Parse(
            arguments, name => name == FzfTheme.NoColorVariable ? "1" : null, path => throw new AssertFailedException(path), _ => false);

        Assert.AreEqual(message, result.ErrorMessage);
    }
}
