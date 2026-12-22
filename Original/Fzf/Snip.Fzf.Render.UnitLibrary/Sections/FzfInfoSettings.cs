using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Info;

namespace Snip.Fzf.Render.Sections;

/// <summary>The options <see cref="FzfInfoPainter"/> draws the info line with.</summary>
public sealed record FzfInfoSettings
{
    private const string UnicodeSeparator = "─";
    private const string AsciiSeparator = "-";

    private static readonly IReadOnlyList<string> UnicodeSpinner = ["⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏"];
    private static readonly IReadOnlyList<string> AsciiSpinner = ["-", "\\", "|", "/", "-", "\\", "|", "/"];

    /// <summary>fzf's defaults on a Unicode terminal: the counter on its own line, the braille spinner and a <c>─</c> separator.</summary>
    public static FzfInfoSettings Default { get; } = new();

    /// <summary>Where the counter goes and the text before an inline one (<c>--info</c>).</summary>
    public FzfInfoStyle Style { get; init; } = FzfInfoStyle.Default;

    /// <summary>The spinner's frames, all of one width (<c>--spinner</c>); empty for <c>--no-spinner</c>.</summary>
    public IReadOnlyList<string> SpinnerFrames { get; init; } = UnicodeSpinner;

    /// <summary>
    /// The text repeated to draw the separator (<c>--separator</c>), colour codes included; empty for <c>--no-separator</c>.
    /// The layout leaves fzf's default out where a border makes it redundant.
    /// </summary>
    public string Separator { get; init; } = UnicodeSeparator;

    /// <summary>The columns the spinner takes.</summary>
    internal int SpinnerWidth => SpinnerFrames.Count == 0 ? 0 : FzfDisplayWidth.Of(SpinnerFrames[0]);

    /// <summary>
    /// The settings the options leave: the last <c>--spinner</c>, <c>--separator</c> or their <c>--no-</c> forms, or else the
    /// defaults for a Unicode or <c>--no-unicode</c> terminal. <c>--style</c> resets the separator: to none for
    /// <c>minimal</c>, to the default for the others.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The settings.</returns>
    public static FzfInfoSettings From(FzfOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        bool unicode = options.InteractiveOrder.LastOrDefault(option => option.Key is "unicode" or "no-unicode").Key != "no-unicode";
        string? spinner = options.InteractiveOrder.Aggregate((string?)null, ApplySpinner);
        string? separator = options.InteractiveOrder.Aggregate((string?)null, ApplySeparator);
        return new FzfInfoSettings
        {
            Style = FzfInfoStyle.From(options),
            SpinnerFrames = spinner is null ? DefaultSpinner(unicode) : FramesOf(spinner),
            Separator = separator ?? DefaultSeparator(unicode),
        };
    }

    private static IReadOnlyList<string> DefaultSpinner(bool unicode) => unicode ? UnicodeSpinner : AsciiSpinner;

    private static string DefaultSeparator(bool unicode) => unicode ? UnicodeSeparator : AsciiSeparator;

    private static string? ApplySpinner(string? spinner, KeyValuePair<string, string?> option) => option.Key switch
    {
        "spinner" => option.Value,
        "no-spinner" => string.Empty,
        _ => spinner,
    };

    private static string? ApplySeparator(string? separator, KeyValuePair<string, string?> option) => option.Key switch
    {
        "separator" => option.Value,
        "no-separator" => string.Empty,
        "style" => option.Value!.Equals("minimal", StringComparison.OrdinalIgnoreCase) ? string.Empty : null,
        _ => separator,
    };

    /// <summary>fzf's <c>parseSpinner</c>: a frame for each grapheme of the first line, padded with spaces to the widest.</summary>
    private static IReadOnlyList<string> FramesOf(string spinner)
    {
        string[] frames = [.. FzfDisplayWidth.Graphemes(spinner.Split('\n', 2)[0])];
        int width = frames.Select(FzfDisplayWidth.OfGrapheme).DefaultIfEmpty(0).Max();
        return [.. frames.Select(frame => frame + new string(' ', width - FzfDisplayWidth.OfGrapheme(frame)))];
    }
}
