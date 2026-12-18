using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>
/// Miller's <c>join</c> verb, as mlr 6.24.0 has it: read its flags, then make the record
/// transformer that joins the right records (the main input) with the left file's.
/// </summary>
public static class JoinVerb
{
    /// <summary>The verb's name on Miller's command line.</summary>
    public const string Name = "join";

    /// <summary>Reads join's flags as mlr 6.24.0 does, from just after the verb's name up to the first argument that is not a flag, or <c>--</c>.</summary>
    /// <param name="arguments">The whole command line.</param>
    /// <param name="verbIndex">The index of <c>join</c> in <paramref name="arguments"/>.</param>
    /// <param name="leftFileFormat">Miller's main flag table, for the left file's input flags.</param>
    /// <returns>The options and where they end, mlr's message for bad flags, or a request for help.</returns>
    public static JoinParse Parse(IReadOnlyList<string> arguments, int verbIndex, IJoinLeftFileFormat leftFileFormat)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(leftFileFormat);
        return JoinFlagParser.Parse(arguments, verbIndex, leftFileFormat);
    }

    /// <summary>Makes the transformer for options <see cref="Parse"/> read: the default unsorted join, or the sorted join for <c>-s</c>.</summary>
    /// <param name="options">The options.</param>
    /// <param name="leftRecordSource">Where the left file's records come from; nothing is read until the first record or the end of stream.</param>
    /// <returns>The transformer.</returns>
    public static IRecordTransformer CreateTransformer(JoinOptions options, IJoinLeftRecordSource leftRecordSource)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(leftRecordSource);
        return options.AllowUnsortedInput
            ? new UnsortedJoinTransformer(options, leftRecordSource)
            : new SortedJoinTransformer(options, leftRecordSource);
    }
}
