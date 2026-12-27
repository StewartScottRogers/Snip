using System.Globalization;

namespace Snip.Ripgrep.Matcher.PlainTexts;

/// <summary>A match of a plain text, which has no groups but the whole match.</summary>
/// <param name="span">Where it lies.</param>
internal sealed class PlainTextMatch(MatchSpan span) : CapturedMatch
{
    /// <inheritdoc/>
    public override MatchSpan Span => span;

    /// <inheritdoc/>
    public override MatchSpan? FindGroup(string name) =>
        int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number == 0 ? span : null;
}
