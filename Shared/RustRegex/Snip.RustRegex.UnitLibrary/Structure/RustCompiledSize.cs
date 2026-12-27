using System.Text;

namespace Snip.RustRegex.Structure;

/// <summary>
/// Works out how many bytes the regex crate takes for a compiled pattern, which it holds against a limit, without compiling anything
/// (ADR-0352). It makes one automaton that reads forward and one that reads backward, and each must stay within the limit. The
/// size of each kind of part was measured with rg 16.0.0 by looking for the smallest <c>--regex-size-limit</c> it takes.
/// </summary>
public sealed class RustCompiledSize
{
    private const int StateSize = 32;
    private const int UnionSize = StateSize + (2 * UnionChoiceSize);
    private const int UnionChoiceSize = 4;
    private const int ByteRangeSize = 8;
    private const int LastAscii = 0x7F;

    /// <summary>The most texts for which the crate looks by itself, so that nothing is compiled, whatever the texts are.</summary>
    private const int FewTexts = 16;

    /// <summary>The same when the pattern is nothing but texts.</summary>
    private const int FewLiterals = 250;

    /// <summary>From how many texts on it does so again.</summary>
    private const int ManyLiterals = 3000;

    private const int LongestSearchedText = 100;
    private const int MostSearchedCharacters = 10;
    private const int MostSearchedRepeats = 10;

    /// <summary>What is there whatever the pattern is.</summary>
    private static readonly Size Frame = new(208, 144);

    private readonly double limit;
    private readonly string removed;
    private readonly int captureSize;

    // By reference: a pattern often holds one class many times, and comparing sets takes as long as measuring one.
    private readonly Dictionary<CharacterSet, Size> sets = new(ReferenceEqualityComparer.Instance);

    private RustCompiledSize(double limit, string removed, bool countsCaptures)
    {
        this.limit = limit;
        this.removed = removed;
        captureSize = countsCaptures ? 2 * StateSize : 0;
    }

    /// <summary>Whether a pattern takes more than a limit. What is past it is not looked at.</summary>
    /// <param name="root">The pattern.</param>
    /// <param name="limit">The most bytes it may take.</param>
    /// <param name="removed">Characters that are taken out of every class, as ripgrep does with those that end a line.</param>
    /// <param name="countsCaptures">Whether a capture group takes states of its own: it does in ripgrep, and takes nothing in fd.</param>
    public static bool Exceeds(RustNode root, ulong limit, string removed, bool countsCaptures = true)
    {
        ArgumentNullException.ThrowIfNull(root);
        RustCompiledSize compiled = new(limit, removed, countsCaptures);
        return !IsSearchedAsTexts(root) && compiled.IsPastLimit(Frame + compiled.Measure(root));
    }

    /// <summary>Whether a pattern as read takes more than a limit. One whose classes held too many ranges to be read to its end does.</summary>
    /// <param name="pattern">The pattern as read.</param>
    /// <param name="limit">The most bytes it may take.</param>
    /// <param name="removed">Characters that are taken out of every class.</param>
    /// <param name="countsCaptures">Whether a capture group takes states of its own.</param>
    public static bool Exceeds(RustPattern pattern, ulong limit, string removed, bool countsCaptures)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return pattern.HasTooManyRanges || Exceeds(pattern.Root, limit, removed, countsCaptures);
    }

    /// <summary>The texts a pattern matches are looked for by themselves when there are few or, without anything else in the pattern, very many.</summary>
    private static bool IsSearchedAsTexts(RustNode root) => CountTexts(root) <= FewTexts || IsLiteralsAlone(root);

    private static bool IsLiteralsAlone(RustNode root) =>
        root is RustAlternation && root.Parts.Count is <= FewLiterals or >= ManyLiterals && root.Parts.All(part => part is RustLiteral);

    private static double CountTexts(RustNode node) => node switch
    {
        RustConcatenation => node.Parts.Aggregate(1.0, (texts, part) => texts * CountTexts(part)),
        RustAlternation => node.Parts.Sum(CountTexts),
        RustRepetition repetition => CountRepeated(repetition),
        _ => CountCharacters(node),
    };

    private static double CountRepeated(RustRepetition repetition) =>
        repetition.Minimum <= MostSearchedRepeats && repetition.Maximum == repetition.Minimum
            ? Math.Pow(CountTexts(repetition.Repeated), repetition.Minimum)
            : double.PositiveInfinity;

    private static double CountCharacters(RustNode node) => node switch
    {
        RustLiteral literal when Encoding.UTF8.GetByteCount(literal.Text) <= LongestSearchedText => 1,
        RustClass one when one.Set.Count <= MostSearchedCharacters => one.Set.Count,
        _ => double.PositiveInfinity,
    };

    private bool IsPastLimit(Size size) => Math.Max(size.Forward, size.Backward) > limit;

    private Size Measure(RustNode node) => node switch
    {
        RustConcatenation => MeasureAll(node.Parts),
        RustAlternation => MeasureAlternation(node.Parts),
        RustRepetition repetition => MeasureRepetition(repetition),
        RustCapture => Measure(node.Parts[0]) + new Size(captureSize, 0),
        _ => MeasureLeaf(node),
    };

    private Size MeasureLeaf(RustNode node) => node switch
    {
        RustLiteral literal => Size.Both(StateSize * (double)Encoding.UTF8.GetByteCount(literal.Text)),
        RustClass one => MeasureSet(one.Set, one.IsBytes),
        _ => Size.Both(StateSize),
    };

    private Size MeasureAll(IReadOnlyList<RustNode> parts)
    {
        Size total = default;
        foreach (RustNode part in parts)
        {
            total += Measure(part);
            if (IsPastLimit(total))
            {
                break;
            }
        }

        return total;
    }

    private Size MeasureAlternation(IReadOnlyList<RustNode> choices) => choices.All(choice => choice is RustLiteral)
        ? new Size(LiteralTrie.Measure(choices, isBackward: false), LiteralTrie.Measure(choices, isBackward: true))
        : MeasureAll(choices) + Size.Both((2 * StateSize) + (UnionChoiceSize * (double)choices.Count));

    /// <summary>A repeated part is there as often as it can occur. Numbers past every limit are no trouble to a <see langword="double"/>.</summary>
    private Size MeasureRepetition(RustRepetition repetition)
    {
        Size once = Measure(repetition.Repeated);
        return repetition.Maximum is uint maximum ? MeasureUpTo(maximum, repetition.Minimum, once) : MeasureEndless(repetition, once);
    }

    private static Size MeasureEndless(RustRepetition repetition, Size once) => repetition.Minimum == 0 && repetition.Repeated.MayBeEmpty
        ? once + Size.Both((2 * UnionSize) + StateSize)
        : (once * Math.Max(repetition.Minimum, 1)) + Size.Both(UnionSize);

    private static Size MeasureUpTo(uint maximum, uint minimum, Size once)
    {
        // Each time it may be left out is a choice, and all of them end in one state. From 0 to more than 1 times takes one more.
        double choices = (double)maximum - minimum;
        int ends = minimum == 0 && maximum > 1 ? 2 : 1;
        return (once * maximum) + (choices == 0 ? default : Size.Both((UnionSize * choices) + (StateSize * ends)));
    }

    private Size MeasureSet(CharacterSet set, bool isBytes)
    {
        if (!sets.TryGetValue(set, out Size size))
        {
            CharacterSet kept = set.Without(removed);
            bool isOneByte = isBytes || kept.Ranges.All(range => range.Last <= LastAscii);
            size = isOneByte ? Size.Both((2 * StateSize) + (ByteRangeSize * kept.Ranges.Count)) : Utf8Ranges.Measure(kept);
            sets.Add(set, size);
        }

        return size;
    }

    /// <summary>The size of the automata that read forward and backward.</summary>
    /// <param name="Forward">Of the first, in bytes.</param>
    /// <param name="Backward">Of the second, in bytes.</param>
    internal readonly record struct Size(double Forward, double Backward)
    {
        public static Size operator +(Size left, Size right) => new(left.Forward + right.Forward, left.Backward + right.Backward);

        public static Size operator *(Size size, double times) => new(size.Forward * times, size.Backward * times);

        public static Size Both(double bytes) => new(bytes, bytes);
    }

    /// <summary>A class of characters that take more than one byte in UTF-8.</summary>
    private static class Utf8Ranges
    {
        private const int Continuation = 0x3F;
        private const int FewRanges = 4;

        private static readonly (int First, int Last)[] SameLength = [(0, 0x7F), (0x80, 0x7FF), (0x800, 0xD7FF), (0xE000, 0xFFFF), (0x10000, CharacterSet.LastCodePoint)];

        /// <summary>
        /// The crate turns the class into sequences of ranges of bytes. Backward, those that start with the same ranges share them. Forward it also
        /// shares how they end, which is only estimated here: for all but the smallest classes it is the backward size that decides.
        /// </summary>
        public static Size Measure(CharacterSet set)
        {
            int sequences = 0;
            int ranges = 0;
            (int First, int Last)[] before = [];
            foreach ((int First, int Last)[] sequence in set.Ranges.SelectMany(Split))
            {
                sequences++;
                ranges += sequence.Length - before.Zip(sequence).TakeWhile(pair => pair.First == pair.Second).Count();
                before = sequence;
            }

            double backward = (2 * StateSize) + (UnionChoiceSize * sequences) + (StateSize * (double)ranges);
            return new Size(ranges <= FewRanges ? StateSize + ((StateSize + ByteRangeSize) * ranges) : backward - (2 * StateSize), backward);
        }

        private static IEnumerable<(int First, int Last)[]> Split((int First, int Last) range) =>
            SameLength.Select(length => (First: Math.Max(range.First, length.First), Last: Math.Min(range.Last, length.Last)))
                .Where(part => part.First <= part.Last)
                .SelectMany(part => SplitSameLength(part.First, part.Last));

        /// <summary>Splits a range until every byte of its characters covers a whole range by itself.</summary>
        private static List<(int First, int Last)[]> SplitSameLength(int first, int last)
        {
            for (int mask = Continuation; last > LastAscii && (first | mask) < last; mask = (mask << 6) | Continuation)
            {
                if (FindCut(first, last, mask) is int cut)
                {
                    return [.. SplitSameLength(first, cut - 1), .. SplitSameLength(cut, last)];
                }
            }

            return [[.. Encode(first).Zip(Encode(last), (low, high) => ((int)low, (int)high))]];
        }

        private static int? FindCut(int first, int last, int mask)
        {
            if ((first & mask) != 0)
            {
                return (first | mask) + 1;
            }

            return (last & mask) == mask ? null : last & ~mask;
        }

        private static byte[] Encode(int codePoint) => Encoding.UTF8.GetBytes(char.ConvertFromUtf32(codePoint));
    }
}
