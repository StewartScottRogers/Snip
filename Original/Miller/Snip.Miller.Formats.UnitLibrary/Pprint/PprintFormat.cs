using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Pprint;

/// <summary>Miller's PPRINT format: a header line and data lines with columns padded to line up.</summary>
public static class PprintFormat
{
    /// <summary>Gets PPRINT's default separators: a space between fields, runs of which count as one when reading, and a line feed between records.</summary>
    public static FormatSeparatorDefaults Separators { get; } = new(" ", " ", "\n", AllowRepeatFieldSeparator: true);
}
