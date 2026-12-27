namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What can only be checked once a whole pattern is read, in the order in which PCRE2 finds its faults.</summary>
/// <param name="cursor">Where the pattern was read.</param>
/// <param name="table">The pattern's groups.</param>
internal sealed class Pcre2Checks(Pcre2Cursor cursor, Pcre2GroupTable table)
{
    private const int LongestLookBehind = 65535;
    private const int LongestVariableLookBehind = 255;

    /// <summary>The most bytes PCRE2 takes for a pattern. What it needs beside the pattern's parts is taken off.</summary>
    private const int LargestSize = 65530;

    private const string NotLimited = "length of lookbehind assertion is not limited";
    private const int LastAscii = 0x7F;

    /// <summary>
    /// The most classes of many ranges a pattern can have. Each takes up to 3,000 characters in the expression for text past U+FFFF, so many more would
    /// take minutes and gigabytes to compile.
    /// </summary>
    private const int MostClasses = 3000;

    private readonly List<Pcre2GroupReference> references = [];
    private readonly Dictionary<Pcre2Group, int> lookBehinds = [];
    private readonly List<(int Index, Pcre2Repetition Repetition)> lazyRepetitions = [];
    private readonly HashSet<Pcre2Group> checkedLookBehinds = [];
    private readonly Pcre2Lengths lengths = new();
    private Pcre2Fault? unsupported;
    private Pcre2Fault? late;
    private bool hasMatchStart;
    private bool hasMisplacedMatchStart;

    /// <summary>Remembers something PCRE2 has and snip search does not. PCRE2's own faults are reported before it.</summary>
    /// <param name="index">Where it is.</param>
    /// <param name="feature">What it is.</param>
    public void AddUnsupported(int index, string feature) => unsupported ??= Pcre2Fault.Unsupported(cursor.Pattern, index, feature);

    /// <summary>Remembers a fault that PCRE2 finds only after missing groups.</summary>
    /// <param name="index">Where it is.</param>
    /// <param name="reason">PCRE2's reason.</param>
    public void AddFault(int index, string reason) => late ??= new Pcre2Fault(cursor.Pattern, index, reason);

    /// <summary>Where the last group named was, which is where PCRE2 says some faults are; 0 when there is none.</summary>
    public int LastReferenceIndex => references.LastOrDefault()?.Index ?? 0;

    /// <summary>Has a group looked for that the pattern names.</summary>
    /// <param name="group">The group.</param>
    /// <returns>The same.</returns>
    public Pcre2GroupReference AddReference(Pcre2GroupReference group)
    {
        references.Add(group);
        return group;
    }

    /// <summary>Remembers a group for the backreferences to it.</summary>
    /// <param name="group">The group.</param>
    /// <returns>The same.</returns>
    public Pcre2Group AddGroup(Pcre2Group group)
    {
        lengths.Add(group);
        return group;
    }

    /// <summary>Remembers a repetition. .NET can fail with an exception when it goes back into a lazy one that matched nothing.</summary>
    /// <param name="index">Where its quantifier ends.</param>
    /// <param name="repetition">The repetition.</param>
    /// <param name="isUnicode">Whether the pattern matches characters, not bytes.</param>
    /// <returns>The same.</returns>
    public Pcre2Repetition AddRepetition(int index, Pcre2Repetition repetition, bool isUnicode)
    {
        if (!isUnicode && IsPastAscii(repetition.Part))
        {
            // PCRE2 repeats only the last of its bytes.
            AddUnsupported(index, "a repeated character past 7F with --no-unicode");
        }

        if (repetition.Kind == Pcre2RepetitionKind.Lazy && (repetition.Most ?? int.MaxValue) > 1)
        {
            lazyRepetitions.Add((index, repetition));
        }

        return repetition;
    }

    private static bool IsPastAscii(Pcre2Node part) =>
        part is Pcre2Character { Characters: { IsOneCharacter: true } one } && one.Set.Ranges[0].First > LastAscii;

    /// <summary>Has the branches of a <c>(?|...)</c> looked at as such.</summary>
    public void AddBranchReset() => lengths.HasBranchReset = true;

    /// <summary>Has the length of a look-behind checked. PCRE2 looks at those in it first.</summary>
    /// <param name="index">Where PCRE2 says a fault in it is.</param>
    /// <param name="group">The look-behind.</param>
    public void AddLookBehind(int index, Pcre2Group group) => lookBehinds.Add(group, index);

    /// <summary>Remembers a <c>\K</c>, which PCRE2 refuses in a look-around.</summary>
    /// <param name="isInLookAround">Whether it is in a look-around.</param>
    public void AddMatchStart(bool isInLookAround)
    {
        hasMatchStart = true;
        hasMisplacedMatchStart |= isInLookAround;
    }

    /// <summary>The number of a group past all of the pattern's, which holds where <c>\K</c> was last passed; 0 when there is none.</summary>
    public int MatchStartGroup => hasMatchStart ? table.Count + 1 : 0;

    /// <summary>Checks the pattern.</summary>
    /// <param name="root">The whole of it.</param>
    /// <returns>The lengths of its parts.</returns>
    /// <exception cref="RipgrepPatternException">PCRE2 refuses the pattern, or it needs what snip search does not have.</exception>
    public Pcre2Lengths Run(Pcre2Node root)
    {
        // The groups named by name have to be found before a length can be known.
        List<Pcre2GroupReference> missing = [.. references.Where(group => !group.Resolve(table.Count, table.Names))];
        lengths.FindSelfReferences(root);
        Pcre2Fault? first = FindFault(root, missing) ?? FindUnsupported();
        return first is null ? lengths : throw first.ToException();
    }

    /// <summary>What PCRE2 refuses the pattern for.</summary>
    private Pcre2Fault? FindFault(Pcre2Node root, List<Pcre2GroupReference> missing) => FindLookBehindFault()
        ?? (missing.Count > 0 ? new Pcre2Fault(cursor.Pattern, missing[0].Index, Pcre2Reasons.NoSuchGroup) : late)
        ?? FindSizeFault(root)
        ?? FindMisplacedMatchStart();

    private Pcre2Fault? FindUnsupported() => unsupported ?? FindUnsupportedLookBehind() ?? FindLookPastEnd() ?? FindUnsupportedRepetition();

    private Pcre2Fault? FindSizeFault(Pcre2Node root)
    {
        if (Pcre2CompiledSize.Of(root) > LargestSize)
        {
            return new Pcre2Fault(cursor.Pattern, cursor.Pattern.Length, Pcre2Reasons.TooLarge);
        }

        return Pcre2WrittenClasses.Of(root, lengths) > MostClasses ? Pcre2Fault.Unsupported(cursor.Pattern, cursor.Pattern.Length, $"more than {MostClasses} classes such as \\w in a pattern") : null;
    }

    private Pcre2Fault? FindMisplacedMatchStart() => hasMisplacedMatchStart
        ? new Pcre2Fault(cursor.Pattern, cursor.Pattern.Length, "\\K is not allowed in lookarounds (but see PCRE2_EXTRA_ALLOW_LOOKAROUND_BSK)")
        : null;

    private Pcre2Fault? FindLookBehindFault() =>
        lookBehinds.OrderBy(lookBehind => lookBehind.Value).Select(lookBehind => FindLengthFault(lookBehind.Key)).FirstOrDefault(fault => fault is not null);

    /// <summary>What is wrong with the length of a look-behind, or of one in it, whichever PCRE2 comes to first.</summary>
    private Pcre2Fault? FindLengthFault(Pcre2Group lookBehind)
    {
        if (!checkedLookBehinds.Add(lookBehind))
        {
            return null;
        }

        int index = lookBehinds[lookBehind];
        return lookBehind.Branches.Select(branch => FindFaultInside(branch, index) ?? RefuseLength(branch, index)).FirstOrDefault(fault => fault is not null);
    }

    /// <summary>The first part without a greatest length, or the first fault of a look-behind inside.</summary>
    /// <param name="node">What to look at.</param>
    /// <param name="index">Where the look-behind around it is; null in a look-ahead, whose length does not matter.</param>
    private Pcre2Fault? FindFaultInside(Pcre2Node node, int? index) => node is Pcre2Group { IsLookBehind: true } lookBehind
        ? FindLengthFault(lookBehind)
        : Pcre2Lengths.PartsOf(node).Select(part => FindFaultInside(part, node is Pcre2Group { IsLookAround: true } ? null : index)).FirstOrDefault(fault => fault is not null)
            ?? RefuseUnlimited(node, index);

    private Pcre2Fault? RefuseUnlimited(Pcre2Node node, int? index) =>
        index is int place && lengths.Of(node).Most is null ? new Pcre2Fault(cursor.Pattern, place, NotLimited) : null;

    /// <summary>Refuses an alternative that is too long. That it has a greatest length is known.</summary>
    private Pcre2Fault? RefuseLength(Pcre2Node branch, int index)
    {
        (long least, long? most) = lengths.Of(branch);
        string? reason = most > least && most > LongestVariableLookBehind
            ? "branch too long in variable-length lookbehind assertion"
            : most > LongestLookBehind ? "lookbehind assertion is too long" : null;
        return reason is null ? null : new Pcre2Fault(cursor.Pattern, index, reason);
    }

    private Pcre2Fault? FindUnsupportedLookBehind()
    {
        int? found = lookBehinds.Where(lookBehind => lookBehind.Key.Branches.Any(branch => Pcre2LookBehindBranch.Split(branch, lengths) is null)).Min(lookBehind => (int?)lookBehind.Value);
        return found is null ? null : Pcre2Fault.Unsupported(
            cursor.Pattern, found.Value, "a look-behind this varied in length with a group, a condition or \\R in it");
    }

    private Pcre2Fault? FindLookPastEnd()
    {
        int? found = lookBehinds.Where(lookBehind => Pcre2LookBehindEnd.IsSeenIn(lookBehind.Key, lengths)).Min(lookBehind => (int?)lookBehind.Value);
        return found is null ? null : Pcre2Fault.Unsupported(
            cursor.Pattern, found.Value, "a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead");
    }

    private Pcre2Fault? FindUnsupportedRepetition() => lazyRepetitions
        .Where(lazy => lengths.Of(lazy.Repetition.Part).Least == 0)
        .Select(lazy => Pcre2Fault.Unsupported(cursor.Pattern, lazy.Index, "a lazy repetition of what can match no text"))
        .FirstOrDefault();
}
