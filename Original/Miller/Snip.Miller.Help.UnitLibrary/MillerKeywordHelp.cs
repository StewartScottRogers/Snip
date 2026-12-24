namespace Snip.Miller.Help;

/// <summary>What mlr 6.24.0's help prints about the DSL's keywords.</summary>
public static class MillerKeywordHelp
{
    private static readonly IReadOnlyList<KeyValuePair<string, string>> Usages = MillerHelpAsset.Read("Keywords");

    private static readonly Dictionary<string, string> UsagesByName = new(Usages, StringComparer.Ordinal);

    /// <summary>Gets the keywords in the order of <c>mlr help list-keywords</c>.</summary>
    public static IReadOnlyList<string> Names { get; } = [.. Usages.Select(usage => usage.Key)];

    /// <summary>Gives what <c>mlr help keyword</c> prints for one keyword.</summary>
    /// <param name="name">The keyword.</param>
    /// <param name="heading">Gives the name that heads a usage as it is written, with its colour if it has one.</param>
    /// <returns>The usage, or <see langword="null"/> when Miller's help has no such keyword.</returns>
    public static string? Usage(string name, Func<string, string> heading)
    {
        ArgumentNullException.ThrowIfNull(heading);
        return UsagesByName.TryGetValue(name, out string? usage) ? heading(name) + usage[name.Length..] : null;
    }

    /// <summary>Gives what <c>mlr help usage-keywords</c> prints: every usage, with an empty line between two.</summary>
    /// <param name="heading">Gives the name that heads a usage as it is written, with its colour if it has one.</param>
    /// <returns>The usages.</returns>
    public static string AllUsages(Func<string, string> heading) => string.Join('\n', Names.Select(name => Usage(name, heading)));
}
