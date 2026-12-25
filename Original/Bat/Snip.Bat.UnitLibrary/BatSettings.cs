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

/// <summary>bat's <c>Config</c> for one run, translated from
/// <c>App::config</c> and <c>App::style_components</c> (src/bin/bat/app.rs).</summary>
internal sealed record BatSettings
{
    private const int DefaultDiffContext = 2;
    private const StyleComponent DiffComponents = StyleComponent.Changes | StyleComponent.Snip;

    private BatSettings()
    {
    }

    /// <summary>Gets a value indicating whether colour is on (<c>-f</c>, <c>--color=always</c>, or a terminal without <c>NO_COLOR</c>).</summary>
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

    /// <summary>Gets the syntaxes and themes.</summary>
    public BatAssets Assets { get; private init; } = BatAssets.BuiltIn;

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

    /// <summary>Gets a value indicating whether <c>-u</c> prints what has arrived of a line without waiting for its end.</summary>
    public bool Unbuffered { get; private init; }

    /// <summary>Gets what the options say about paging.</summary>
    public BatPaging Paging { get; private init; } = null!;

    /// <summary>Gets the chosen theme's name.</summary>
    public string ThemeName { get; init; } = ThemeSelector.DefaultDarkTheme;

    /// <summary>The same settings with a run's own syntaxes and themes, which bat loads once it knows its settings.</summary>
    /// <param name="assets">The syntaxes and themes.</param>
    /// <param name="options">The parsed options.</param>
    /// <param name="system">The environment.</param>
    /// <returns>The settings.</returns>
    public BatSettings With(BatAssets assets, BatOptions options, BatSystem system) =>
        ReferenceEquals(assets, Assets) ? this : this with { Assets = assets, Mapping = ResolveMapping(options, system, assets) };

    /// <summary>The settings bat prints its own help with: plain, and in colour always 24-bit.</summary>
    /// <param name="themeName">The chosen theme's name.</param>
    /// <param name="options">The parsed options.</param>
    /// <param name="coloured">Whether the help is coloured.</param>
    /// <param name="assets">The syntaxes and themes.</param>
    /// <returns>The settings.</returns>
    public static BatSettings ForHelp(string themeName, BatOptions options, bool coloured, BatAssets assets) => new()
    {
        Coloured = coloured,
        TrueColour = coloured,
        Wrapping = WrappingMode.Never,
        Content = new ContentOptions(TabWidth: 0),
        Language = coloured ? "help" : null,
        Mapping = SyntaxMapping.FromOptions([], [], [], false),
        ThemeName = themeName,
        Assets = assets,
        Paging = BatPaging.ForHelp(options),
    };

    /// <summary>Resolves the settings.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="system">The environment.</param>
    /// <param name="terminal">The terminal the run writes to and reads from.</param>
    /// <param name="themes">Chooses the theme.</param>
    /// <param name="error">Standard error, for bat's warnings.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="BatErrorException">A <c>--map-syntax</c>, <c>-r</c> or <c>-H</c> value is refused.</exception>
    public static BatSettings Resolve(BatOptions options, BatSystem system, TerminalState terminal, BatThemeChoice themes, TextWriter error)
    {
        StyleComponent components = ResolveComponents(options, terminal.IsOutput, error);
        SyntaxMapping mapping = ResolveMapping(options, system, BatAssets.BuiltIn);
        int? givenWidth = GivenTerminalWidth(options.TerminalWidth, terminal.Width);
        bool loopsThrough = LoopsThrough(options, terminal);
        BatPaging paging = BatPaging.ForInputs(options, terminal);
        string themeName = themes.SelectName(options, isThemeUsed: !loopsThrough);
        return new BatSettings
        {
            Coloured = IsColoured(options, terminal),
            TrueColour = TrueColourDetection.IsTrueColour(system.ReadVariable("COLORTERM")),
            ItalicText = options.ItalicText == true,
            LoopThrough = loopsThrough,
            Components = components,
            TerminalWidth = givenWidth ?? terminal.Width,
            Wrapping = ResolveWrapping(options, components, givenWidth is not null, terminal.IsOutput),
            Content = ResolveContent(options, components, paging, terminal.IsOutput),
            StripAnsi = ResolveStripAnsi(options.StripAnsi),
            Language = ResolveLanguage(options),
            FallbackSyntax = options.FallbackSyntax,
            Mapping = mapping,
            ThemeName = themeName,
            DiffContext = ResolveDiffContext(options),
            Ranges = options.Diff ? LineRanges.All : ParseRanges(options.LineRanges),
            HighlightedLines = ParseHighlightedLines(options.HighlightLines),
            SqueezeLimit = ResolveSqueezeLimit(options),
            NumberNonblank = options.NumberNonblank,
            QuietEmpty = options.QuietEmpty,
            Unbuffered = options.Unbuffered,
            Paging = paging,
        };
    }

    // bat loops input through unless it writes to a terminal, something asks for decorations or colour, or the command line
    // itself holds -n or -b: one from a config file or BAT_OPTS numbers lines at a terminal only.
    private static bool LoopsThrough(BatOptions options, TerminalState terminal) =>
        !(terminal.IsOutput || IsColoured(options, terminal) || options.Decorations == BatWhen.Always || options.NumbersFromCommandLine);

    private static bool IsColoured(BatOptions options, TerminalState terminal) => options.ForceColorization || options.Color switch
    {
        BatWhen.Always => true,
        BatWhen.Never => false,
        _ => terminal.IsOutput && !terminal.RefusesColour,
    };

    private static string? ResolveLanguage(BatOptions options) => options.Language ?? (options.ShowAll ? "show-nonprintable" : null);

    private static ulong? ResolveSqueezeLimit(BatOptions options) => options.SqueezeBlank ? options.SqueezeLimit ?? 1 : null;

    private static int? ResolveDiffContext(BatOptions options) =>
        options.Diff ? (int)Math.Min(options.DiffContext ?? DefaultDiffContext, int.MaxValue) : null;

    private static HighlightedLineRanges ParseHighlightedLines(IList<string> values) =>
        HighlightedLineRanges.TryParse([.. values], out HighlightedLineRanges marked, out string? message) ? marked : throw new BatErrorException(message!);

    private static StyleComponent ResolveComponents(BatOptions options, bool isTerminal, TextWriter error)
    {
        StyleComponent components = ForcedComponents(options, isTerminal) ?? ListedComponents(options, isTerminal, error);
        return options.Unbuffered ? components & ~StyleComponent.LineNumbers : components;
    }

    // App::forced_style_components.
    private static StyleComponent? ForcedComponents(BatOptions options, bool isTerminal) =>
        options.Decorations == BatWhen.Never ? StyleComponent.None
        : options.Number || options.NumberNonblank ? StyleComponent.LineNumbers
        : UndecoratedComponents(options, isTerminal);

    // Without a terminal, --decorations=always or -f, and under -p, bat draws nothing but what --diff keeps.
    private static StyleComponent? UndecoratedComponents(BatOptions options, bool isTerminal)
    {
        bool decorated = isTerminal || options.Decorations == BatWhen.Always || options.ForceColorization;
        bool forced = !decorated || options.PlainCount > 0;
        return forced ? DiffOrNothing(options.Diff) : null;
    }

    private static StyleComponent DiffOrNothing(bool diff) => diff ? DiffComponents : StyleComponent.None;

    private static StyleComponent ListedComponents(BatOptions options, bool isTerminal, TextWriter error)
    {
        StyleResolution resolution = StyleComponentResolver.Resolve(new StyleRequest([.. options.Styles], false, false, 0, isTerminal));
        if (resolution.RuleHiddenByGrid)
        {
            BatErrorException.WriteWarning(error, StyleComponentResolver.RuleHiddenByGridWarning);
        }

        return resolution.Components;
    }

    private static SyntaxMapping ResolveMapping(BatOptions options, BatSystem system, BatAssets assets)
    {
        try
        {
            return SyntaxMapping.FromOptions([.. options.MapSyntax], [.. options.IgnoredSuffixes], assets.BuiltinRules(system.MappingPlatform, system.ReadVariable), system.Windows);
        }
        catch (SyntaxSelectionException refused)
        {
            throw new BatErrorException(refused.Message);
        }
    }

    // A width, or an offset from the terminal's. bat takes an offset outside 16 bits for no width at all.
    private static int? GivenTerminalWidth(BatTerminalWidth? given, int terminalWidth) => given switch
    {
        null => null,
        { IsOffset: false } => given.Value.Value,
        { Value: < short.MinValue or > short.MaxValue } => null,
        _ => MovedWidth(terminalWidth, given.Value.Value),
    };

    private static int MovedWidth(int terminalWidth, int offset)
    {
        int moved = terminalWidth + offset;
        return moved > 0 ? moved : terminalWidth;
    }

    private static WrappingMode ResolveWrapping(BatOptions options, StyleComponent components, bool widthGiven, bool isTerminal)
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
            _ => WrapsByItself(components, widthGiven, isTerminal) ? WrappingMode.Character : WrappingMode.Never,
        };
    }

    private static bool WrapsByItself(StyleComponent components, bool widthGiven, bool isTerminal) =>
        widthGiven || (isTerminal && components != StyleComponent.None);

    private static ContentOptions ResolveContent(BatOptions options, StyleComponent components, BatPaging paging, bool isTerminal) => new(
        options.ShowAll,
        options.NonprintableNotation == BatNonprintableNotation.Caret ? NonprintableNotation.Caret : NonprintableNotation.Unicode,
        ResolveTabWidth(options, components, paging),
        options.Binary == BatBinaryBehavior.AsText ? BinaryBehavior.AsText : BinaryBehavior.NoPrinting,
        Sanitizes(options.Sanitize, isTerminal));

    private static int ResolveTabWidth(BatOptions options, StyleComponent components, BatPaging paging)
    {
        bool keepsTabs = components == StyleComponent.None && paging.Mode == BatPagingMode.Never;
        return (int)Math.Min(options.Tabs ?? (keepsTabs ? 0UL : 4UL), int.MaxValue);
    }

    private static bool Sanitizes(BatWhen? sanitize, bool isTerminal) => sanitize switch
    {
        BatWhen.Always => true,
        BatWhen.Auto => isTerminal,
        _ => false,
    };

    private static StripAnsiMode ResolveStripAnsi(BatWhen? stripAnsi) => stripAnsi switch
    {
        BatWhen.Always => StripAnsiMode.Always,
        BatWhen.Auto => StripAnsiMode.Auto,
        _ => StripAnsiMode.Never,
    };

    private static LineRanges ParseRanges(IList<string> values) =>
        LineRanges.TryParse([.. values], out LineRanges ranges, out string? message) ? ranges : throw new BatErrorException(message!);
}
