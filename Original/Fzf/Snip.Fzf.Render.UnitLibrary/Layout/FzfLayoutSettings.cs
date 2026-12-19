using System.Collections.Frozen;
using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.Info;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Render.Layout;

/// <summary>
/// Everything fzf 0.76.0's <c>Terminal.resizeWindows</c> reads to place the finder's sections: the options that shape
/// the screen, and how many header and footer lines there are now (actions can change them while fzf runs).
/// </summary>
public sealed record FzfLayoutSettings
{
    private static readonly FrozenDictionary<string, Func<FzfLayoutSettings, string?, FzfLayoutSettings>> Effects =
        new Dictionary<string, Func<FzfLayoutSettings, string?, FzfLayoutSettings>>
        {
            ["header"] = (s, v) => s with { HeaderTextLines = LineCount(v!) },
            ["no-header"] = (s, _) => s with { HeaderTextLines = 0 },
            ["footer"] = (s, v) => s with { FooterLines = LineCount(v!) },
            ["no-footer"] = (s, _) => s with { FooterLines = 0 },
            ["header-first"] = (s, _) => s with { HeaderFirst = true },
            ["no-header-first"] = (s, _) => s with { HeaderFirst = false },
            ["no-input"] = (s, _) => s with { Inputless = true },
            ["separator"] = (s, v) => s with { Separator = v },
            ["no-separator"] = (s, _) => s with { Separator = string.Empty },
            ["scrollbar"] = (s, v) => s with { Scrollbar = v },
            ["no-scrollbar"] = (s, _) => s with { Scrollbar = string.Empty },
            ["preview"] = (s, v) => s with { HasPreviewCommand = v!.Length > 0 },
            ["no-preview"] = (s, _) => s with { HasPreviewCommand = false },
        }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>The settings with no options given: fzf's defaults, full screen, nothing in the header or footer.</summary>
    public static FzfLayoutSettings Default { get; } = new();

    /// <summary><c>--layout</c>: where the input sits and which way the list grows.</summary>
    public FzfLayout Layout { get; init; }

    /// <summary>Each section's border style as the options leave it (<c>--border</c>, <c>--list-border</c> and the rest).</summary>
    public FzfBorderStyles Borders { get; init; } = new(
        FzfBorderStyles.UnixDefault,
        FzfBorderStyle.Undefined,
        FzfBorderStyle.Undefined,
        FzfBorderStyle.Undefined,
        FzfBorderStyle.Undefined,
        FzfBorderStyle.Undefined,
        FzfBorderStyle.Undefined);

    /// <summary><c>--margin</c>.</summary>
    public FzfSides Margin { get; init; }

    /// <summary><c>--padding</c>.</summary>
    public FzfSides Padding { get; init; }

    /// <summary><c>--height</c>, or null for full screen.</summary>
    public FzfHeight? Height { get; init; }

    /// <summary><c>--min-height</c>.</summary>
    public FzfMinimumHeight MinimumHeight { get; init; } = FzfMinimumHeight.Default;

    /// <summary>Where the match counter is shown (<c>--info</c>).</summary>
    public FzfInfoPlacement Info { get; init; }

    /// <summary>
    /// <c>--separator</c>: the line between the counter and the list, empty for <c>--no-separator</c>, or null for
    /// fzf's default, which it leaves out where a border already separates the input from the list.
    /// </summary>
    public string? Separator { get; init; }

    /// <summary><c>--scrollbar</c>: empty for <c>--no-scrollbar</c>, or null for fzf's default bar.</summary>
    public string? Scrollbar { get; init; }

    /// <summary>The preview window's layout (<c>--preview-window</c>).</summary>
    public FzfPreviewWindowSpec Preview { get; init; } = FzfPreviewWindowSpec.Default(FzfBorderStyles.UnixDefault);

    /// <summary>Whether a preview command is given (<c>--preview</c>), so fzf has a previewer.</summary>
    public bool HasPreviewCommand { get; init; }

    /// <summary><c>--no-input</c>: no prompt, query or counter.</summary>
    public bool Inputless { get; init; }

    /// <summary><c>--header-first</c>: the header goes on the far side of the input.</summary>
    public bool HeaderFirst { get; init; }

    /// <summary>Whether the header is shown; the <c>toggle-header</c> action hides it.</summary>
    public bool HeaderVisible { get; init; } = true;

    /// <summary>The lines of the <c>--header</c> text.</summary>
    public int HeaderTextLines { get; init; }

    /// <summary><c>--header-lines</c>: how many first input lines are kept as a header.</summary>
    public int HeaderLines { get; init; }

    /// <summary>The lines of the <c>--footer</c> text.</summary>
    public int FooterLines { get; init; }

    /// <summary>
    /// Whether fzf draws on the whole screen (its <c>fullscreen</c>): no <c>--height</c>, or a height of zero or 100%
    /// that is not adaptive.
    /// </summary>
    public bool IsFullscreen => Height is not { } height || (!height.Adaptive && (height.Size.Value == 0 || (height.Size.IsPercent && height.Size.Value == 100)));

    /// <summary>Whether the list shows a scrollbar: fzf's default bar or a non-empty <c>--scrollbar</c>.</summary>
    public bool HasScrollbar => Scrollbar is not { Length: 0 };

    /// <summary>
    /// The layout settings of parsed options, as fzf 0.76.0 leaves them: the typed sizes, borders, counter and
    /// preview window, and the header, footer, separator, scrollbar, preview command and <c>--no-input</c> as the
    /// last of each option (and its <c>--no-</c> form) sets them. A <c>--header</c> or <c>--footer</c> text counts
    /// its lines as fzf's <c>strLines</c> splits it: at each line feed, less one at the end.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="platformDefault">The platform's default border style (<see cref="FzfBorderStyles.UnixDefault"/> or <see cref="FzfBorderStyles.WindowsDefault"/>).</param>
    /// <returns>The layout settings.</returns>
    public static FzfLayoutSettings From(FzfOptions options, FzfBorderStyle platformDefault)
    {
        ArgumentNullException.ThrowIfNull(options);
        FzfSizes sizes = FzfSizes.From(options);
        FzfLayoutSettings start = new()
        {
            Layout = sizes.Layout,
            Borders = FzfBorderStyles.From(options, platformDefault),
            Margin = sizes.Margin,
            Padding = sizes.Padding,
            Height = sizes.Height,
            MinimumHeight = sizes.MinimumHeight,
            Info = FzfInfoStyle.From(options).Placement,
            Preview = FzfPreviewWindowSpec.From(options, platformDefault),
            HeaderLines = options.HeaderLines,
        };
        return options.InteractiveOrder.Aggregate(start, (settings, option) =>
            Effects.TryGetValue(option.Key, out Func<FzfLayoutSettings, string?, FzfLayoutSettings>? effect) ? effect(settings, option.Value) : settings);
    }

    private static int LineCount(string text) => (text.EndsWith('\n') ? text[..^1] : text).Split('\n').Length;
}
