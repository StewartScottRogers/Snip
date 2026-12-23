using System.Text;
using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf.Filter;

/// <summary>One candidate: its record's position, the text the query is matched on and the bytes printed when it matches.</summary>
/// <param name="Index">The record's position among every record read, header lines included, from 0: what <c>{n}</c> stands for in a template.</param>
/// <param name="MatchText">
/// The text matched and ranked: the line, or its <c>--with-nth</c> fields or filled template without the white space they end with (unless a
/// background colour covers it under <c>--ansi</c>); without colour codes under <c>--ansi</c>.
/// </param>
/// <param name="Printed">The bytes printed: the line as read, without colour codes under <c>--ansi</c>, or its <c>--accept-nth</c> fields or filled template.</param>
public sealed record FzfFilterItem(int Index, string MatchText, byte[] Printed)
{
    // fzf's transformItem starts each field of a line of two or more with a reset and the colour state the line had there.
    private const string Reset = "\u001b[m";
    private const string BackgroundSet = "\u001b[m\u001b[40m";

    /// <summary>Builds the item for one input record by itself, no colour carried into it from an earlier line.</summary>
    /// <param name="index">The record's position among every record read.</param>
    /// <param name="record">The record's bytes as read.</param>
    /// <param name="settings">The filter settings.</param>
    /// <returns>The item.</returns>
    public static FzfFilterItem Create(int index, byte[] record, FzfFilterSettings settings)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(settings);
        FzfCarriedBackground carried = default;
        return Create(index, record, settings, ref carried);
    }

    /// <summary>Builds the items of the whole input, carrying a background colour one line leaves open into the next under <c>--ansi</c>, as fzf does.</summary>
    /// <param name="records">Every record read, header lines included, in input order.</param>
    /// <param name="settings">The filter settings.</param>
    /// <returns>One item for each record.</returns>
    internal static IReadOnlyList<FzfFilterItem> CreateAll(IReadOnlyList<byte[]> records, FzfFilterSettings settings)
    {
        List<FzfFilterItem> items = new(records.Count);
        FzfCarriedBackground carried = default;
        foreach (byte[] record in records)
        {
            items.Add(Create(items.Count, record, settings, ref carried));
        }

        return items;
    }

    /// <summary>Joins the chosen fields as they are, each keeping its delimiter, as <c>--with-nth</c> and <c>--accept-nth</c> do.</summary>
    /// <param name="fields">The record's fields.</param>
    /// <param name="ranges">The fields chosen, in order.</param>
    /// <returns>The joined text.</returns>
    internal static string JoinFields(IReadOnlyList<FzfFieldToken> fields, IReadOnlyList<FzfFieldRange> ranges) =>
        string.Concat(ranges.Select(range => FzfFieldTokenizer.Transform(fields, range).Text));

    private static FzfFilterItem Create(int index, byte[] record, FzfFilterSettings settings, ref FzfCarriedBackground carried)
    {
        string original = Encoding.UTF8.GetString(record);
        string shown = settings.Ansi ? FzfAnsiCodes.Strip(original) : original;
        string matchText = ShowsFields(settings) ? WithNthText(index, original, settings, ref carried) : shown;
        return new FzfFilterItem(index, matchText, Print(index, record, shown, settings));
    }

    private static bool ShowsFields(FzfFilterSettings settings) => settings.WithNthTemplate is not null || settings.WithNth.Count > 0;

    private static bool PrintsFields(FzfFilterSettings settings) => settings.AcceptNthTemplate is not null || settings.AcceptNth.Count > 0;

    private static byte[] Print(int index, byte[] record, string shown, FzfFilterSettings settings)
    {
        if (PrintsFields(settings))
        {
            // --accept-nth drops the delimiter (or blanks) the joined fields or the filled template end with.
            IReadOnlyList<FzfFieldToken> fields = FzfFieldTokenizer.Tokenize(shown, settings.Delimiter);
            string chosen = ChosenText(index, fields, settings.AcceptNthTemplate, settings.AcceptNth, settings.Delimiter);
            return Encoding.UTF8.GetBytes(FzfFieldTokenizer.StripLastDelimiter(chosen, settings.Delimiter));
        }

        return settings.Ansi ? Encoding.UTF8.GetBytes(shown) : record;
    }

    private static string ChosenText(int index, IReadOnlyList<FzfFieldToken> fields, FzfFieldTemplate? template, IReadOnlyList<FzfFieldRange> ranges, FzfFieldDelimiter delimiter) =>
        template is null ? JoinFields(fields, ranges) : template.Fill(fields, index, delimiter);

    // fzf's transformItem: joins the --with-nth fields or fills the template, then trims the white space the text ends
    // with. Under --ansi each field of a line of two or more first carries the line's colour state, and trailing white
    // space under a background colour stays.
    private static string WithNthText(int index, string original, FzfFilterSettings settings, ref FzfCarriedBackground carried)
    {
        IReadOnlyList<FzfFieldToken> fields = FzfFieldTokenizer.Tokenize(original, settings.Delimiter);
        if (settings.Ansi && fields.Count > 1)
        {
            fields = WithColourState(fields, carried.AtFirstField);
        }

        string chosen = ChosenText(index, fields, settings.WithNthTemplate, settings.WithNth, settings.Delimiter);
        if (!settings.Ansi)
        {
            return chosen.TrimEnd();
        }

        string matchText = FzfAnsiCodes.StripAndTrimEnd(chosen, carried.AtText);
        carried = carried.After(chosen);
        return matchText;
    }

    // Starts each field with a reset and, when the line had a background colour there, a background colour.
    private static List<FzfFieldToken> WithColourState(IReadOnlyList<FzfFieldToken> tokens, bool backgroundAtStart)
    {
        List<FzfFieldToken> coloured = [];
        bool background = backgroundAtStart;
        foreach (FzfFieldToken token in tokens)
        {
            coloured.Add(token with { Text = (background ? BackgroundSet : Reset) + token.Text });
            background = FzfAnsiCodes.BackgroundAtEnd(token.Text, background);
        }

        return coloured;
    }
}
