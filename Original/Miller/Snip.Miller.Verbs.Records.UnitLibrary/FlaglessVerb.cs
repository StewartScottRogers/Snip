namespace Snip.Miller.Verbs.Records;

/// <summary>Reads the command line of a verb that knows no flag but <c>-h</c> and <c>--help</c>.</summary>
internal static class FlaglessVerb
{
    private static readonly Dictionary<string, VerbFlagHandler<string>> NoFlags = [];

    /// <summary>Makes the catalogue entry of such a verb when it takes no argument either.</summary>
    /// <param name="name">The verb's name.</param>
    /// <param name="usage">Its usage.</param>
    /// <param name="construct">Makes its transformer.</param>
    /// <returns>The entry.</returns>
    public static VerbEntry Entry(string name, string usage, Func<VerbSurroundings, IRecordTransformer> construct) =>
        new(name, usage, (arguments, verbIndex) =>
        {
            VerbArgumentCursor cursor = new(name, arguments, verbIndex);
            return ReadFlags(cursor, usage) ?? VerbParseResult.Parsed(cursor.Index, construct);
        });

    /// <summary>Reads the flags.</summary>
    /// <param name="cursor">The command line, positioned after the verb's name.</param>
    /// <param name="usage">The verb's usage.</param>
    /// <returns><see langword="null"/> when there was none; otherwise the help or the refusal.</returns>
    public static VerbParseResult? ReadFlags(VerbArgumentCursor cursor, string usage) => VerbFlagLoop.Run(cursor, usage, NoFlags, usage);
}
