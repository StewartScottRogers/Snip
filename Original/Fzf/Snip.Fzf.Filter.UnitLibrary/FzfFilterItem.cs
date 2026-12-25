using System.Text;
using Snip.Fzf.Options;
using Snip.Fzf.Query;
using Snip.Fzf.Terminal.Ansi;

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

    /// <summary>Builds the item for one input record by itself, no colour carried into it from an earlier line.</summary>
    /// <param name="index">The record's position among every record read.</param>
    /// <param name="record">The record's bytes as read.</param>
    /// <param name="settings">The filter settings.</param>
    /// <returns>The item.</returns>
    public static FzfFilterItem Create(int index, byte[] record, FzfFilterSettings settings)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(settings);
        FzfCarriedColour carried = FzfCarriedColour.None;
        return Create(index, record, settings, ref carried).Item;
    }

    /// <summary>
    /// Builds the item for the next input record of a list that is drawn, with the text the list draws: the line, or its
    /// <c>--with-nth</c> fields or filled template, colour codes included. Under <c>--ansi</c> the colours the lines before left
    /// open are set where that text begins (<see cref="FzfCarriedColour.AtText"/>), and trailing white space is still in it.
    /// </summary>
    /// <param name="index">The record's position among every record read.</param>
    /// <param name="record">The record's bytes as read.</param>
    /// <param name="settings">The filter settings.</param>
    /// <param name="carried">What the lines before left open, which becomes what this one leaves open.</param>
    /// <returns>The item and the text drawn.</returns>
    public static (FzfFilterItem Item, string Shown) CreateNext(int index, byte[] record, FzfFilterSettings settings, ref FzfCarriedColour carried)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(settings);
        (FzfFilterItem Item, string Shown) next = Create(index, record, settings, ref carried);
        if (settings.Ansi && !ShowsFields(settings))
        {
            // The filter alone never needs this: without --with-nth no colour changes what it matches or prints.
            carried = carried.After(next.Shown);
        }

        return next;
    }

    /// <summary>Builds the items of the next records of the input, carrying the colours one line leaves open into the next under <c>--ansi</c>, as fzf does.</summary>
    /// <param name="records">The records, header lines included, in input order.</param>
    /// <param name="settings">The filter settings.</param>
    /// <param name="firstIndex">The first one's position among every record read.</param>
    /// <param name="carried">What the lines before left open, which becomes what these leave open; <see cref="FzfCarriedColour.None"/> for the first of the input.</param>
    /// <returns>One item for each record.</returns>
    internal static IReadOnlyList<FzfFilterItem> CreateAll(IReadOnlyList<byte[]> records, FzfFilterSettings settings, int firstIndex, ref FzfCarriedColour carried)
    {
        List<FzfFilterItem> items = new(records.Count);
        foreach (byte[] record in records)
        {
            items.Add(Create(firstIndex + items.Count, record, settings, ref carried).Item);
        }

        return items;
    }

    /// <summary>Joins the chosen fields as they are, each keeping its delimiter, as <c>--with-nth</c> and <c>--accept-nth</c> do.</summary>
    /// <param name="fields">The record's fields.</param>
    /// <param name="ranges">The fields chosen, in order.</param>
    /// <returns>The joined text.</returns>
    internal static string JoinFields(IReadOnlyList<FzfFieldToken> fields, IReadOnlyList<FzfFieldRange> ranges) =>
        string.Concat(ranges.Select(range => FzfFieldTokenizer.Transform(fields, range).Text));

    private static (FzfFilterItem Item, string Shown) Create(int index, byte[] record, FzfFilterSettings settings, ref FzfCarriedColour carried)
    {
        string original = Encoding.UTF8.GetString(record);
        string stripped = settings.Ansi ? FzfAnsiEscapes.Strip(original) : original;
        (string matchText, string shown) = ShowsFields(settings) ? WithNthText(index, original, settings, ref carried) : (stripped, original);
        return (new FzfFilterItem(index, matchText, Print(index, record, stripped, settings)), shown);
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
    // space under a background colour stays. The text shown under --ansi keeps its codes and all its trailing white space.
    private static (string MatchText, string Shown) WithNthText(int index, string original, FzfFilterSettings settings, ref FzfCarriedColour carried)
    {
        IReadOnlyList<FzfFieldToken> fields = FzfFieldTokenizer.Tokenize(original, settings.Delimiter);
        if (settings.Ansi && fields.Count > 1)
        {
            fields = WithColourState(fields, carried.AtFirstField);
        }

        string chosen = ChosenText(index, fields, settings.WithNthTemplate, settings.WithNth, settings.Delimiter);
        if (!settings.Ansi)
        {
            string trimmed = chosen.TrimEnd();
            return (trimmed, trimmed);
        }

        string matchText = FzfAnsiCodes.StripAndTrimEnd(chosen, carried.AtText);
        carried = carried.After(chosen);
        return (matchText, chosen);
    }

    // Starts each field with a reset and the colours and attributes the line had there.
    private static List<FzfFieldToken> WithColourState(IReadOnlyList<FzfFieldToken> tokens, FzfAnsiState atFirstField)
    {
        List<FzfFieldToken> coloured = [];
        FzfAnsiState state = atFirstField;
        foreach (FzfFieldToken token in tokens)
        {
            coloured.Add(token with { Text = Reset + state.ToSequence() + token.Text });
            state = state.AfterLine(token.Text);
        }

        return coloured;
    }
}
