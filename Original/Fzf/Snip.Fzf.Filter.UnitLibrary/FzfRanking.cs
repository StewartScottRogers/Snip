using System.Text;
using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf.Filter;

/// <summary>fzf 0.76.0's rank points and their order, translated from <c>buildResult</c> and <c>compareRanks</c> in <c>src/result.go</c>.</summary>
public static class FzfRanking
{
    /// <summary>Computes a match's rank points: the score's first, then one per tiebreak criterion before <see cref="FzfTiebreak.Index"/>.</summary>
    /// <param name="text">The text that was matched.</param>
    /// <param name="match">The match.</param>
    /// <param name="tiebreak">The tiebreak criteria after the score.</param>
    /// <returns>The points; a smaller point ranks first.</returns>
    public static IReadOnlyList<ushort> Points(string text, FzfQueryMatch match, IReadOnlyList<FzfTiebreak> tiebreak)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(tiebreak);
        int[] runes = [.. text.EnumerateRunes().Select(rune => rune.Value)];
        MatchSpan span = MatchSpan.From(match.Offsets);
        List<ushort> points = [AsUInt16(ushort.MaxValue - AsUInt16(match.Score))];
        points.AddRange(tiebreak.TakeWhile(criterion => criterion != FzfTiebreak.Index).Select(criterion => CriterionPoint(criterion, text, runes, span)));
        return points;
    }

    /// <summary>Orders two matches by their points, then by input position (reversed under <c>--tac</c>).</summary>
    /// <param name="left">The first match.</param>
    /// <param name="right">The second match.</param>
    /// <param name="tac">Whether <c>--tac</c> reverses the position tiebreak.</param>
    /// <returns>Negative when <paramref name="left"/> ranks first, positive when <paramref name="right"/> does.</returns>
    public static int Compare(FzfRankedItem left, FzfRankedItem right, bool tac)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        for (int index = 0; index < left.Points.Count; index++)
        {
            int byPoint = left.Points[index].CompareTo(right.Points[index]);
            if (byPoint != 0)
            {
                return byPoint;
            }
        }

        int byIndex = left.Item.Index.CompareTo(right.Item.Index);
        return tac ? -byIndex : byIndex;
    }

    /// <summary>Counts the runes between the first and last that are not white space (fzf's <c>TrimLength</c>).</summary>
    /// <param name="runes">The text's runes.</param>
    /// <returns>The trimmed length, clamped to 65535.</returns>
    public static ushort TrimLength(int[] runes)
    {
        ArgumentNullException.ThrowIfNull(runes);
        int last = Array.FindLastIndex(runes, rune => !IsSpace(rune));
        return last < 0 ? (ushort)0 : AsUInt16(last - Array.FindIndex(runes, rune => !IsSpace(rune)) + 1);
    }

    private static ushort CriterionPoint(FzfTiebreak criterion, string text, int[] runes, MatchSpan span) => criterion switch
    {
        FzfTiebreak.Length => TrimLength(runes),
        _ when !span.IsValid => ushort.MaxValue,
        FzfTiebreak.Chunk => Chunk(runes, span),
        FzfTiebreak.Pathname => Pathname(text, span),
        FzfTiebreak.Begin => AsUInt16(span.MinBegin - WhitePrefixLength(runes, span.MinBegin)),
        _ => AsUInt16(ushort.MaxValue - (ushort.MaxValue * (long)(span.MaxEnd - WhitePrefixLength(runes, span.MinBegin)) / (TrimLength(runes) + 1))),
    };

    // The length of the white-space-delimited chunk around the match.
    private static ushort Chunk(int[] runes, MatchSpan span)
    {
        int begin = span.MinBegin;
        while (begin >= 1 && !IsSpace(runes[begin - 1]))
        {
            begin--;
        }

        int end = span.MaxEnd;
        while (end < runes.Length && !IsSpace(runes[end]))
        {
            end++;
        }

        return AsUInt16(end - begin);
    }

    // fzf compares the last path delimiter's byte index in the UTF-8 text with the match's rune index, as here.
    private static ushort Pathname(string text, MatchSpan span)
    {
        int last = text.LastIndexOfAny(['/', '\\']);
        int lastDelimiter = last < 0 ? -1 : Encoding.UTF8.GetByteCount(text.AsSpan(0, last));
        return lastDelimiter <= span.MinBegin ? AsUInt16(span.MinBegin - lastDelimiter) : ushort.MaxValue;
    }

    // fzf's whitePrefixLen: the leading white space before the match.
    private static int WhitePrefixLength(int[] runes, int minBegin)
    {
        int length = 0;
        while (length < minBegin && IsSpace(runes[length]))
        {
            length++;
        }

        return length;
    }

    private static bool IsSpace(int rune) => Rune.IsWhiteSpace(new Rune(rune));

    private static ushort AsUInt16(long value) => (ushort)Math.Clamp(value, 0, ushort.MaxValue);

    // The earliest begin and latest end over the offsets that are not empty.
    private readonly record struct MatchSpan(bool IsValid, int MinBegin, int MaxEnd)
    {
        public static MatchSpan From(IReadOnlyList<FzfQueryOffset> offsets)
        {
            List<FzfQueryOffset> valid = [.. offsets.Where(offset => offset.Start < offset.End)];
            return valid.Count == 0 ? default : new MatchSpan(true, valid.Min(offset => offset.Start), valid.Max(offset => offset.End));
        }
    }
}
