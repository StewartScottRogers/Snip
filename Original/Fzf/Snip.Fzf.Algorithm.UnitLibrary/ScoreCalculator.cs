namespace Snip.Fzf.Algorithm;

/// <summary>fzf's <c>calculateScore</c>: scores the query against a known span of the text, left to right.</summary>
internal sealed class ScoreCalculator
{
    private readonly int[] pattern;
    private readonly MatchSettings settings;
    private readonly List<int>? positions;
    private int patternIndex;
    private int score;
    private bool inGap;
    private int consecutive;
    private int firstBonus;

    private ScoreCalculator(int[] pattern, MatchSettings settings, List<int>? positions)
    {
        this.pattern = pattern;
        this.settings = settings;
        this.positions = positions;
    }

    /// <summary>Scores <paramref name="pattern"/> against the runes of <paramref name="text"/> from <paramref name="start"/> up to <paramref name="end"/>.</summary>
    /// <param name="text">The text's runes.</param>
    /// <param name="pattern">The folded query's runes; the span holds them all, in order.</param>
    /// <param name="settings">How the match runs.</param>
    /// <param name="start">The first index of the span.</param>
    /// <param name="end">The index after the span.</param>
    /// <param name="positions">Collects the matched indexes, or <see langword="null"/>.</param>
    /// <returns>The score.</returns>
    public static int Calculate(int[] text, int[] pattern, MatchSettings settings, int start, int end, List<int>? positions)
    {
        ScoreCalculator calculator = new(pattern, settings, positions);
        ScoringScheme scheme = settings.Scheme;
        CharClass previous = start > 0 ? scheme.ClassOf(text[start - 1]) : scheme.InitialCharClass;
        for (int index = start; index < end; index++)
        {
            CharClass current = scheme.ClassOf(text[index]);
            calculator.Step(index, RuneFolding.FoldForScan(text[index], settings), scheme.Bonus(previous, current));
            previous = current;
        }

        return calculator.score;
    }

    private void Step(int index, int rune, int bonus)
    {
        if (rune != this.pattern[this.patternIndex])
        {
            this.score += this.inGap ? ScoringScheme.ScoreGapExtension : ScoringScheme.ScoreGapStart;
            this.inGap = true;
            this.consecutive = 0;
            this.firstBonus = 0;
            return;
        }

        this.positions?.Add(index);
        this.score += ScoringScheme.ScoreMatch;
        int earned = this.ConsecutiveBonus(bonus);
        this.score += this.patternIndex == 0 ? earned * ScoringScheme.BonusFirstCharMultiplier : earned;
        this.inGap = false;
        this.consecutive++;
        this.patternIndex++;
    }

    private int ConsecutiveBonus(int bonus)
    {
        if (this.consecutive == 0)
        {
            this.firstBonus = bonus;
            return bonus;
        }

        if (bonus >= ScoringScheme.BonusBoundary && bonus > this.firstBonus)
        {
            this.firstBonus = bonus;
        }

        return Math.Max(Math.Max(bonus, this.firstBonus), ScoringScheme.BonusConsecutive);
    }
}
