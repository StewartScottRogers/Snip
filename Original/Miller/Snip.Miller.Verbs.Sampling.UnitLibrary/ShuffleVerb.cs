namespace Snip.Miller.Verbs.Sampling;

/// <summary>mlr 6.24.0's <c>shuffle</c>: its usage and its catalogue entry; it has no flags (<c>pkg/transformers/shuffle.go</c>).</summary>
internal static class ShuffleVerb
{
    private const string Name = "shuffle";

    private const string Usage =
        "Usage: mlr shuffle [options]\n" +
        "Outputs records randomly permuted. No output records are produced until\n" +
        "all input records are read. See also mlr bootstrap and mlr sample.\n" +
        "Options:\n" +
        "-h|--help Show this message.\n";

    private static readonly Dictionary<string, VerbFlagHandler<object?>> NoFlags = new(StringComparer.Ordinal);

    /// <summary>Gets the verb's catalogue entry.</summary>
    public static VerbEntry Entry { get; } = new(Name, Usage, Parse);

    private static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        return VerbFlagLoop.Run(cursor, null, NoFlags, Usage)
            ?? VerbParseResult.Parsed(cursor.Index, surroundings => new ShuffleTransformer(surroundings.RandomDraws));
    }
}
