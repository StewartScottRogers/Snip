namespace Snip.Miller.Formats.Abstractions;

/// <summary>Splits input text into the text of each record at the record separator, as Miller's line-oriented readers do.</summary>
internal static class RecordTextSplitter
{
    private const int BufferLength = 65536;

    /// <summary>Splits the input lazily. A record separator of line feed (or carriage return and line feed) ends a record at each line feed and drops a carriage return before it (an unterminated last record keeps its carriage return); any other separator ends a record exactly where it occurs. An empty piece after the last separator is not a record.</summary>
    /// <param name="input">The input.</param>
    /// <param name="recordSeparator">The record separator.</param>
    /// <returns>The text of each record, without its separator.</returns>
    /// <exception cref="MillerFormatException">The record separator is empty.</exception>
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
        char[] buffer = new char[BufferLength];
        string carry = string.Empty;
        int read;
        while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
        {
            string text = string.Concat(carry, new string(buffer, 0, read));
            int start = 0;
            int at;
            while ((at = text.IndexOf(separator, start, StringComparison.Ordinal)) >= 0)
            {
                yield return Trim(text[start..at], dropCarriageReturn);
                start = at + separator.Length;
            }

            carry = text[start..];
        }

        if (carry.Length > 0)
        {
            yield return carry;
        }
    }

    private static string Trim(string record, bool dropCarriageReturn) =>
        dropCarriageReturn && record.EndsWith('\r') ? record[..^1] : record;
}
