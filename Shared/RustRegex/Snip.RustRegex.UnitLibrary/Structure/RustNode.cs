using System.Text;

namespace Snip.RustRegex.Structure;

/// <summary>
/// A part of a pattern as the regex crate sees it after simplifying it. The methods that make one simplify as the crate was
/// measured to: <c>a|b</c> is a class, <c>[a]</c> a character, and <c>\wa|\wb</c> is <c>\w(?:a|b)</c>.
/// </summary>
public abstract record RustNode
{
    /// <summary>Whether it only ever matches the empty text.</summary>
    public abstract bool IsZeroWidth { get; }

    /// <summary>Whether it can match the empty text.</summary>
    public abstract bool MayBeEmpty { get; }

    /// <summary>Its direct parts.</summary>
    public virtual IReadOnlyList<RustNode> Parts => [];

    /// <summary>What matches one character of a set.</summary>
    /// <param name="set">The set.</param>
    /// <param name="isBytes">Whether what matches is a byte, as without Unicode, and not a character.</param>
    public static RustNode OneOf(CharacterSet set, bool isBytes)
    {
        ArgumentNullException.ThrowIfNull(set);
        return set.Ranges is [(int first, int last)] && first == last && Rune.IsValid(first) ? new RustLiteral(char.ConvertFromUtf32(first)) : new RustClass(set, isBytes);
    }

    /// <summary>Some parts one after the other.</summary>
    /// <param name="parts">The parts.</param>
    public static RustNode Concatenate(IEnumerable<RustNode> parts)
    {
        List<RustNode> kept = [];
        StringBuilder literal = new();
        foreach (RustNode part in Flatten<RustConcatenation>(parts))
        {
            if (part is RustLiteral next)
            {
                literal.Append(next.Text);
                continue;
            }

            EndLiteral(literal, kept);
            kept.Add(part);
        }

        EndLiteral(literal, kept);
        kept.RemoveAll(part => part is RustNothing);
        return kept.Count switch
        {
            0 => new RustNothing(),
            1 => kept[0],
            _ => new RustConcatenation(kept),
        };
    }

    /// <summary>One of some parts.</summary>
    /// <param name="choices">The parts; one at least.</param>
    public static RustNode Alternate(IEnumerable<RustNode> choices)
    {
        List<RustNode> all = [.. Flatten<RustAlternation>(choices)];
        return all.Count == 1 ? all[0] : JoinCharacters(all) ?? JoinClasses(all) ?? TakeOutCommonStart(all);
    }

    /// <summary>A part a number of times.</summary>
    /// <param name="repeated">The part.</param>
    /// <param name="minimum">The fewest times.</param>
    /// <param name="maximum">The most times; null when there is no end.</param>
    public static RustNode Repeat(RustNode repeated, uint minimum, uint? maximum)
    {
        ArgumentNullException.ThrowIfNull(repeated);
        if (repeated.IsZeroWidth)
        {
            // More than once is no different from once.
            minimum = Math.Min(minimum, 1);
            maximum = Math.Min(maximum ?? 1, 1);
        }

        return (minimum, maximum) switch
        {
            (_, 0) => new RustNothing(),
            (1, 1) => repeated,
            _ => new RustRepetition(repeated, minimum, maximum),
        };
    }

    private static IEnumerable<RustNode> Flatten<T>(IEnumerable<RustNode> parts)
        where T : RustNode
    {
        foreach (RustNode part in parts)
        {
            if (part is not T)
            {
                yield return part;
                continue;
            }

            foreach (RustNode inner in part.Parts)
            {
                yield return inner;
            }
        }
    }

    // The crate shares no groups, repetitions or alternations.
    private static bool CanShare(RustNode first, RustNode second) => first.Parts.Count == 0 && first == second;

    private static void EndLiteral(StringBuilder literal, List<RustNode> kept)
    {
        if (literal.Length > 0)
        {
            kept.Add(new RustLiteral(literal.ToString()));
            literal.Clear();
        }
    }

    /// <summary>One class for a choice between characters; null for another choice.</summary>
    private static RustNode? JoinCharacters(List<RustNode> choices) => choices.TrueForAll(choice => choice is RustLiteral literal && literal.IsOneCharacter)
        ? OneOf(CharacterSet.Of(choices.Cast<RustLiteral>().Select(literal => char.ConvertToUtf32(literal.Text, 0)).Select(value => (value, value))), isBytes: false)
        : null;

    /// <summary>One class for a choice between classes; null for another choice.</summary>
    private static RustNode? JoinClasses(List<RustNode> choices)
    {
        if (!choices.TrueForAll(choice => choice is RustClass))
        {
            return null;
        }

        // The same set is often there many times, as in \w|\w.
        IEnumerable<CharacterSet> sets = choices.Cast<RustClass>().Select(choice => choice.Set).Distinct<CharacterSet>(ReferenceEqualityComparer.Instance);
        return OneOf(CharacterSet.Of(sets.SelectMany(set => set.Ranges)), choices.Cast<RustClass>().All(choice => choice.IsBytes));
    }

    private static RustNode TakeOutCommonStart(List<RustNode> choices)
    {
        if (!choices.TrueForAll(choice => choice is RustConcatenation))
        {
            return new RustAlternation(choices);
        }

        IReadOnlyList<RustNode> first = choices[0].Parts;
        int common = choices.Skip(1).Aggregate(first.Count, (shared, choice) => first.Take(shared).Zip(choice.Parts).TakeWhile(pair => CanShare(pair.First, pair.Second)).Count());
        return common == 0
            ? new RustAlternation(choices)
            : Concatenate([.. first.Take(common), Alternate(choices.Select(choice => Concatenate(choice.Parts.Skip(common))))]);
    }
}
