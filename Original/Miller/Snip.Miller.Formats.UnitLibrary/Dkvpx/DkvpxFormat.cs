using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Dkvpx;

/// <summary>Miller's DKVPX format: <c>name=value</c> pairs joined by commas, with names and values in double quotes as CSV quotes them.</summary>
public static class DkvpxFormat
{
    /// <summary>Gets DKVPX's default separators, for reading and writing: <c>,</c> between fields, <c>=</c> between name and value, a line feed between records.</summary>
    public static FormatSeparatorDefaults Separators { get; } = new(",", "=", "\n", AllowRepeatFieldSeparator: false);
}
