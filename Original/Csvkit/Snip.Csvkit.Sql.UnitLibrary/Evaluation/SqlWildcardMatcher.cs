namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// Matches a text against a pattern of one-character tokens and one run wildcard (LIKE's <c>%</c>, GLOB's <c>*</c>),
/// over Unicode code points. On a mismatch it backtracks to the last run wildcard and lets it take one more character,
/// which is enough when the run wildcard is the only one of variable length.
/// </summary>
internal abstract class SqlWildcardMatcher(int[] text, int[] pattern)
{
    /// <summary>The pattern's code points.</summary>
    protected int[] Pattern { get; } = pattern;

    /// <summary>True when the whole text matches the whole pattern.</summary>
    internal bool Run()
    {
        int textAt = 0;
        int patternAt = 0;
        int resumePattern = -1;
        int resumeText = -1;
        while (textAt < text.Length)
        {
            if (IsAnyRun(patternAt))
            {
                resumePattern = ++patternAt;
                resumeText = textAt;
            }
            else if (TryMatchOne(patternAt, text[textAt], out int width))
            {
                patternAt += width;
                textAt++;
            }
            else if (resumePattern < 0)
            {
                return false;
            }
            else
            {
                patternAt = resumePattern;
                textAt = ++resumeText;
            }
        }

        return Enumerable.Range(patternAt, Pattern.Length - patternAt).All(IsAnyRun);
    }

    /// <summary>The pattern's code point at <paramref name="index"/>, or -1 past its end.</summary>
    protected int Peek(int index) => index < Pattern.Length ? Pattern[index] : -1;

    /// <summary>True when the pattern has a run wildcard at <paramref name="patternAt"/>.</summary>
    protected abstract bool IsAnyRun(int patternAt);

    /// <summary>Matches one text character with the pattern token at <paramref name="patternAt"/> (none past the end).</summary>
    /// <param name="patternAt">Where the token starts.</param>
    /// <param name="character">The text's code point.</param>
    /// <param name="width">How many pattern code points the token takes.</param>
    /// <returns>True on a match.</returns>
    protected abstract bool TryMatchOne(int patternAt, int character, out int width);
}
