using System.Text;
using Snip.Fzf.Filter;

namespace Snip.Fzf.Session.Items;

/// <summary>
/// One candidate of the live finder, as fzf 0.76.0's <c>Item</c> (<c>src/item.go</c>) holds it: the headless filter's
/// item (index, match text, printed bytes) with the text as read and the shown text's colour codes kept for drawing.
/// </summary>
/// <param name="FilterItem">The item the ranking works on (<see cref="FzfRanking"/>, <see cref="FzfMatchOrder"/>).</param>
/// <param name="OriginalText">The record as read, colour codes included: what <c>{}</c> stands for.</param>
/// <param name="ColoredText">
/// The shown text with its colour codes kept: the <c>--with-nth</c> fields joined or template filled (or the whole record), which the
/// renderer parses into colour spans under <c>--ansi</c>. Without <c>--ansi</c> it is drawn as it is, codes and all.
/// </param>
public sealed record FzfSessionItem(FzfFilterItem FilterItem, string OriginalText, string ColoredText)
{
    /// <summary>Gets the item's position among every record read, header lines included, from 0 (fzf's <c>{n}</c>).</summary>
    public int Index => FilterItem.Index;

    /// <summary>
    /// Gets the text the query is matched on and the list shows: the <c>--with-nth</c> fields joined or template filled, with trailing
    /// white space trimmed, or the whole record; without colour codes under <c>--ansi</c>.
    /// </summary>
    public string MatchText => FilterItem.MatchText;

    /// <summary>Gets the bytes printed when the item is accepted: the record (without colour codes under <c>--ansi</c>) or its <c>--accept-nth</c> fields or filled template.</summary>
    public IReadOnlyList<byte> Printed => FilterItem.Printed;

    // Invalid UTF-8 is lost in OriginalText, so the item is built again from what was read.
    private byte[]? Record { get; init; }

    /// <summary>Gets a value indicating whether the shown text spans several lines, as a <c>--read0</c> record with a newline does.</summary>
    public bool IsMultiLine => MatchText.Contains('\n', StringComparison.Ordinal);

    /// <summary>Builds the item for one record, as fzf's item builder in <c>src/core.go</c> does.</summary>
    /// <param name="index">The record's position among every record read.</param>
    /// <param name="record">The record's bytes as read, its delimiter removed.</param>
    /// <param name="settings">How items are matched, shown and printed.</param>
    /// <returns>The item.</returns>
    public static FzfSessionItem Create(int index, byte[] record, FzfFilterSettings settings)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(settings);
        FzfFilterItem filterItem = FzfFilterItem.Create(index, record, settings);
        string originalText = Encoding.UTF8.GetString(record);
        if (settings.WithNth.Count == 0 && settings.WithNthTemplate is null)
        {
            return new FzfSessionItem(filterItem, originalText, originalText) { Record = record };
        }

        // The filter item already holds fzf's trimmed --with-nth match text; the colour codes stay for drawing.
        string coloredText = FzfFilterItem.Create(index, record, settings with { Ansi = false, AcceptNth = [], AcceptNthTemplate = null }).MatchText;
        return new FzfSessionItem(filterItem, originalText, coloredText) { Record = record };
    }

    /// <summary>Builds the same record's item again under other settings, as <c>change-with-nth</c> does.</summary>
    /// <param name="settings">How items are matched, shown and printed from now on.</param>
    /// <returns>The item, at the same position.</returns>
    public FzfSessionItem ShownWith(FzfFilterSettings settings) => Create(Index, Record ?? Encoding.UTF8.GetBytes(OriginalText), settings);
}
