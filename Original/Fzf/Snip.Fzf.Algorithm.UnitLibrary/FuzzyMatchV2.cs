namespace Snip.Fzf.Algorithm;

/// <summary>
/// fzf's <c>FuzzyMatchV2</c>: a Smith-Waterman style dynamic programme that finds the highest-scoring placement of the
/// query's characters, in order, in the text. It falls back to <see cref="FuzzyMatchV1"/> where fzf does.
/// </summary>
internal sealed class FuzzyMatchV2
{
    /// <summary>The capacity of fzf's 16-bit slab: a text and query whose cells exceed it fall back to v1.</summary>
    internal const int SlabCapacity = 100 * 1024;

    private readonly int[] text;
    private readonly int[] pattern;
    private readonly MatchSettings settings;
    private readonly int[] folded;
    private readonly int[] bonuses;
    private readonly int[] firstRowScores;
    private readonly int[] firstRowConsecutive;
    private readonly int[] firstOccurrences;
    private int lastIndex;
    private int maxScore;
    private int maxScorePosition;
    private int width;
    private int firstOccurrence;
    private int[] scores = [];
    private int[] consecutives = [];

    private FuzzyMatchV2(int[] text, int[] pattern, MatchSettings settings)
    {
        this.text = text;
        this.pattern = pattern;
        this.settings = settings;
        this.folded = new int[text.Length];
        this.bonuses = new int[text.Length];
        this.firstRowScores = new int[text.Length];
        this.firstRowConsecutive = new int[text.Length];
        this.firstOccurrences = new int[pattern.Length];
    }

    /// <summary>Matches <paramref name="pattern"/> against <paramref name="text"/>.</summary>
    /// <param name="text">The text's runes.</param>
    /// <param name="pattern">The folded query's runes.</param>
    /// <param name="settings">How the match runs.</param>
    /// <returns>The match, or <see langword="null"/>.</returns>
    public static MatchResult? Match(int[] text, int[] pattern, MatchSettings settings)
    {
        if (pattern.Length == 0)
        {
            return new MatchResult(0, 0, 0, settings.WithPositions ? [] : null);
        }

        if (pattern.Length > text.Length)
        {
            return null;
        }

        // fzf also falls back for a query over 1,000 runes; the text is at least as long, so the slab test already covers it.
        if ((long)text.Length * pattern.Length > SlabCapacity)
        {
            return FuzzyMatchV1.Match(text, pattern, settings);
        }

        return new FuzzyMatchV2(text, pattern, settings).Run();
    }

    private MatchResult? Run()
    {
        if (!this.ScanFirstRow())
        {
            return null;
        }

        if (this.pattern.Length == 1)
        {
            int position = this.maxScorePosition;
            return new MatchResult(position, position + 1, this.maxScore, this.settings.WithPositions ? [position] : null);
        }

        this.FillRows();
        List<int>? positions = this.settings.WithPositions ? new List<int>(this.pattern.Length) : null;
        int start = positions is null ? this.firstOccurrence : this.TracePositions(positions);
        return new MatchResult(start, this.maxScorePosition + 1, this.maxScore, positions);
    }

    // Folds the text, records each character's bonus, finds the query's first occurrence in order and scores the
    // first query character at every column. Returns whether every query character occurs.
    private bool ScanFirstRow()
    {
        ScoringScheme scheme = this.settings.Scheme;
        int patternIndex = 0;
        int previousScore = 0;
        bool inGap = false;
        CharClass previous = scheme.InitialCharClass;
        for (int column = 0; column < this.text.Length; column++)
        {
            CharClass current = scheme.ClassOf(this.text[column]);
            int rune = RuneFolding.FoldForMatrix(this.text[column], current, this.settings);
            int bonus = scheme.Bonus(previous, current);
            this.folded[column] = rune;
            this.bonuses[column] = bonus;
            previous = current;
            patternIndex = this.AdvanceOccurrence(rune, column, patternIndex);
            if (this.ScoreFirstRowCell(rune, column, bonus, ref previousScore, ref inGap))
            {
                break;
            }
        }

        return patternIndex == this.pattern.Length;
    }

    private int AdvanceOccurrence(int rune, int column, int patternIndex)
    {
        if (rune != this.pattern[Math.Min(patternIndex, this.pattern.Length - 1)])
        {
            return patternIndex;
        }

        this.lastIndex = column;
        if (patternIndex == this.pattern.Length)
        {
            return patternIndex;
        }

        this.firstOccurrences[patternIndex] = column;
        return patternIndex + 1;
    }

    // Returns true when a one-character query has found a boundary match and fzf stops scanning.
    private bool ScoreFirstRowCell(int rune, int column, int bonus, ref int previousScore, ref bool inGap)
    {
        bool stop = false;
        if (rune == this.pattern[0])
        {
            int score = ScoringScheme.ScoreMatch + (bonus * ScoringScheme.BonusFirstCharMultiplier);
            this.firstRowScores[column] = score;
            this.firstRowConsecutive[column] = 1;
            stop = this.pattern.Length == 1 && this.TakeIfBetter(score, column) && this.settings.Forward && bonus >= ScoringScheme.BonusBoundary;
            inGap = false;
        }
        else
        {
            int penalty = inGap ? ScoringScheme.ScoreGapExtension : ScoringScheme.ScoreGapStart;
            this.firstRowScores[column] = Math.Max(previousScore + penalty, 0);
            this.firstRowConsecutive[column] = 0;
            inGap = true;
        }

        previousScore = this.firstRowScores[column];
        return stop;
    }

    private bool TakeIfBetter(int score, int column)
    {
        bool better = this.settings.Forward ? score > this.maxScore : score >= this.maxScore;
        if (better)
        {
            this.maxScore = score;
            this.maxScorePosition = column;
        }

        return better;
    }

    private void FillRows()
    {
        this.firstOccurrence = this.firstOccurrences[0];
        this.width = this.lastIndex - this.firstOccurrence + 1;
        this.scores = new int[this.width * this.pattern.Length];
        this.consecutives = new int[this.width * this.pattern.Length];
        Array.Copy(this.firstRowScores, this.firstOccurrence, this.scores, 0, this.width);
        Array.Copy(this.firstRowConsecutive, this.firstOccurrence, this.consecutives, 0, this.width);
        for (int patternIndex = 1; patternIndex < this.pattern.Length; patternIndex++)
        {
            this.FillRow(patternIndex);
        }
    }

    private void FillRow(int patternIndex)
    {
        int first = this.firstOccurrences[patternIndex];
        int row = patternIndex * this.width;
        bool inGap = false;
        this.scores[row + first - this.firstOccurrence - 1] = 0;
        for (int column = first; column <= this.lastIndex; column++)
        {
            inGap = this.FillCell(patternIndex, row + column - this.firstOccurrence, column, inGap);
        }
    }

    // Scores one cell and returns whether the best path into it is a gap.
    private bool FillCell(int patternIndex, int cell, int column, bool inGap)
    {
        int gapScore = this.scores[cell - 1] + (inGap ? ScoringScheme.ScoreGapExtension : ScoringScheme.ScoreGapStart);
        (int matchScore, int consecutive) = this.pattern[patternIndex] == this.folded[column]
            ? this.ScoreMatchCell(cell, column, gapScore)
            : (0, 0);
        this.consecutives[cell] = consecutive;
        int score = Math.Max(Math.Max(matchScore, gapScore), 0);
        if (patternIndex == this.pattern.Length - 1)
        {
            this.TakeIfBetter(score, column);
        }

        this.scores[cell] = score;
        return matchScore < gapScore;
    }

    private (int Score, int Consecutive) ScoreMatchCell(int cell, int column, int gapScore)
    {
        int diagonal = cell - this.width - 1;
        int score = this.scores[diagonal] + ScoringScheme.ScoreMatch;
        int bonus = this.bonuses[column];
        int consecutive = this.consecutives[diagonal] + 1;
        if (consecutive > 1)
        {
            int firstBonus = this.bonuses[column - consecutive + 1];
            if (bonus >= ScoringScheme.BonusBoundary && bonus > firstBonus)
            {
                consecutive = 1;
            }
            else
            {
                bonus = Math.Max(Math.Max(bonus, ScoringScheme.BonusConsecutive), firstBonus);
            }
        }

        return score + bonus < gapScore ? (score + this.bonuses[column], 0) : (score + bonus, consecutive);
    }

    // Walks back from the best cell of the last row, collecting the matched columns; returns the first one.
    private int TracePositions(List<int> positions)
    {
        int patternIndex = this.pattern.Length - 1;
        int column = this.maxScorePosition;
        bool preferMatch = true;
        while (true)
        {
            int rowStart = patternIndex * this.width;
            int cell = rowStart + column - this.firstOccurrence;
            int row = patternIndex;
            if (this.MatchedAt(patternIndex, cell, column, preferMatch))
            {
                positions.Add(column);
                if (patternIndex == 0)
                {
                    positions.Reverse();
                    return column;
                }

                patternIndex--;
            }

            preferMatch = this.PrefersMatch(row, cell, column);
            column--;
        }
    }

    // Whether the query character of this row was matched at this column on the best path.
    private bool MatchedAt(int patternIndex, int cell, int column, bool preferMatch)
    {
        int score = this.scores[cell];
        int first = this.firstOccurrences[patternIndex];
        // fzf also requires column >= first here; the walk never passes a row's first occurrence before matching it.
        int diagonalScore = patternIndex > 0 ? this.scores[cell - this.width - 1] : 0;
        int leftScore = column > first ? this.scores[cell - 1] : 0;
        return score > diagonalScore && (score > leftScore || (score == leftScore && preferMatch));
    }

    private bool PrefersMatch(int row, int cell, int column) =>
        this.consecutives[cell] > 1 ||
        (row + 1 < this.pattern.Length && column < this.lastIndex && column + 1 >= this.firstOccurrences[row + 1] && this.consecutives[cell + this.width + 1] > 0);
}
