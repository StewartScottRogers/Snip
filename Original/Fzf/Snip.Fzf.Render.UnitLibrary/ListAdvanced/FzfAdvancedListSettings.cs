using System.Globalization;
using System.Text;
using Snip.Fzf.Options;
using Snip.Fzf.Render.List;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>
/// The options that make fzf 0.76.0's list more than one plain line per result, as <c>src/options.go</c> and
/// <c>NewTerminal</c> leave them: wrapping, multi-line results, gaps, frozen fields, the scroll bar, the jump labels and
/// raw mode, with the plain list's options in <see cref="List"/>.
/// </summary>
public sealed record FzfAdvancedListSettings
{
    private const string DefaultJumpLabels = "asdfghjklqwertyuiopzxcvbnm1234567890ASDFGHJKLQWERTYUIOPZXCVBNM`~;:,<.>/?'\"!@#$%^&*()[{]}-_=+";

    /// <summary>fzf's defaults: one line for each result, no wrapping, no gap, the scroll bar <c>│</c>.</summary>
    public static FzfAdvancedListSettings Default { get; } = new();

    private static FzfAdvancedListSettings AsciiDefault { get; } = new()
    {
        WrapSign = "> ",
        Markers = FzfMultiLineMarkers.Ascii,
        GapLine = "-",
        Scrollbar = "|",
        RawGutter = ":",
    };

    /// <summary>The plain list's options, the marker padded to the width of <see cref="Markers"/>.</summary>
    public FzfListSettings List { get; init; } = FzfListSettings.Default;

    /// <summary>Whether long lines continue on the next line (<c>--wrap</c>).</summary>
    public bool Wrap { get; init; }

    /// <summary>Whether a wrapped line breaks after its last space or tab (<c>--wrap=word</c>).</summary>
    public bool WrapAtWords { get; init; }

    /// <summary>What a continued line starts with (<c>--wrap-sign</c>), its tabs expanded.</summary>
    public string WrapSign { get; init; } = "↳ ";

    /// <summary>
    /// Whether a result that holds line feeds is drawn on several lines: with <c>--read0</c>, unless <c>--no-multi-line</c>
    /// turns it off. Without it results count as one line each when the scroll bar is sized.
    /// </summary>
    public bool MultiLine { get; init; }

    /// <summary>The markers beside a selected result of several lines (<c>--marker-multi-line</c>), as wide as the marker.</summary>
    public FzfMultiLineMarkers Markers { get; init; } = FzfMultiLineMarkers.Unicode;

    /// <summary>The empty lines after each result (<c>--gap</c>).</summary>
    public int Gap { get; init; }

    /// <summary>What the last line of a gap is filled with (<c>--gap-line</c>), which may hold colour codes; empty for nothing.</summary>
    public string GapLine { get; init; } = "┈";

    /// <summary>How many fields at a line's start stay in view when it scrolls (<c>--freeze-left</c>).</summary>
    public int FreezeLeft { get; init; }

    /// <summary>How many fields at a line's end stay in view when it scrolls (<c>--freeze-right</c>).</summary>
    public int FreezeRight { get; init; }

    /// <summary>The list's scroll bar character (the first of <c>--scrollbar</c>); empty for no scroll bar.</summary>
    public string Scrollbar { get; init; } = "│";

    /// <summary>The characters that label the lines while fzf waits for a jump (<c>--jump-labels</c>).</summary>
    public string JumpLabels { get; init; } = DefaultJumpLabels;

    /// <summary>Whether results that do not match are listed too (<c>--raw</c>).</summary>
    public bool Raw { get; init; }

    /// <summary>The character in the pointer column in raw mode (<c>--gutter-raw</c>).</summary>
    public string RawGutter { get; init; } = "▖";

    /// <summary>The columns the wrap sign takes.</summary>
    public int WrapSignWidth => FzfDisplayWidth.Of(WrapSign);

    /// <summary>The columns the pointer and the marker take together.</summary>
    public int SignColumns => List.PointerWidth + List.MarkerWidth;

    /// <summary>Whether a result may take more than one line (<c>canSpanMultiLines</c>).</summary>
    public bool SpansLines => MultiLine || Wrap || Gap > 0;

    /// <summary>The settings the options leave, with <c>NO_COLOR</c> read from <paramref name="readEnvironmentVariable"/>.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="readEnvironmentVariable">Gives an environment variable's value, or <see langword="null"/> when it is unset.</param>
    /// <returns>The settings.</returns>
    public static FzfAdvancedListSettings From(FzfOptions options, Func<string, string?> readEnvironmentVariable)
    {
        FzfListSettings list = FzfListSettings.From(options, readEnvironmentVariable);
        FzfAdvancedListSettings defaults = FinalSwitch(options, "unicode", "no-unicode", true) ? Default : AsciiDefault;
        (string marker, FzfMultiLineMarkers markers) = FzfMultiLineMarkers.Resolve(
            Setting(options, "marker"), Setting(options, "marker-multi-line"), list.Marker, defaults.Markers);
        (bool wrap, bool wrapAtWords) = options.InteractiveOrder.Aggregate((false, false), ApplyWrap);
        return WithSigns(options, defaults, list.Tabstop) with
        {
            List = list with { Marker = marker },
            Wrap = wrap,
            WrapAtWords = wrapAtWords,
            MultiLine = options.Read0 && FinalSwitch(options, "multi-line", "no-multi-line", true),
            Markers = markers,
            Gap = options.InteractiveOrder.Aggregate(0, ApplyGap),
            FreezeLeft = IntegerSetting(options, "freeze-left"),
            FreezeRight = IntegerSetting(options, "freeze-right"),
            Raw = FinalSwitch(options, "raw", "no-raw", false),
        };
    }

    /// <summary>The wrap sign, gap line, scroll bar, jump labels and raw gutter the options set, or else those of <paramref name="defaults"/>.</summary>
    private static FzfAdvancedListSettings WithSigns(FzfOptions options, FzfAdvancedListSettings defaults, int tabstop) => new()
    {
        WrapSign = WithoutTabs(SettingOr(options, "wrap-sign", defaults.WrapSign), tabstop),
        GapLine = options.InteractiveOrder.Aggregate((string?)null, ApplyGapLine) ?? defaults.GapLine,
        Scrollbar = options.InteractiveOrder.Aggregate((string?)null, ApplyScrollbar) ?? (FzfDisplayWidth.BorderGlyphColumns == 1 ? defaults.Scrollbar : "|"), // fzf's ASCII bar when a box-drawing one takes two columns.
        JumpLabels = SettingOr(options, "jump-labels", defaults.JumpLabels),
        RawGutter = SettingOr(options, "gutter-raw", defaults.RawGutter),
    };

    private static string? Setting(FzfOptions options, string name) => options.InteractiveSettings.GetValueOrDefault(name);

    private static string SettingOr(FzfOptions options, string name, string defaultValue) => Setting(options, name) ?? defaultValue;

    private static int IntegerSetting(FzfOptions options, string name) =>
        Setting(options, name) is string value ? int.Parse(value, CultureInfo.InvariantCulture) : 0;

    private static bool FinalSwitch(FzfOptions options, string on, string off, bool defaultValue) =>
        options.InteractiveOrder.Aggregate(defaultValue, (value, option) => option.Key == on || (option.Key != off && value));

    /// <summary><c>--wrap</c> alone keeps the mode an earlier option chose; <c>--no-wrap</c> forgets it.</summary>
    private static (bool Wrap, bool AtWords) ApplyWrap((bool Wrap, bool AtWords) state, KeyValuePair<string, string?> option) => option.Key switch
    {
        "wrap" => (true, option.Value is null ? state.AtWords : option.Value == "word"),
        "no-wrap" => (false, false),
        "wrap-word" => (true, true),
        "no-wrap-word" => (state.Wrap, false),
        _ => state,
    };

    private static int ApplyGap(int gap, KeyValuePair<string, string?> option) => option.Key switch
    {
        "gap" => option.Value is string lines ? int.Parse(lines, CultureInfo.InvariantCulture) : 1,
        "no-gap" => 0,
        _ => gap,
    };

    /// <summary>The gap line so far; <see langword="null"/> stands for the default.</summary>
    private static string? ApplyGapLine(string? line, KeyValuePair<string, string?> option) => option.Key switch
    {
        "gap-line" => option.Value?.Split('\n', 2)[0],
        "no-gap-line" => string.Empty,
        _ => line,
    };

    /// <summary>The scroll bar so far; <see langword="null"/> stands for the default, which every <c>--style</c> but <c>minimal</c> restores.</summary>
    private static string? ApplyScrollbar(string? scrollbar, KeyValuePair<string, string?> option) => option.Key switch
    {
        "scrollbar" => option.Value is string bars ? string.Concat(bars.EnumerateRunes().Take(1)) : null,
        "no-scrollbar" => string.Empty,
        "style" => option.Value!.Equals("minimal", StringComparison.OrdinalIgnoreCase) ? string.Empty : null,
        _ => scrollbar,
    };

    private static string WithoutTabs(string text, int tabstop)
    {
        StringBuilder expanded = new();
        int column = 0;
        foreach (string grapheme in FzfRowText.GraphemesOf(text))
        {
            int width = FzfRowText.WidthAt(grapheme, column, tabstop);
            expanded.Append(grapheme == "\t" ? new string(' ', width) : grapheme);
            column += width;
        }

        return expanded.ToString();
    }
}
