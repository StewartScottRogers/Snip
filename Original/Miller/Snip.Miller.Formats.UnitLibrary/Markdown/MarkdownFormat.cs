using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Markdown;

/// <summary>Miller's Markdown format: a table of a header row, a separator row and data rows, each cell between <c>|</c> bars.</summary>
public static class MarkdownFormat
{
    /// <summary>Gets Markdown's default separators: a line feed between records; cells always lie between <c>|</c> bars, whatever the field separator.</summary>
    public static FormatSeparatorDefaults Separators { get; } = new("|", " ", "\n", AllowRepeatFieldSeparator: false);
}
