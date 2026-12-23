namespace Snip.Miller.Options;

/// <summary>The names of one main flag mlr 6.24.0 has.</summary>
/// <param name="Name">The flag's name, such as <c>--csv</c>.</param>
/// <param name="AltNames">Its aliases, such as <c>-c</c> and <c>--c2c</c>, in the order mlr's help names them.</param>
public sealed record MillerMainFlagNames(string Name, IReadOnlyList<string> AltNames)
{
    /// <summary>Gets the names of every main flag the command line accepts, from the table that parses them.</summary>
    public static IReadOnlyList<MillerMainFlagNames> All { get; } = [.. MillerFlagTable.Flags.Select(flag => new MillerMainFlagNames(flag.Name, flag.AltNames))];
}
