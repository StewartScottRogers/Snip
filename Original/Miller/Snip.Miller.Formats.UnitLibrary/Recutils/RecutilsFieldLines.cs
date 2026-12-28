using System.Text;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FixedWidth;

namespace Snip.Miller.Formats.Recutils;

/// <summary>
/// The fields of one recutils stanza, by the rules of mlr 6.24.0: a line that ends in a backslash is joined to the next;
/// then <c>Name: value</c> is a field, <c>Name:</c> one with an empty value, and a line that starts with <c>+</c> puts another
/// line, less one space after the <c>+</c>, on the value before it.
/// </summary>
internal static class RecutilsFieldLines
{
    /// <summary>Reads the fields of a stanza.</summary>
    /// <param name="lines">The stanza's lines.</param>
    /// <returns>The names and values, in order.</returns>
    /// <exception cref="MillerFormatException">A line has no <c>: </c>, or a <c>+</c> line has no field before it.</exception>
    public static IReadOnlyList<(string Name, string Value)> Parse(IReadOnlyList<string> lines)
    {
        List<(string Name, StringBuilder Value)> fields = [];
        foreach (string line in Joined(lines))
        {
            if (line.StartsWith('+'))
            {
                Continue(fields, line);
            }
            else
            {
                fields.Add(Field(line));
            }
        }

        return [.. fields.Select(field => (field.Name, field.Value.ToString()))];
    }

    private static IEnumerable<string> Joined(IReadOnlyList<string> lines)
    {
        StringBuilder pending = new();
        bool isPending = false;
        foreach (string line in lines)
        {
            if (line.EndsWith('\\'))
            {
                pending.Append(line, 0, line.Length - 1);
                isPending = true;
                continue;
            }

            yield return isPending ? pending.Append(line).ToString() : line;
            pending.Clear();
            isPending = false;
        }

        // A backslash on the stanza's last line has nothing to join, and is dropped.
        if (isPending)
        {
            yield return pending.ToString();
        }
    }

    private static void Continue(List<(string Name, StringBuilder Value)> fields, string line)
    {
        if (fields.Count == 0)
        {
            throw new MillerFormatException($"mlr: recutils: continuation line {GoQuotedText.Quote(line)} has no preceding field in this record");
        }

        // An empty value takes the line as it is: no line feed goes before it.
        StringBuilder value = fields[^1].Value;
        if (value.Length > 0)
        {
            value.Append('\n');
        }

        int start = line.StartsWith("+ ", StringComparison.Ordinal) ? 2 : 1;
        value.Append(line, start, line.Length - start);
    }

    private static (string Name, StringBuilder Value) Field(string line)
    {
        int colon = line.IndexOf(':', StringComparison.Ordinal);
        if (colon < 0)
        {
            throw new MillerFormatException($"mlr: recutils: missing \":\" field separator in line {GoQuotedText.Quote(line)}");
        }

        string rest = line[(colon + 1)..];
        if (rest.Length == 0)
        {
            return (line[..colon], new StringBuilder());
        }

        return rest[0] == ' '
            ? (line[..colon], new StringBuilder(rest[1..]))
            : throw new MillerFormatException($"mlr: recutils: missing \": \" field separator in line {GoQuotedText.Quote(line)}");
    }
}
