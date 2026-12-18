namespace Snip.Miller.Verbs.Reshape;

/// <summary>The flag loop every mlr 6.24.0 verb parser runs: read arguments while they start with <c>-</c>, stopping at <c>--</c>.</summary>
internal static class VerbFlagLoop
{
    /// <summary>Reads the verb's flags into <paramref name="state"/>.</summary>
    /// <typeparam name="TState">The verb's parse state.</typeparam>
    /// <param name="cursor">The command line, positioned after the verb's name.</param>
    /// <param name="state">The parse state.</param>
    /// <param name="handlers">The verb's flags.</param>
    /// <param name="usage">What <c>-h</c> and <c>--help</c> print.</param>
    /// <param name="unrecognizedPrefix">What goes on stderr before the not-recognized message (<c>nest</c> prints its usage there).</param>
    /// <returns><see langword="null"/> when every flag was good; otherwise the help or failure result.</returns>
    public static VerbParseResult? Run<TState>(VerbArgumentCursor cursor, TState state, IReadOnlyDictionary<string, VerbOptionHandler<TState>> handlers, string usage, string unrecognizedPrefix)
    {
        while (!cursor.AtEnd && IsFlag(cursor.Current))
        {
            string option = cursor.Current;
            cursor.Advance();
            VerbParseResult? stop = RunOne(cursor, state, handlers, option, usage, unrecognizedPrefix);
            if (stop is not null)
            {
                return stop;
            }
        }

        return null;
    }

    /// <summary>Tells whether an argument is a flag: it starts with <c>-</c> and is not <c>--</c>.</summary>
    /// <param name="argument">The argument.</param>
    /// <returns><see langword="true"/> for a flag.</returns>
    public static bool IsFlag(string argument) => argument.StartsWith('-') && argument != "--";

    private static VerbParseResult? RunOne<TState>(VerbArgumentCursor cursor, TState state, IReadOnlyDictionary<string, VerbOptionHandler<TState>> handlers, string option, string usage, string unrecognizedPrefix)
    {
        if (option is "-h" or "--help")
        {
            return VerbParseResult.Help(usage);
        }

        if (!handlers.TryGetValue(option, out VerbOptionHandler<TState>? handler))
        {
            return VerbParseResult.Failed($"{unrecognizedPrefix}mlr {cursor.Verb}: option \"{option}\" not recognized");
        }

        string? error = handler(state, option, cursor);
        return error is null ? null : VerbParseResult.Failed(error);
    }
}
