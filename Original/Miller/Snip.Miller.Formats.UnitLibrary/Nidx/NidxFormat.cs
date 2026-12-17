using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Nidx;

/// <summary>Miller's NIDX format: values only, named by their position from 1.</summary>
public static class NidxFormat
{
    /// <summary>Gets NIDX's default separators: a space between fields and a line feed between records; reading with neither <c>--ifs</c> nor <c>--repifs</c> splits at runs of spaces and tabs instead.</summary>
    public static FormatSeparatorDefaults Separators { get; } = new(" ", " ", "\n", AllowRepeatFieldSeparator: false, SeparatorNames.WhitespaceRegex);
}
