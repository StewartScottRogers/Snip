namespace Snip.Fzf.Algorithm;

/// <summary>
/// fzf's <c>exactMatchNaive</c>: finds the query as a contiguous run, preferring the occurrence with the highest
/// boundary bonus. With the boundary check (fzf's <c>ExactMatchBoundary</c>) the run must also start and end on word boundaries.
/// </summary>
internal sealed class ExactMatch
{
    private readonly int[] text;
    private readonly int[] pattern;
    private readonly MatchSettings settings;
    private readonly bool boundaryCheck;
    private int patternIndex;
    private int bonus;
    private int boundaryBonus;
    private int bestPosition = -1;
    private int bestBonus = -1;

    private ExactMatch(int[] text, int[] pattern, MatchSettings settings, bool boundaryCheck)
    {
        this.text = text;
        this.pattern = pattern;
        this.settings = settings;
        this.boundaryCheck = boundaryCheck;
    }

    /// <summary>Matches <paramref name="pattern"/> against <paramref name="text"/> as a contiguous run.</summary>
    /// <param name="text">The text's runes.</param>
    /// <param name="pattern">The folded query's runes.</param>
    /// <param name="settings">How the match runs.</param>
    /// <param name="boundaryCheck">Whether the run must start and end on word boundaries.</param>
    /// <returns>The match, or <see langword="null"/>.</returns>
    public static MatchResult? Match(int[] text, int[] pattern, MatchSettings settings, bool boundaryCheck)
    {
        if (pattern.Length == 0)
        {
            return new MatchResult(0, 0, 0, settings.WithPositions ? [] : null);
        }

        return text.Length < pattern.Length ? null : new ExactMatch(text, pattern, settings, boundaryCheck).Run();
    }

    private MatchResult? Run()
    {
        for (int index = 0; index < this.text.Length; index++)
        {
            if (!this.MatchesAt(index))
            {
                index -= this.patternIndex;
                this.patternIndex = 0;
                this.bonus = 0;
            }
            else if (++this.patternIndex == this.pattern.Length)
            {
                if (this.TakeRun(index))
                {
                    break;
                }

                index = this.RestartAfterMatch(index);
            }
        }

        return this.bestPosition < 0 ? null : this.Result(this.bestPosition);
    }

    // A whole run matched ending at the index: keeps it when its bonus is the best so far, and returns whether it
    // starts on a boundary, which ends the search.
    private bool TakeRun(int index)
    {
        if (this.bonus > this.bestBonus)
        {
            this.bestPosition = index;
            this.bestBonus = this.bonus;
        }

        return this.bonus >= ScoringScheme.BonusBoundary;
    }

    // A whole run matched without a boundary bonus: search again from the run's second character.
    private int RestartAfterMatch(int index)
    {
        int restart = index - (this.patternIndex - 1);
        this.patternIndex = 0;
        this.bonus = 0;
        return restart;
    }

    private bool MatchesAt(int index)
    {
        int textIndex = FuzzyMatchV1.IndexAt(index, this.text.Length, this.settings.Forward);
        int queryIndex = FuzzyMatchV1.IndexAt(this.patternIndex, this.pattern.Length, this.settings.Forward);
        if (RuneFolding.FoldForScan(this.text[textIndex], this.settings) != this.pattern[queryIndex])
        {
            return false;
        }

        if (queryIndex == 0)
        {
            this.bonus = this.settings.Scheme.BonusAt(this.text, textIndex);
        }

        return !this.boundaryCheck || this.IsOnBoundary(textIndex, queryIndex);
    }

    private bool IsOnBoundary(int textIndex, int queryIndex)
    {
        this.UpdateBoundaryBonus(textIndex, queryIndex);
        if (this.boundaryBonus < ScoringScheme.BonusBoundary)
        {
            return false;
        }

        bool startOk = queryIndex != 0 || this.EndsWord(textIndex - 1);
        return startOk && (queryIndex != this.pattern.Length - 1 || this.EndsWord(textIndex + 1));
    }

    // Whether the character at the index is outside the text or ends a word (white space, non-word or delimiter).
    private bool EndsWord(int textIndex) =>
        textIndex < 0 || textIndex >= this.text.Length || this.settings.Scheme.ClassOf(this.text[textIndex]) <= CharClass.Delimiter;

    private void UpdateBoundaryBonus(int textIndex, int queryIndex)
    {
        if (this.settings.Forward)
        {
            this.boundaryBonus = queryIndex == 0 ? this.bonus : this.boundaryBonus;
            return;
        }

        if (queryIndex == this.pattern.Length - 1)
        {
            this.boundaryBonus = textIndex < this.text.Length - 1 ? this.settings.Scheme.BonusAt(this.text, textIndex + 1) : this.settings.Scheme.BonusBoundaryWhite;
        }
    }

    private MatchResult Result(int bestPosition)
    {
        int length = this.pattern.Length;
        (int start, int end) = this.settings.Forward
            ? (bestPosition - length + 1, bestPosition + 1)
            : (this.text.Length - (bestPosition + 1), this.text.Length - (bestPosition - length + 1));
        int score = this.boundaryCheck
            ? this.BoundaryScore(start, end)
            : ScoreCalculator.Calculate(this.text, this.pattern, this.settings, start, end, null);
        return new MatchResult(start, end, score, this.settings.WithPositions ? [.. Enumerable.Range(start, length)] : null);
    }

    private int BoundaryScore(int start, int end)
    {
        int score = this.bonus;
        int deduct = this.bonus - ScoringScheme.BonusBoundary + 1;
        if (start > 0 && this.text[start - 1] == '_')
        {
            score -= deduct + 1;
            deduct = 1;
        }

        if (end < this.text.Length && this.text[end] == '_')
        {
            score -= deduct;
        }

        int length = this.pattern.Length;
        return score + (ScoringScheme.ScoreMatch * length) + (this.settings.Scheme.BonusBoundaryWhite * (length + 1));
    }
}
