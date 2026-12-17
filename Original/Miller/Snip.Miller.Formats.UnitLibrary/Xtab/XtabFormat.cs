using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Xtab;

/// <summary>Miller's XTAB format: one field per line, its name then its value, and a blank line between records.</summary>
public static class XtabFormat
{
    /// <summary>
    /// Gets XTAB's default separators: a line feed ends each field's line (<c>--ifs</c>, <c>--ofs</c>) and a space
    /// parts a name from its value (<c>--ips</c>, <c>--ops</c>). XTAB reads and writes no record separator, since a
    /// blank line parts records, so the record separator here is a line feed that neither reader nor writer uses.
    /// </summary>
    public static FormatSeparatorDefaults Separators { get; } = new("\n", " ", "\n", AllowRepeatFieldSeparator: false);
}
