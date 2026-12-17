using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Dkvp;

/// <summary>Miller's DKVP format: <c>name=value</c> pairs joined by commas, one record per line.</summary>
public static class DkvpFormat
{
    /// <summary>Gets DKVP's default separators, for reading and writing: <c>,</c> between fields, <c>=</c> between name and value, a line feed between records.</summary>
    public static FormatSeparatorDefaults Separators { get; } = new(",", "=", "\n", AllowRepeatFieldSeparator: false);
}
