namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>A group that a pattern names, which may open only later in the pattern.</summary>
/// <param name="index">Where PCRE2 says the fault is when there is no such group.</param>
/// <param name="number">The group's number; 0 when it is named by a name.</param>
/// <param name="name">The group's name; empty when it is named by a number.</param>
internal sealed class Pcre2GroupReference(int index, int number, string name)
{
    /// <summary>Where PCRE2 says the fault is when there is no such group.</summary>
    public int Index { get; } = index;

    /// <summary>The group's number, which a group named by a name has once the whole pattern is read: the least, when several have the name.</summary>
    public int Number { get; private set; } = number;

    /// <summary>The numbers of all the groups it names, once the whole pattern is read: more than one only for a name of several groups.</summary>
    public IReadOnlyList<int> Numbers { get; private set; } = number > 0 ? [number] : [];

    /// <summary>
    /// For a condition such as <c>(?(R1)...)</c>: the group whose call it asks for when no group has the name, 0 for the whole pattern and -1 for
    /// any; null for every other reference.
    /// </summary>
    public int? RecursionNumber { get; init; }

    /// <summary>For a condition <c>(?(R&amp;name)...)</c>: whether it asks for a call of the group, not for what the group captured.</summary>
    public bool TestsCall { get; init; }


    /// <summary>Finds the group.</summary>
    /// <param name="groupCount">How many numbers the pattern's groups have.</param>
    /// <param name="table">The pattern's groups.</param>
    /// <returns>Whether there is one, or need not be.</returns>
    public bool Resolve(int groupCount, Pcre2GroupTable table)
    {
        if (name.Length > 0)
        {
            Numbers = table.NumbersOf(name);
            Number = Numbers.Count > 0 ? Numbers[0] : 0;
            return Number > 0 || RecursionNumber <= groupCount;
        }

        return Number <= groupCount;
    }
}
