using System.Globalization;
using System.Text;

namespace Snip.Gdu.Options;

/// <summary>
/// pflag's <c>readAsCSV</c>: the first record of Go's <c>encoding/csv</c> reader over a flag's
/// value, which splits a string slice flag on commas and honours double quotes.
/// </summary>
internal static class GoCsv
{
    /// <summary>Splits <paramref name="text"/> into fields; returns the error text on failure, else null.</summary>
    public static string? ReadRecord(string text, out IReadOnlyList<string> fields)
    {
        List<string> read = [];
        fields = read;
        if (text.Length == 0)
        {
            return null;
        }

        int position = 0;
        while (true)
        {
            string? error = text[position..].StartsWith('"')
                ? ReadQuoted(text, ref position, out string field)
                : ReadBare(text, ref position, out field);
            if (error is not null)
            {
                return error;
            }

            read.Add(field);
            if (position >= text.Length || text[position] == '\n')
            {
                return null;
            }

            position++;
        }
    }

    private static string? ReadBare(string text, ref int position, out string field)
    {
        int start = position;
        while (position < text.Length && text[position] is not (',' or '\n'))
        {
            if (text[position] == '"')
            {
                field = "";
                return Error(position, "bare \" in non-quoted-field");
            }

            position++;
        }

        field = text[start..position];
        return null;
    }

    private static string? ReadQuoted(string text, ref int position, out string field)
    {
        StringBuilder value = new();
        position++;
        while (position < text.Length)
        {
            if (!IsQuoteAt(text, position))
            {
                value.Append(text[position++]);
            }
            else if (IsQuoteAt(text, position + 1))
            {
                value.Append('"');
                position += 2;
            }
            else
            {
                position++;
                field = value.ToString();
                return EndsField(text, position) ? null : Error(position - 1, "extraneous or missing \" in quoted-field");
            }
        }

        field = "";
        return Error(position, "extraneous or missing \" in quoted-field");
    }

    private static bool IsQuoteAt(string text, int position) => position < text.Length && text[position] == '"';

    private static bool EndsField(string text, int position) => position >= text.Length || text[position] is ',' or '\n';

    private static string Error(int position, string message) =>
        string.Create(CultureInfo.InvariantCulture, $"parse error on line 1, column {position + 1}: {message}");
}
