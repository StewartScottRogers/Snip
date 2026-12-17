using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Tsv;

/// <summary>Miller's TSV format: a header line of field names, then one line of values per record, fields joined by tabs, with tab, line feed, carriage return and backslash written as backslash escapes.</summary>
public static class TsvFormat
{
    /// <summary>The name Miller gives standard input in its error messages.</summary>
    public const string StandardInputName = "(stdin)";

    /// <summary>Gets TSV's separators, which Miller does not let the options change apart from a carriage return before each line feed: a tab between fields, a line feed between records.</summary>
    public static FormatSeparatorDefaults Separators { get; } = new("\t", "=", "\n", AllowRepeatFieldSeparator: false);

    /// <summary>Tells whether a record separator is one TSV accepts: a line feed, or a carriage return and line feed.</summary>
    /// <param name="separator">The record separator.</param>
    /// <returns><see langword="true"/> for <c>\n</c> or <c>\r\n</c>.</returns>
    internal static bool IsLineEnding(string separator) => separator is "\n" or "\r\n";
}
