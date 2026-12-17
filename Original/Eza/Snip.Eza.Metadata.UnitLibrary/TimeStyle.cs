using System.Diagnostics.CodeAnalysis;

namespace Snip.Eza.Metadata;

/// <summary>A parsed <c>--time-style</c>: its kind and the formats for this year's and other years' timestamps.</summary>
public sealed class TimeStyle
{
    private TimeStyle(TimeStyleKind kind, string otherYearFormat, string thisYearFormat)
    {
        Kind = kind;
        OtherYearFormat = new CustomTimeFormat(otherYearFormat);
        ThisYearFormat = new CustomTimeFormat(thisYearFormat);
    }

    /// <summary>Gets eza's default style.</summary>
    public static TimeStyle Default { get; } = new(TimeStyleKind.Default, "%e %b  %Y", "%e %b %H:%M");

    /// <summary>Gets the style's kind.</summary>
    public TimeStyleKind Kind { get; }

    /// <summary>Gets the format for a timestamp in another year than now's (unused by <see cref="TimeStyleKind.Relative"/>).</summary>
    public CustomTimeFormat OtherYearFormat { get; }

    /// <summary>Gets the format for a timestamp in now's year (unused by <see cref="TimeStyleKind.Relative"/>).</summary>
    public CustomTimeFormat ThisYearFormat { get; }

    /// <summary>
    /// Parses a <c>--time-style</c> value: <c>default</c>, <c>iso</c>, <c>long-iso</c>, <c>full-iso</c>,
    /// <c>relative</c>, or <c>+FORMAT</c> with a non-empty FORMAT. A newline in FORMAT separates the format for
    /// other years (before it) from the one for this year (after it).
    /// </summary>
    /// <param name="text">The value.</param>
    /// <param name="style">The style, when the value is valid.</param>
    /// <returns>Whether eza accepts the value; when it does not, eza exits 2 with <c>invalid value</c>.</returns>
    public static bool TryParse(string text, [NotNullWhen(true)] out TimeStyle? style)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (NamedStyles.TryGetValue(text, out style))
        {
            return true;
        }

        style = text.Length > 1 && text[0] == '+' ? Custom(text[1..]) : null;
        return style is not null;
    }

    private static readonly Dictionary<string, TimeStyle> NamedStyles = new(StringComparer.Ordinal)
    {
        ["default"] = Default,
        ["iso"] = new TimeStyle(TimeStyleKind.Iso, "%Y-%m-%d", "%m-%d %H:%M"),
        ["long-iso"] = new TimeStyle(TimeStyleKind.LongIso, "%Y-%m-%d %H:%M", "%Y-%m-%d %H:%M"),
        ["full-iso"] = new TimeStyle(TimeStyleKind.FullIso, "%Y-%m-%d %H:%M:%S.%f %z", "%Y-%m-%d %H:%M:%S.%f %z"),
        ["relative"] = new TimeStyle(TimeStyleKind.Relative, string.Empty, string.Empty),
    };

    private static TimeStyle Custom(string formats)
    {
        int newline = formats.IndexOf('\n', StringComparison.Ordinal);
        return newline < 0
            ? new TimeStyle(TimeStyleKind.Custom, formats, formats)
            : new TimeStyle(TimeStyleKind.Custom, formats[..newline], formats[(newline + 1)..]);
    }
}
