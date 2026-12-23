namespace Snip.Miller.Verbs.Output;

/// <summary>
/// The flag loop of <c>tee</c> and <c>split</c>: as every verb's (<see cref="VerbFlagLoop"/>), but a flag that is not the
/// verb's own is looked up among the main flags before it is refused.
/// </summary>
internal static class OutputVerbFlagLoop
{
    /// <summary>Reads the verb's flags into <paramref name="settings"/>.</summary>
    /// <typeparam name="TSettings">What the verb's own flags are read into.</typeparam>
    /// <param name="cursor">The command line, positioned after the verb's name.</param>
    /// <param name="settings">What the verb's own flags are read into.</param>
    /// <param name="handlers">The verb's own flags.</param>
    /// <param name="usage">What <c>-h</c> and <c>--help</c> print.</param>
    /// <param name="mainFlags">The main flags and the command line they are read from.</param>
    /// <param name="notRecognized">Makes the message about a flag neither the verb nor the main table has.</param>
    /// <returns><see langword="null"/> when every flag was good; otherwise the help or the failure.</returns>
    public static VerbParseResult? Run<TSettings>(
        VerbArgumentCursor cursor,
        TSettings settings,
        IReadOnlyDictionary<string, VerbFlagHandler<TSettings>> handlers,
        string usage,
        MainFlagCollector mainFlags,
        Func<string, string> notRecognized)
    {
        while (cursor.AtFlag)
        {
            VerbParseResult? stop = TakeFlag(cursor, settings, handlers, usage, mainFlags, notRecognized);
            if (stop is not null)
            {
                return stop;
            }
        }

        return null;
    }

    private static VerbParseResult? TakeFlag<TSettings>(
        VerbArgumentCursor cursor,
        TSettings settings,
        IReadOnlyDictionary<string, VerbFlagHandler<TSettings>> handlers,
        string usage,
        MainFlagCollector mainFlags,
        Func<string, string> notRecognized)
    {
        string flag = cursor.Current;
        if (flag is "-h" or "--help")
        {
            return VerbParseResult.Help(usage);
        }

        if (handlers.TryGetValue(flag, out VerbFlagHandler<TSettings>? handler))
        {
            cursor.Advance();
            return handler(settings, flag, cursor);
        }

        return TakeMainFlag(cursor, mainFlags, notRecognized(flag));
    }

    private static VerbParseResult? TakeMainFlag(VerbArgumentCursor cursor, MainFlagCollector mainFlags, string notRecognized)
    {
        VerbMainFlag taken = mainFlags.Take(cursor);
        if (taken.ErrorText is not null)
        {
            return VerbParseResult.Failed(taken.ErrorText);
        }

        return taken.NextArgumentIndex is null ? cursor.Error(notRecognized) : null;
    }
}
