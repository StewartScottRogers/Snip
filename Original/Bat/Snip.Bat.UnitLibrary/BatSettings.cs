using Snip.Bat.ColourSchemes;
using Snip.Bat.Decorations.Style;
using Snip.Bat.Options;
using Snip.Bat.Pager;
using Snip.Bat.Paging.Content;
using Snip.Bat.Paging.Ranges;
using Snip.Bat.Syntax.Selection.Mapping;
using Snip.Bat.Themes.Engine;
using Snip.Bat.Themes.Selection;

namespace Snip.Bat;

/// <summary>bat's <c>Config</c> for one run with standard output not a terminal, translated from
/// <c>App::config</c> and <c>App::style_components</c> (src/bin/bat/app.rs).</summary>
internal sealed record BatSettings
{
    private const int DefaultDiffContext = 2;
    private const StyleComponent DiffComponents = StyleComponent.Changes | StyleComponent.Snip;

    private BatSettings()
    {
    }

    /// <summary>Gets a value indicating whether colour is on (<c>-f</c> or <c>--color=always</c>).</summary>
    public bool Coloured { get; private init; }

    /// <summary>Gets a value indicating whether colours are 24-bit rather than 8-bit (<c>COLORTERM</c>).</summary>
    public bool TrueColour { get; private init; }

    /// <summary>Gets a value indicating whether italic text is written as such (<c>--italic-text=always</c>).</summary>
    public bool ItalicText { get; private init; }

    /// <summary>Gets a value indicating whether bat loops its input through undecorated (its SimplePrinter).</summary>
    public bool LoopThrough { get; private init; }

    /// <summary>Gets the style components drawn.</summary>
    public StyleComponent Components { get; init; }

    /// <summary>Gets the width decorations and wrapping are laid out to.</summary>
    public int TerminalWidth { get; private init; }

    /// <summary>Gets how long lines are laid out.</summary>
    public WrappingMode Wrapping { get; private init; }

    /// <summary>Gets the content options of each line.</summary>
    public ContentOptions Content { get; private init; } = new();

    /// <summary>Gets the <c>--strip-ansi</c> mode.</summary>
    public StripAnsiMode StripAnsi { get; private init; }

    /// <summary>Gets the <c>-l</c> value, or <c>show-nonprintable</c> under <c>-A</c>, or <see langword="null"/>.</summary>
    public string? Language { get; init; }

    /// <summary>Gets the <c>--fallback-syntax</c> value, or <see langword="null"/>.</summary>
    public string? FallbackSyntax { get; private init; }

    /// <summary>Gets the syntax mapping rules and ignored suffixes.</summary>
    public SyntaxMapping Mapping { get; private init; } = null!;

    /// <summary>Gets the lines <c>-r</c> selects; unused under <c>--diff</c>.</summary>
    public LineRanges Ranges { get; private init; } = LineRanges.All;

    /// <summary>Gets the lines <c>-H</c> marks, which shows in colour only.</summary>
    public HighlightedLineRanges HighlightedLines { get; private init; } = HighlightedLineRanges.None;

    /// <summary>Gets the <c>--diff-context</c> value when <c>--diff</c> is on, else <see langword="null"/>.</summary>
    public int? DiffContext { get; private init; }

    /// <summary>Gets the most empty lines in a row printed (<c>-s</c>), or <see langword="null"/>.</summary>
    public ulong? SqueezeLimit { get; private init; }

    /// <summary>Gets a value indicating whether <c>-b</c> leaves empty lines unnumbered.</summary>
    public bool NumberNonblank { get; private init; }

    /// <summary>Gets a value indicating whether <c>-E</c> prints nothing for an empty input.</summary>
    public bool QuietEmpty { get; private init; }

    /// <summary>Gets what the options say about paging.</summary>
    public BatPaging Paging { get; private init; } = null!;

    /// <summary>Gets the chosen theme's name.</summary>
    public string ThemeName { get; init; } = ThemeSelector.DefaultDarkTheme;

    /// <summary>The settings bat prints its own help with: plain, and in colour always 24-bit.</summary>
    /// <param name="themeName">The chosen theme's name.</param>
    /// <param name="options">The parsed options; bat reads <c>--color</c> here, not <c>-f</c>.</param>
    /// <returns>The settings.</returns>
    public static BatSettings ForHelp(string themeName, BatOptions options) => new()
    {
        Coloured = options.Color == BatWhen.Always,
        TrueColour = options.Color == BatWhen.Always,
        TerminalWidth = Decorations.Style.TerminalWidth.WithoutConsole,
        Wrapping = WrappingMode.Never,
        Content = new ContentOptions(TabWidth: 0),
        Language = options.Color == BatWhen.Always ? "help" : null,
        Mapping = SyntaxMapping.FromOptions([], [], [], false),
        ThemeName = themeName,
        Paging = BatPaging.ForHelp(options),
    };

    /// <summary>Resolves the settings.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="system">The environment.</param>
    /// <param name="themes">Chooses the theme.</param>
    /// <param name="error">Standard error, for bat's warnings.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="BatErrorException">A <c>--map-syntax</c>, <c>-r</c> or <c>-H</c> value is refused.</exception>
    public static BatSettings Resolve(BatOptions options, BatSystem system, BatThemeChoice themes, TextWriter error)
    {
        StyleComponent components = ResolveComponents(options, error);
        bool plain = components == StyleComponent.None;
        SyntaxMapping mapping = ResolveMapping(options, system);
        int? givenWidth = GivenTerminalWidth(options.TerminalWidth);
        string themeName = themes.SelectName(options, isThemeUsed: !LoopsThrough(options));
        return new BatSettings
        {
            Coloured = IsColoured(options),
            TrueColour = TrueColourDetection.IsTrueColour(system.ReadVariable("COLORTERM")),
            ItalicText = options.ItalicText == true,
            LoopThrough = LoopsThrough(options),
            Components = components,
            TerminalWidth = givenWidth ?? Decorations.Style.TerminalWidth.WithoutConsole,
            Wrapping = ResolveWrapping(options, givenWidth is not null),
            Content = ResolveContent(options, plain),
            StripAnsi = ResolveStripAnsi(options.StripAnsi),
            Language = options.Language ?? (options.ShowAll ? "show-nonprintable" : null),
            FallbackSyntax = options.FallbackSyntax,
            Mapping = mapping,
            ThemeName = themeName,
            DiffContext = ResolveDiffContext(options),
            Ranges = options.Diff ? LineRanges.All : ParseRanges(options.LineRanges),
            HighlightedLines = ParseHighlightedLines(options.HighlightLines),
            SqueezeLimit = options.SqueezeBlank ? options.SqueezeLimit ?? 1 : null,
            NumberNonblank = options.NumberNonblank,
            QuietEmpty = options.QuietEmpty,
            Paging = BatPaging.ForInputs(options),
        };
    }

    // bat loops input through unless something asks for decorations or colour, or -n or -b asks for numbers.
    private static bool LoopsThrough(BatOptions options) =>
        !(IsColoured(options) || options.Decorations == BatWhen.Always || options.Number || options.NumberNonblank);

    private static bool IsColoured(BatOptions options) => options.ForceColorization || options.Color == BatWhen.Always;

    private static int? ResolveDiffContext(BatOptions options) =>
        options.Diff ? (int)Math.Min(options.DiffContext ?? DefaultDiffContext, int.MaxValue) : null;

    private static HighlightedLineRanges ParseHighlightedLines(IList<string> values) =>
        HighlightedLineRanges.TryParse([.. values], out HighlightedLineRanges marked, out string? message) ? marked : throw new BatErrorException(message!);

    private static StyleComponent ResolveComponents(BatOptions options, TextWriter error)
    {
        StyleComponent components = ForcedComponents(options) ?? ListedComponents(options, error);
        return options.Unbuffered ? components & ~StyleComponent.LineNumbers : components;
    }

    // App::forced_style_components with standard output not a terminal.
    private static StyleComponent? ForcedComponents(BatOptions options) =>
        options.Decorations == BatWhen.Never ? StyleComponent.None
        : options.Number || options.NumberNonblank ? StyleComponent.LineNumbers
        : UndecoratedComponents(options);

    // Without --decorations=always or -f, and under -p, bat draws nothing but what --diff keeps.
    private static StyleComponent? UndecoratedComponents(BatOptions options)
    {
        bool decorated = options.Decorations == BatWhen.Always || options.ForceColorization;
        bool forced = !decorated || options.PlainCount > 0;
        return forced ? DiffOrNothing(options.Diff) : null;
    }

    private static StyleComponent DiffOrNothing(bool diff) => diff ? DiffComponents : StyleComponent.None;

    private static StyleComponent ListedComponents(BatOptions options, TextWriter error)
    {
        StyleResolution resolution = StyleComponentResolver.Resolve(new StyleRequest([.. options.Styles], false, false, 0));
        if (resolution.RuleHiddenByGrid)
        {
            BatErrorException.WriteWarning(error, StyleComponentResolver.RuleHiddenByGridWarning);
        }

        return resolution.Components;
    }

    private static SyntaxMapping ResolveMapping(BatOptions options, BatSystem system)
    {
        try
        {
            return SyntaxMapping.FromOptions([.. options.MapSyntax], [.. options.IgnoredSuffixes], BatSyntaxes.BuiltinRules(system.ReadVariable), system.Windows);
        }
        catch (SyntaxSelectionException refused)
        {
            throw new BatErrorException(refused.Message);
        }
    }

    // A width, or an offset from the width bat's console library reports without a console.
    private static int? GivenTerminalWidth(BatTerminalWidth? given)
    {
        if (given is not BatTerminalWidth width)
        {
            return null;
        }

        int moved = Decorations.Style.TerminalWidth.WithoutConsole + width.Value;
        return !width.IsOffset ? width.Value : moved > 0 ? moved : Decorations.Style.TerminalWidth.WithoutConsole;
    }

    private static WrappingMode ResolveWrapping(BatOptions options, bool widthGiven)
    {
        if (options.ChopLongLines)
        {
            return WrappingMode.Never;
        }

        return options.Wrap switch
        {
            BatWrapMode.Character => WrappingMode.Character,
            BatWrapMode.Word => WrappingMode.Word,
            BatWrapMode.Never => WrappingMode.Never,
            _ => widthGiven ? WrappingMode.Character : WrappingMode.Never,
        };
    }

    private static ContentOptions ResolveContent(BatOptions options, bool plain) => new(
        options.ShowAll,
        options.NonprintableNotation == BatNonprintableNotation.Caret ? NonprintableNotation.Caret : NonprintableNotation.Unicode,
        (int)Math.Min(options.Tabs ?? (plain ? 0UL : 4UL), int.MaxValue),
        options.Binary == BatBinaryBehavior.AsText ? BinaryBehavior.AsText : BinaryBehavior.NoPrinting,
        options.Sanitize == BatWhen.Always);

    private static StripAnsiMode ResolveStripAnsi(BatWhen? stripAnsi) => stripAnsi switch
    {
        BatWhen.Always => StripAnsiMode.Always,
        BatWhen.Auto => StripAnsiMode.Auto,
        _ => StripAnsiMode.Never,
    };

    private static LineRanges ParseRanges(IList<string> values) =>
        LineRanges.TryParse([.. values], out LineRanges ranges, out string? message) ? ranges : throw new BatErrorException(message!);
}
