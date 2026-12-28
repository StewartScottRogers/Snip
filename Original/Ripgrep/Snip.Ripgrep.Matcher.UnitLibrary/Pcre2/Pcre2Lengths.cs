namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>How many characters the parts of a pattern can match.</summary>
internal sealed class Pcre2Lengths
{
    private static readonly (long Least, long? Most) Unlimited = (0, null);

    // A reference to no group is refused later.
    private static readonly List<Pcre2Group> NoGroups = [new Pcre2Group(Pcre2GroupKind.Plain, 0, [new Pcre2Sequence([])])];

    private readonly Dictionary<Pcre2Node, (long Least, long? Most)> known = [];
    private readonly Dictionary<int, List<Pcre2Group>> groups = [];
    private readonly HashSet<Pcre2Node> selfReferences = [];
    private readonly HashSet<Pcre2Node> measuring = [];
    private Pcre2Node? root;

    /// <summary>The most parts measured inside one another; calls of groups can lead on and on.</summary>
    private const int DeepestMeasure = 1000;

    /// <summary>Whether the pattern has a <c>(?|...)</c>. PCRE2 then takes a backreference to have no greatest length.</summary>
    public bool HasBranchReset { get; set; }

    /// <summary>Remembers a group, for the backreferences to it.</summary>
    /// <param name="group">The group.</param>
    public void Add(Pcre2Group group)
    {
        if (group.Number > 0)
        {
            groups.TryAdd(group.Number, []);
            groups[group.Number].Add(group);
        }
    }

    /// <summary>The least and the greatest length of what a part matches; the greatest is null when there is none.</summary>
    /// <param name="node">The part.</param>
    public (long Least, long? Most) Of(Pcre2Node node)
    {
        if (known.TryGetValue(node, out (long Least, long? Most) length))
        {
            return length;
        }

        // A part that is met in itself is in a recursion, which has no greatest length.
        if (measuring.Count >= DeepestMeasure || !measuring.Add(node))
        {
            return Unlimited;
        }

        length = Measure(node);
        measuring.Remove(node);
        return known[node] = length;
    }

    /// <summary>The first group with a number, which a call of that number is of.</summary>
    /// <param name="number">The number of a group that the pattern has.</param>
    public Pcre2Group GroupOf(int number) => groups[number][0];

    /// <summary>The parts of a part, without those that a condition only defines.</summary>
    /// <param name="node">The part.</param>
    public static IEnumerable<Pcre2Node> PartsOf(Pcre2Node node) => node switch
    {
        Pcre2Group group => group.Branches,
        Pcre2Sequence sequence => sequence.Parts,
        Pcre2Repetition repetition => [repetition.Part],
        Pcre2Conditional { IsDefinition: false } conditional => conditional.Branches,
        _ => [],
    };

    /// <summary>How many optional copies of its part a repetition is written as; 0 when it is written as a loop.</summary>
    /// <param name="repetition">The repetition.</param>
    public int CountCopies(Pcre2Repetition repetition) =>
        repetition.Most is > 1 and int most && Of(repetition.Part).Least == 0 ? most - repetition.Least : 0;

    /// <summary>Finds the backreferences to a group they are in, which have no greatest length.</summary>
    /// <param name="root">The whole pattern, whose references are resolved.</param>
    public void FindSelfReferences(Pcre2Node root)
    {
        this.root = root;
        FindSelfReferences(root, []);
    }

    private void FindSelfReferences(Pcre2Node node, HashSet<int> open)
    {
        if (node is Pcre2BackReference reference && open.Contains(reference.Group.Number))
        {
            selfReferences.Add(reference);
        }

        int number = NumberOf(node);
        open.Add(number);
        foreach (Pcre2Node part in PartsOf(node))
        {
            FindSelfReferences(part, open);
        }

        open.Remove(number);
    }

    // A reference to a missing name has the number 0, so what is no group that captures has another.
    private static int NumberOf(Pcre2Node node) => node is Pcre2Group { Number: > 0 } group ? group.Number : -1;

    private (long Least, long? Most) Measure(Pcre2Node node) => node switch
    {
        Pcre2Single single => single.Length,
        Pcre2LineBreak => (1, 2),
        Pcre2Position => (0, 0),
        Pcre2Group group => group.IsLookAround ? (0, 0) : Widest(group.Branches),
        _ => MeasureCompound(node),
    };

    private (long Least, long? Most) MeasureCompound(Pcre2Node node) => node switch
    {
        Pcre2Sequence sequence => Add(sequence.Parts),
        Pcre2Repetition repetition => Repeat(repetition),
        Pcre2BackReference reference => MeasureReference(reference),
        Pcre2Call call => MeasureCall(call),
        Pcre2Verb => (0, 0),
        _ => MeasureConditional((Pcre2Conditional)node),
    };

    private (long Least, long? Most) Add(IReadOnlyList<Pcre2Node> parts)
    {
        (long least, long? most) = (0, 0);
        foreach (Pcre2Node part in parts)
        {
            (long partLeast, long? partMost) = Of(part);
            least += partLeast;
            most += partMost;
        }

        return (least, most);
    }

    // A call of a group that holds it goes on and on, also from within a look-around, whose own length is nothing.
    private (long Least, long? Most) MeasureCall(Pcre2Call call)
    {
        Pcre2Node called = call.Group.Number == 0 ? root! : groups.GetValueOrDefault(call.Group.Number, NoGroups)[0];
        return Holds(called, call) ? Unlimited : Of(called);
    }

    private static bool Holds(Pcre2Node node, Pcre2Node sought) => ReferenceEquals(node, sought) || PartsOf(node).Any(part => Holds(part, sought));

    private (long Least, long? Most) MeasureReference(Pcre2BackReference reference) =>
        reference.Group.Number > 0 && (HasBranchReset || reference.Group.Numbers.Count > 1 || selfReferences.Contains(reference))
            ? Unlimited
            : Widest(groups.GetValueOrDefault(reference.Group.Number, NoGroups));

    private (long Least, long? Most) MeasureConditional(Pcre2Conditional conditional)
    {
        if (conditional.IsDefinition)
        {
            return (0, 0);
        }

        return Widest(conditional.Branches.Count > 1 ? conditional.Branches : [.. conditional.Branches, new Pcre2Sequence([])]);
    }

    private (long Least, long? Most) Repeat(Pcre2Repetition repetition)
    {
        if (repetition.Part is Pcre2Group { IsLookAhead: true })
        {
            return (0, 0);
        }

        (long least, long? most) = Of(repetition.Part);

        // A size PCRE2 takes keeps these products small: only one character can be repeated more often than the pattern is long.
        return (Saturate(least * repetition.Least), Saturate(most * repetition.Most));
    }

    private static long Saturate(long length) => Math.Min(length, uint.MaxValue);

    private static long? Saturate(long? length) => length is long known ? Saturate(known) : null;

    private (long Least, long? Most) Widest(IEnumerable<Pcre2Node> branches)
    {
        (long Least, long? Most)[] all = [.. branches.Select(Of)];
        return (all.Min(length => length.Least), all.Any(length => length.Most is null) ? null : all.Max(length => length.Most));
    }
}
