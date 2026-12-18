using System.Text;
using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf.Filter;

/// <summary>One candidate: its position, the text the query is matched on and the bytes printed when it matches.</summary>
/// <param name="Index">The candidate's position among the candidates, from 0.</param>
/// <param name="MatchText">The text matched and ranked: the <c>--with-nth</c> fields, without colour codes under <c>--ansi</c>.</param>
/// <param name="Printed">The bytes printed: the line as read, without colour codes under <c>--ansi</c>, or its <c>--accept-nth</c> fields.</param>
public sealed record FzfFilterItem(int Index, string MatchText, byte[] Printed)
{
    /// <summary>Builds the item for one input record.</summary>
    /// <param name="index">The candidate's position.</param>
    /// <param name="record">The record's bytes as read.</param>
    /// <param name="settings">The filter settings.</param>
    /// <returns>The item.</returns>
    public static FzfFilterItem Create(int index, byte[] record, FzfFilterSettings settings)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(settings);
        string original = Encoding.UTF8.GetString(record);
        string shown = settings.Ansi ? FzfAnsiCodes.Strip(original) : original;
        string matchText = settings.WithNth.Count > 0 ? JoinFields(original, settings.Delimiter, settings.WithNth) : original;
        return new FzfFilterItem(index, settings.Ansi ? FzfAnsiCodes.Strip(matchText) : matchText, Print(record, shown, settings));
    }

    private static byte[] Print(byte[] record, string shown, FzfFilterSettings settings)
    {
        if (settings.AcceptNth.Count > 0)
        {
            // --accept-nth joins the chosen fields as they are, then drops the delimiter (or blanks) the result ends with.
            return Encoding.UTF8.GetBytes(FzfFieldTokenizer.StripLastDelimiter(JoinFields(shown, settings.Delimiter, settings.AcceptNth), settings.Delimiter));
        }

        return settings.Ansi ? Encoding.UTF8.GetBytes(shown) : record;
    }

    // Joins the chosen fields as they are, each keeping its delimiter, as --with-nth and --accept-nth do.
    private static string JoinFields(string text, FzfFieldDelimiter delimiter, IReadOnlyList<FzfFieldRange> ranges)
    {
        IReadOnlyList<FzfFieldToken> tokens = FzfFieldTokenizer.Tokenize(text, delimiter);
        return string.Concat(ranges.Select(range => FzfFieldTokenizer.Transform(tokens, range).Text));
    }
}
