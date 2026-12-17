namespace Snip.Ignore;

/// <summary>One ignore file's rules as they apply to the entries of one directory.</summary>
/// <param name="Rules">The rules.</param>
/// <param name="Prefix">
/// What to put before an entry's name to get its path relative to the directory the rules are anchored to: empty, or
/// ending in <c>/</c>.
/// </param>
internal readonly record struct AppliedIgnoreRules(IgnoreRules Rules, string Prefix)
{
    /// <summary>What the rules say about the directory's entry <paramref name="name"/>.</summary>
    public IgnoreMatch Match(string name, bool isDirectory) => Rules.Match(Prefix + name, isDirectory);

    /// <summary>The same rules as they apply inside the directory's child <paramref name="childName"/>.</summary>
    public AppliedIgnoreRules Inside(string childName) => new(Rules, Prefix + childName + "/");
}
