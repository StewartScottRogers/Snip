namespace Snip.Miller.Verbs.Fields;

/// <summary>Reads the command line of a verb whose only flags are <c>-h</c> and <c>--help</c>.</summary>
internal static class FlaglessVerb
{
    private static readonly Dictionary<string, VerbFlagHandler<object?>> NoFlags = [];

    /// <summary>Makes the verb's catalogue entry.</summary>
    /// <param name="name">The verb's name.</param>
    /// <param name="usage">What <c>--help</c> prints.</param>
    /// <param name="construct">Makes the verb's transformer.</param>
    /// <param name="writesUsageBeforeNotRecognized">Whether the usage comes before the message about a flag it does not know.</param>
    /// <returns>The entry.</returns>
    public static VerbEntry Entry(string name, string usage, Func<VerbSurroundings, IRecordTransformer> construct, bool writesUsageBeforeNotRecognized = false) =>
        new(name, usage, (arguments, verbIndex) =>
        {
            VerbArgumentCursor cursor = new(name, arguments, verbIndex);
            return VerbFlagLoop.Run(cursor, null, NoFlags, usage, writesUsageBeforeNotRecognized)
                ?? VerbParseResult.Parsed(cursor.Index, construct);
        });
}
