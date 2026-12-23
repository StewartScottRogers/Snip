using System.Text.RegularExpressions;
using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Xtab;

/// <summary>Splits one XTAB line into its field name and value at the pair separator, as Miller's XTAB reader does.</summary>
internal sealed class XtabPairSplitter
{
    private readonly string separator;
    private readonly Regex? regex;

    private XtabPairSplitter(string separator, Regex? regex)
    {
        this.separator = separator;
        this.regex = regex;
    }

    /// <summary>Creates a splitter at the text separator, where a run of separators after the name counts as one.</summary>
    /// <param name="separator">The pair separator (<c>--ips</c>).</param>
    /// <returns>The splitter.</returns>
    public static XtabPairSplitter AtText(string separator) => new(separator, null);

    /// <summary>Creates a splitter at the first match of a regular expression (<c>--ips-regex</c>).</summary>
    /// <param name="pattern">The Go regular expression.</param>
    /// <returns>The splitter.</returns>
    /// <exception cref="MillerFormatException">The pattern does not parse.</exception>
    public static XtabPairSplitter AtRegex(string pattern) => new(string.Empty, SeparatorRegex.Compile(pattern));

    /// <summary>
    /// Splits a line that is not empty. A line that starts with the separator has an empty name and the rest, after
    /// every leading separator, as its value; a line without a separator is a name with an empty value. Past the first
    /// separator, Miller steps one character at a time while the separator still starts there, so a separator of more
    /// than one character can leave part of itself at the start of the value.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <returns>The field name and value.</returns>
    public (string Name, string Value) Split(string line)
    {
        if (this.regex is not null)
        {
            List<string> pieces = SeparatorRegex.Split(this.regex, line, 2);
            return pieces.Count == 2 ? (pieces[0], pieces[1]) : (pieces[0], string.Empty);
        }

        return this.separator.Length == 0 ? (line, string.Empty) : this.SplitAtText(line);
    }

    private (string Name, string Value) SplitAtText(string line)
    {
        if (line.StartsWith(this.separator, StringComparison.Ordinal))
        {
            int valueStart = 0;
            while (this.SeparatorStartsAt(line, valueStart))
            {
                valueStart += this.separator.Length;
            }

            return (string.Empty, line[valueStart..]);
        }

        int nameEnd = line.IndexOf(this.separator, StringComparison.Ordinal);
        if (nameEnd < 0)
        {
            return (line, string.Empty);
        }

        int start = nameEnd + this.separator.Length;
        while (this.SeparatorStartsAt(line, start))
        {
            start++;
        }

        return (line[..nameEnd], line[start..]);
    }

    private bool SeparatorStartsAt(string line, int index) =>
        line.AsSpan(index).StartsWith(this.separator, StringComparison.Ordinal);
}
