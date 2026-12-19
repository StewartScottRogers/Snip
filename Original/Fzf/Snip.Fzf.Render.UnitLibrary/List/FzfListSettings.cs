using System.Globalization;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Options.Typed.Theme;

namespace Snip.Fzf.Render.List;

/// <summary>
/// The options fzf 0.76.0 draws its result list with, as <c>src/options.go</c> and <c>NewTerminal</c> leave them: the
/// pointer and marker signs, the gutter, the ellipsis, the tab stop, horizontal scrolling, <c>--highlight-line</c>, the
/// layout and whether <c>--ansi</c> colours are shown. <see cref="Default"/> holds fzf's defaults on a Unicode terminal.
/// </summary>
public sealed record FzfListSettings
{
    private const string UnicodePointer = "▌";
    private const string UnicodeMarker = "┃";
    private const string UnicodeEllipsis = "··";
    private const string AsciiSign = ">";
    private const string AsciiEllipsis = "..";
    private const int DefaultTabstop = 8;
    private const int DefaultHorizontalScrollOffset = 10;

    /// <summary>fzf's defaults: <c>▌</c> pointer and gutter, <c>┃</c> marker, <c>··</c> ellipsis, tab stop 8, scrolling on.</summary>
    public static FzfListSettings Default { get; } = new();

    /// <summary>The signs fzf draws under <c>--no-unicode</c>: <c>&gt;</c> pointer and marker, a reversed space for the gutter, <c>..</c> ellipsis.</summary>
    private static FzfListSettings AsciiDefault { get; } = new() { Pointer = AsciiSign, Marker = AsciiSign, Gutter = " ", IsGutterReversed = true, Ellipsis = AsciiEllipsis };

    /// <summary>The pointer beside the current line (<c>--pointer</c>).</summary>
    public string Pointer { get; init; } = UnicodePointer;

    /// <summary>The marker beside a selected line (<c>--marker</c>), padded as fzf pads it to the multi-line markers' width.</summary>
    public string Marker { get; init; } = UnicodeMarker;

    /// <summary>The character in the pointer column of every other line (<c>--gutter</c>).</summary>
    public string Gutter { get; init; } = UnicodePointer;

    /// <summary>
    /// Whether the gutter is drawn in the pointer-blank colours, as fzf does for its <c>--no-unicode</c> default gutter (a
    /// space shown reversed), rather than in the gutter colours.
    /// </summary>
    public bool IsGutterReversed { get; init; }

    /// <summary>What marks text cut off at either end of a line (<c>--ellipsis</c>).</summary>
    public string Ellipsis { get; init; } = UnicodeEllipsis;

    /// <summary>The columns between tab stops (<c>--tabstop</c>).</summary>
    public int Tabstop { get; init; } = DefaultTabstop;

    /// <summary>Whether a long line scrolls to show its match (<c>--no-hscroll</c> turns it off).</summary>
    public bool HorizontalScroll { get; init; } = true;

    /// <summary>The columns kept visible after the last matched character when a line scrolls (<c>--hscroll-off</c>).</summary>
    public int HorizontalScrollOffset { get; init; } = DefaultHorizontalScrollOffset;

    /// <summary>Whether a long line with no match positions shows its right end (<c>--keep-right</c>).</summary>
    public bool KeepRight { get; init; }

    /// <summary>Whether the current and selected lines are filled to the right edge in their colours (<c>--highlight-line</c>).</summary>
    public bool HighlightLine { get; init; }

    /// <summary>Where the list starts: at the bottom in the <c>default</c> layout, at the top otherwise.</summary>
    public FzfLayout Layout { get; init; } = FzfLayout.Default;

    /// <summary>Whether <c>--ansi</c> colours are shown; under <c>--no-color</c> or <c>NO_COLOR</c> only their attributes are.</summary>
    public bool Colored { get; init; } = true;

    /// <summary>The columns the pointer takes, and so the pointer column's width.</summary>
    public int PointerWidth => FzfDisplayWidth.Of(Pointer);

    /// <summary>The columns the marker takes, and so the marker column's width.</summary>
    public int MarkerWidth => FzfDisplayWidth.Of(Marker);

    /// <summary>What fills the pointer column of a line without the pointer: the gutter, then spaces to the pointer's width.</summary>
    public string PointerBlank => PointerWidth == 0 ? string.Empty : Gutter + new string(' ', PointerWidth - 1);

    /// <summary>What fills the marker column of a line that is not selected: spaces to the marker's width.</summary>
    public string MarkerBlank => new(' ', MarkerWidth);

    /// <summary>The list settings the options leave, with <c>NO_COLOR</c> read from <paramref name="readEnvironmentVariable"/>.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="readEnvironmentVariable">Gives an environment variable's value, or <see langword="null"/> when it is unset.</param>
    /// <returns>The settings.</returns>
    public static FzfListSettings From(FzfOptions options, Func<string, string?> readEnvironmentVariable)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(readEnvironmentVariable);
        return WithSigns(options) with
        {
            Tabstop = IntegerSetting(options, "tabstop", DefaultTabstop),
            HorizontalScroll = FinalSwitch(options, "hscroll", "no-hscroll", true),
            HorizontalScrollOffset = IntegerSetting(options, "hscroll-off", DefaultHorizontalScrollOffset),
            KeepRight = FinalSwitch(options, "keep-right", "no-keep-right", false),
            HighlightLine = options.InteractiveOrder.Aggregate(false, ApplyHighlightLine),
            Layout = FzfSizes.From(options).Layout,
            Colored = FzfTheme.From(options, readEnvironmentVariable).Theme.Colored,
        };
    }

    /// <summary>The pointer, marker, gutter and ellipsis the options set, or else the defaults for a Unicode or <c>--no-unicode</c> terminal.</summary>
    private static FzfListSettings WithSigns(FzfOptions options)
    {
        FzfListSettings defaults = FinalSwitch(options, "unicode", "no-unicode", true) ? Default : AsciiDefault;
        return new FzfListSettings
        {
            Pointer = SettingOr(options, "pointer", defaults.Pointer),
            Marker = PaddedMarker(SettingOr(options, "marker", defaults.Marker)),
            Gutter = SettingOr(options, "gutter", defaults.Gutter),
            IsGutterReversed = Setting(options, "gutter") is null && defaults.IsGutterReversed,
            Ellipsis = SettingOr(options, "ellipsis", defaults.Ellipsis),
        };
    }

    private static string? Setting(FzfOptions options, string name) => options.InteractiveSettings.GetValueOrDefault(name);

    private static string SettingOr(FzfOptions options, string name, string defaultValue) => Setting(options, name) ?? defaultValue;

    private static int IntegerSetting(FzfOptions options, string name, int defaultValue) =>
        Setting(options, name) is string value ? int.Parse(value, CultureInfo.InvariantCulture) : defaultValue;

    private static bool FinalSwitch(FzfOptions options, string on, string off, bool defaultValue) =>
        options.InteractiveOrder.Aggregate(defaultValue, (value, option) => option.Key == on || (option.Key != off && value));

    /// <summary><c>--highlight-line</c> turns it on, <c>--no-highlight-line</c> off; <c>--style</c> turns it on only for <c>full</c>.</summary>
    private static bool ApplyHighlightLine(bool value, KeyValuePair<string, string?> option) => option.Key switch
    {
        "highlight-line" => true,
        "no-highlight-line" => false,
        "style" => option.Value!.StartsWith("full", StringComparison.OrdinalIgnoreCase),
        _ => value,
    };

    /// <summary>fzf pads a non-empty marker that takes no columns with a space, to the width of its multi-line markers.</summary>
    private static string PaddedMarker(string marker) =>
        marker.Length > 0 && FzfDisplayWidth.Of(marker) == 0 ? marker + " " : marker;
}
