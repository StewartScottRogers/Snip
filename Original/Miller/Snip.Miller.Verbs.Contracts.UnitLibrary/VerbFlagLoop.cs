namespace Snip.Miller.Verbs.Contracts;

/// <summary>
/// The flag loop every mlr 6.24.0 verb parser runs: it reads arguments while they start with <c>-</c>, stops before
/// <c>--</c>, answers <c>-h</c> and <c>--help</c> with the usage, and refuses a flag the verb does not know.
/// </summary>
public static class VerbFlagLoop
{
    /// <summary>Reads the verb's flags into <paramref name="settings"/>.</summary>
    /// <typeparam name="TSettings">What the verb's flags are read into.</typeparam>
    /// <param name="cursor">The command line, positioned after the verb's name.</param>
    /// <param name="settings">What the flags are read into.</param>
    /// <param name="handlers">The verb's flags.</param>
    /// <param name="usage">What <c>-h</c> and <c>--help</c> print.</param>
    /// <param name="writesUsageBeforeNotRecognized">Whether the verb writes its usage to standard error before the message about a flag it does not know, as some do.</param>
    /// <param name="notRecognizedText">For a verb that answers a flag it does not know otherwise: everything it writes to standard error, but the final newline.</param>
    /// <returns><see langword="null"/> when every flag was good; otherwise the help or the failure.</returns>
    public static VerbParseResult? Run<TSettings>(
        VerbArgumentCursor cursor,
        TSettings settings,
        IReadOnlyDictionary<string, VerbFlagHandler<TSettings>> handlers,
        string usage,
        bool writesUsageBeforeNotRecognized = false,
        string? notRecognizedText = null)
    {
        ArgumentNullException.ThrowIfNull(cursor);
        ArgumentNullException.ThrowIfNull(handlers);
        while (cursor.AtFlag)
        {
            VerbParseResult? stop = TakeFlag(cursor, settings, handlers, usage, flag => notRecognizedText ?? NotRecognized(cursor.Verb, flag, writesUsageBeforeNotRecognized ? usage : string.Empty));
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
        Func<string, string> describeNotRecognized)
    {
        string flag = cursor.Current;
        cursor.Advance();
        if (flag is "-h" or "--help")
        {
            return VerbParseResult.Help(usage);
        }

        if (handlers.TryGetValue(flag, out VerbFlagHandler<TSettings>? handler))
        {
            return handler(settings, flag, cursor);
        }

        return VerbParseResult.Failed(describeNotRecognized(flag));
    }

    private static string NotRecognized(string verb, string flag, string usageFirst) => $"{usageFirst}mlr {verb}: option \"{flag}\" not recognized";
}
