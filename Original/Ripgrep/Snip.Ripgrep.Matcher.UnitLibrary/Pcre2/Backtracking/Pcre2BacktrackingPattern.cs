namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>A <c>-P</c> pattern that .NET cannot match as PCRE2 does, searched for by <see cref="Pcre2Machine"/> (ADR-0536).</summary>
/// <param name="program">The pattern.</param>
/// <param name="options">The time a search may take, and what cancels it.</param>
/// <param name="hasInvalidBytes">Whether the texts hold bytes that are not UTF-8.</param>
internal sealed class Pcre2BacktrackingPattern(Pcre2Program program, MatcherOptions options, bool hasInvalidBytes) : ICompiledPattern
{
    /// <inheritdoc/>
    public bool IsMatch(string text) => FindInContext(text, 0) is not null;

    /// <inheritdoc/>
    public CapturedMatch? FindInContext(string text, int start) => Find(text, 0, start);

    /// <inheritdoc/>
    public CapturedMatch? FindInRest(string text, int start) => Find(text, start, start);

    private CapturedMatch? Find(string text, int textStart, int start)
    {
        Pcre2Machine machine = new(program, text, hasInvalidBytes, options) { TextStart = textStart, SearchStart = start };
        for (int? place = start; place is int here;)
        {
            here = SkipToFirstByte(text, here);
            if (machine.Attempt(here))
            {
                return machine.Match();
            }

            place = NextPlace(machine, text, here);
        }

        return null;
    }

    /// <summary>Where to try after a place where nothing matched; null when nowhere.</summary>
    private static int? NextPlace(Pcre2Machine machine, string text, int place)
    {
        if (machine.Outcome == Pcre2Outcome.Stop || place >= text.Length)
        {
            return null;
        }

        int next = place + (char.IsSurrogatePair(text, place) ? 2 : 1);
        return machine.Outcome == Pcre2Outcome.Skip ? Math.Max(next, machine.SkipTo) : next;
    }

    /// <summary>The first place at or after one where a match can start, by its first byte; the end when there is none.</summary>
    private int SkipToFirstByte(string text, int place)
    {
        if (program.FirstBytes.Count == 0)
        {
            return place;
        }

        while (place < text.Length && !CanStartAt(text, place))
        {
            place++;
        }

        return place;
    }

    private bool CanStartAt(string text, int place) =>
        System.Text.Rune.TryGetRuneAt(text, place, out System.Text.Rune rune) && program.FirstBytes.Contains(Pcre2FirstBytes.FirstByteOf(rune.Value));
}
