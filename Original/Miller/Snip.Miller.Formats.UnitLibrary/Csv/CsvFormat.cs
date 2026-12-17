using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Csv;

/// <summary>Miller's CSV and CSV-lite formats: a header line of field names, then one line of values per record.</summary>
public static class CsvFormat
{
    /// <summary>The file name Miller's errors give for standard input.</summary>
    public const string StandardInputName = "(stdin)";

    /// <summary>Gets CSV's and CSV-lite's default separators, for reading and writing: <c>,</c> between fields, a line feed between records.</summary>
    public static FormatSeparatorDefaults Separators { get; } = new(",", "=", "\n", AllowRepeatFieldSeparator: false);

    /// <summary>Removes a byte order mark from the start of the input's first line, as Miller does.</summary>
    /// <param name="line">The first line.</param>
    /// <returns>The line without the mark.</returns>
    internal static string WithoutByteOrderMark(string line) => line.StartsWith('\uFEFF') ? line[1..] : line;
}
