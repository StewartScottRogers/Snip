using System.Globalization;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Render.Borders;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// The options fzf 0.76.0 draws its preview with besides <c>--preview-window</c>, as <c>src/options.go</c> and
/// <c>NewTerminal</c> leave them: the wrap sign, the tab stop, the scrollbar, the label and whether colours are shown.
/// </summary>
public sealed record FzfPreviewSettings
{
    private const string AsciiEllipsis = "..";
    private const string AsciiWrapSign = "> ";
    private const string AsciiScrollbar = "|";
    private const int DefaultTabstop = 8;

    /// <summary>fzf's defaults on a Unicode terminal: wrap sign <c>↳ </c>, scrollbar <c>│</c>, tab stop 8, no label.</summary>
    public static FzfPreviewSettings Default { get; } = new();

    /// <summary>The signs fzf draws under <c>--no-unicode</c>.</summary>
    private static FzfPreviewSettings AsciiDefault { get; } = new() { Unicode = false, WrapSign = AsciiWrapSign, Scrollbar = AsciiScrollbar, Ellipsis = AsciiEllipsis };

    /// <summary>Whether borders are drawn with Unicode characters (<c>--no-unicode</c> turns it off).</summary>
    public bool Unicode { get; init; } = true;

    /// <summary>What starts each continuation of a wrapped line (<c>--preview-wrap-sign</c>, or else <c>--wrap-sign</c>), its tabs expanded.</summary>
    public string WrapSign { get; init; } = "↳ ";

    /// <summary>The preview's scrollbar character (<c>--scrollbar</c>'s second, or its only one); empty for none.</summary>
    public string Scrollbar { get; init; } = "│";

    /// <summary>The columns between tab stops (<c>--tabstop</c>).</summary>
    public int Tabstop { get; init; } = DefaultTabstop;

    /// <summary>The label on the preview's border (<c>--preview-label</c>); empty for none.</summary>
    public string Label { get; init; } = string.Empty;

    /// <summary>Where the label sits (<c>--preview-label-pos</c>).</summary>
    public FzfLabelPosition LabelPosition { get; init; } = FzfLabelPosition.Center;

    /// <summary>What ends a label cut to the border's width (<c>--ellipsis</c>).</summary>
    public string Ellipsis { get; init; } = FzfBorderLabel.DefaultEllipsis;

    /// <summary>Whether the preview's colours are shown; under <c>--no-color</c> or <c>NO_COLOR</c> only their attributes are.</summary>
    public bool Colored { get; init; } = true;

    /// <summary>The columns the wrap sign takes.</summary>
    internal int WrapSignWidth => FzfPreviewTabs.Expand(WrapSign, 0, Tabstop).EndColumn;

    /// <summary>The preview settings the options leave, with <c>NO_COLOR</c> read from <paramref name="readEnvironmentVariable"/>.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="readEnvironmentVariable">Gives an environment variable's value, or <see langword="null"/> when it is unset.</param>
    /// <returns>The settings.</returns>
    public static FzfPreviewSettings From(FzfOptions options, Func<string, string?> readEnvironmentVariable)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(readEnvironmentVariable);
        FzfPreviewSettings signs = IsUnicode(options) ? Default : AsciiDefault;
        int tabstop = Setting(options, "tabstop") is string stop ? int.Parse(stop, CultureInfo.InvariantCulture) : DefaultTabstop;
        return new FzfPreviewSettings
        {
            Unicode = signs.Unicode,
            Tabstop = tabstop,
            WrapSign = FzfPreviewTabs.Expand(SettingOr(options, "preview-wrap-sign", SettingOr(options, "wrap-sign", signs.WrapSign)), 0, tabstop).Text,
            Scrollbar = options.InteractiveOrder.Aggregate(signs.Scrollbar, ApplyScrollbar),
            Label = SettingOr(options, "preview-label", string.Empty),
            LabelPosition = FzfLabelPosition.Parse(Setting(options, "preview-label-pos")),
            Ellipsis = SettingOr(options, "ellipsis", signs.Ellipsis),
            Colored = FzfTheme.From(options, readEnvironmentVariable).Theme.Colored,
        };
    }

    private static bool IsUnicode(FzfOptions options) =>
        options.InteractiveOrder.Aggregate(true, (value, option) => option.Key == "unicode" || (option.Key != "no-unicode" && value));

    private static string? Setting(FzfOptions options, string name) => options.InteractiveSettings.GetValueOrDefault(name);

    private static string SettingOr(FzfOptions options, string name, string defaultValue) => Setting(options, name) ?? defaultValue;

    private static string ApplyScrollbar(string scrollbar, KeyValuePair<string, string?> option) => option.Key switch
    {
        "scrollbar" => string.Concat(option.Value!.EnumerateRunes().Take(2).TakeLast(1)),
        "no-scrollbar" => string.Empty,
        _ => scrollbar,
    };
}
