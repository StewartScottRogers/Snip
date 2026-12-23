namespace Snip.Miller.Formats.Abstractions;

/// <summary>Splits input text into the text of each record at the record separator, as Miller's line-oriented readers do.</summary>
internal static class RecordTextSplitter
{
    /// <summary>Splits the input lazily. A record separator of line feed (or carriage return and line feed) ends a record at each line feed and drops a carriage return before it (an unterminated last record keeps its carriage return); any other separator ends a record exactly where it occurs. An empty piece after the last separator is not a record. An input that fails as it is read, as damaged compressed data does, ends there without an error, and an unterminated record before that is dropped, as in mlr.</summary>
    /// <param name="input">The input.</param>
    /// <param name="recordSeparator">The record separator.</param>
    /// <returns>The text of each record, without its separator.</returns>
    /// <exception cref="MillerFormatException">The record separator is empty, or a record is longer than a .NET string can be.</exception>
    public static IEnumerable<string> Split(TextReader input, string recordSeparator)
    {
        if (recordSeparator.Length == 0)
        {
            throw new MillerFormatException("mlr: empty IRS");
        }

        bool lineFeed = recordSeparator is "\n" or "\r\n";
        return SplitAt(input, lineFeed ? "\n" : recordSeparator, lineFeed);
    }

    private static IEnumerable<string> SplitAt(TextReader input, string separator, bool dropCarriageReturn)
    {
        RecordTextWindow window = new(input, separator, RecordTextLimit.LongestText);
        while (window.ReadToSeparator() is { } record)
        {
            yield return dropCarriageReturn && record.EndsWith('\r') ? record[..^1] : record;
        }

        string rest = window.Rest();
        if (rest.Length > 0)
        {
            yield return rest;
        }
    }
}
