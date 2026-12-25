namespace Snip.Ripgrep.Matcher.Supplementary;

/// <summary>A text in which one surrogate stands for each character past U+FFFF, and where these were.</summary>
/// <param name="characters">The text.</param>
/// <param name="places">Where each of them starts in the text it was made from, ascending.</param>
internal sealed class TextWithStandIns(string characters, List<int> places)
{
    /// <summary>The text.</summary>
    public string Characters => characters;

    /// <summary>The place in it of a place in the text it was made from.</summary>
    /// <param name="index">The place there.</param>
    public int PlaceOf(int index) => index - CountBefore(index, 0);

    /// <summary>A match in the text it was made from.</summary>
    /// <param name="match">The match in it.</param>
    public CapturedMatch InOriginal(CapturedMatch match) => new OriginalMatch(match, this);

    private MatchSpan InOriginal(MatchSpan span)
    {
        int start = OriginalPlaceOf(span.Index);
        return new MatchSpan(start, OriginalPlaceOf(span.Index + span.Length) - start);
    }

    private int OriginalPlaceOf(int index) => index + CountBefore(index, 1);

    /// <summary>How many of the characters start before a place, each moved back by what those before it take up less.</summary>
    /// <param name="index">The place.</param>
    /// <param name="saved">How much less each takes up.</param>
    private int CountBefore(int index, int saved)
    {
        int low = 0;
        int high = places.Count;
        while (low < high)
        {
            int middle = (low + high) / 2;
            (low, high) = places[middle] - (middle * saved) < index ? (middle + 1, high) : (low, middle);
        }

        return low;
    }

    private sealed class OriginalMatch(CapturedMatch match, TextWithStandIns text) : CapturedMatch
    {
        /// <inheritdoc/>
        public override MatchSpan Span { get; } = text.InOriginal(match.Span);

        /// <inheritdoc/>
        public override MatchSpan? FindGroup(string name) => match.FindGroup(name) is MatchSpan group ? text.InOriginal(group) : null;
    }
}
