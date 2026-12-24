namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>A group that a pattern names, which may open only later in the pattern.</summary>
/// <param name="index">Where PCRE2 says the fault is when there is no such group.</param>
/// <param name="number">The group's number; 0 when it is named by a name.</param>
/// <param name="name">The group's name; empty when it is named by a number.</param>
internal sealed class Pcre2GroupReference(int index, int number, string name)
{
    /// <summary>Where PCRE2 says the fault is when there is no such group.</summary>
    public int Index { get; } = index;

    /// <summary>The group's number, which a group named by a name has once the whole pattern is read.</summary>
    public int Number { get; private set; } = number;

    /// <summary>Whether it is no fault when there is no such group. The number is then 0.</summary>
    public bool MayBeMissing { get; init; }

    /// <summary>Finds the group.</summary>
    /// <param name="groupCount">How many numbers the pattern's groups have.</param>
    /// <param name="names">The numbers of the named groups.</param>
    /// <returns>Whether there is one, or need not be.</returns>
    public bool Resolve(int groupCount, IReadOnlyDictionary<string, int> names)
    {
        if (name.Length > 0)
        {
            Number = names.GetValueOrDefault(name);
            return Number > 0 || MayBeMissing;
        }

        return Number <= groupCount;
    }
}
