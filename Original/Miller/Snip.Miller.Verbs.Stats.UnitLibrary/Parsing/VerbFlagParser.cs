namespace Snip.Miller.Verbs.Stats.Parsing;

/// <summary>Miller's flag loop, shared by every stats verb: flags until a non-flag or <c>--</c>, then the transformer.</summary>
internal static class VerbFlagParser
{
    /// <summary>Parses a verb's flags.</summary>
    /// <param name="arguments">mlr's arguments.</param>
    /// <param name="verbIndex">The index of the verb's name.</param>
    /// <param name="flags">The verb's flags, empty.</param>
    /// <returns>The outcome.</returns>
    public static VerbParseOutcome Parse(IReadOnlyList<string> arguments, int verbIndex, IVerbFlags flags)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        VerbArgumentCursor cursor = new(arguments, verbIndex);
        try
        {
            while (cursor.TryTakeFlag(out string flag))
            {
                if (flag is "-h" or "--help")
                {
                    return VerbParseOutcome.HelpRequested();
                }

                flags.Apply(flag, cursor);
            }

            return VerbParseOutcome.Parsed(flags.Build(), cursor.Index);
        }
        catch (VerbFlagException exception)
        {
            return VerbParseOutcome.Failed(exception.Message, exception.ExitCode);
        }
    }
}
