using Snip.Fzf.Options;
using Snip.Fzf.Query;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.ListAdvanced;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Turns results into what the list draws: their colours under <c>--ansi</c>, matched runes, <c>--nth</c> fields and frozen fields.</summary>
/// <param name="options">The parsed options.</param>
internal sealed class FzfListEntries(FzfOptions options)
{
    private readonly FzfFieldDelimiter delimiter = FzfFieldDelimiter.FromOption(options.Delimiter);

    /// <summary>Gets or sets the fields the query is matched on, which <c>change-nth</c> changes.</summary>
    public IReadOnlyList<FzfFieldRange> Nth { get; set; } = options.Nth;

    /// <summary>Gets a value indicating whether the query matches on the whole line, so that no <c>--nth</c> field stands out.</summary>
    public bool NthCoversWholeLine => Nth.Count == 0 || Nth.Any(range => range is { Begin: null or 1, End: null or -1 });

    /// <summary>An item as the list or the header draws it.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The drawn item.</returns>
    public FzfListItem Plain(FzfSessionItem item) => options.Ansi ? Coloured(item) : new FzfListItem(item.MatchText);

    /// <summary>A result as the list draws it.</summary>
    /// <param name="matched">The result.</param>
    /// <param name="isSelected">Whether it is marked.</param>
    /// <param name="settings">The list's settings, which tell whether fields are frozen.</param>
    /// <returns>The drawn result.</returns>
    public FzfAdvancedListItem Of(FzfMatchedItem matched, bool isSelected, FzfAdvancedListSettings settings)
    {
        FzfListItem item = Plain(matched.Item) with
        {
            MatchPositions = matched.Match?.Positions,
            NthRanges = [.. FzfFieldTokenizer.SelectFields(matched.Item.MatchText, delimiter, Nth).Select(field => RangeOf(field.PrefixLength, field.Text.TrimEnd()))],
            IsSelected = isSelected,
        };
        bool freezes = settings.FreezeLeft > 0 || settings.FreezeRight > 0;
        return new FzfAdvancedListItem(item) { Fields = freezes ? FieldsOf(matched.Item.MatchText) : [] };
    }

    // The match text is the drawn text without the trailing white space fzf trims; a line that ESC[K fills to its end is not trimmed.
    private static FzfListItem Coloured(FzfSessionItem item)
    {
        FzfListItem drawn = FzfListItem.FromAnsi(item.ColoredText, item.ColourAtStart);
        bool isTrimmed = drawn.LineFills.Count == 0 && drawn.Text.StartsWith(item.MatchText, StringComparison.Ordinal);
        return isTrimmed ? drawn with { Text = item.MatchText } : drawn;
    }

    private static FzfRuneRange RangeOf(int start, string text) => new(start, start + LengthOf(text));

    private static int LengthOf(string text) => text.EnumerateRunes().Count();

    private IReadOnlyList<FzfItemField> FieldsOf(string text) =>
        [.. FzfFieldTokenizer.Tokenize(text, delimiter).Select(field => new FzfItemField(RangeOf(field.PrefixLength, field.Text), DelimiterLengthOf(field.Text)))];

    private int DelimiterLengthOf(string field) =>
        delimiter.IsAwk ? 0 : LengthOf(field[FzfFieldTokenizer.StripLastDelimiter(field, delimiter).Length..].TrimStart());
}
