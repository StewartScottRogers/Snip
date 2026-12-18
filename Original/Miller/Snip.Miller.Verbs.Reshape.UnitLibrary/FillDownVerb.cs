namespace Snip.Miller.Verbs.Reshape;

/// <summary>mlr 6.24.0's <c>fill-down</c>: its flags, its usage and its registration entry.</summary>
internal static class FillDownVerb
{
    /// <summary>The verb's name.</summary>
    public const string Name = "fill-down";

    /// <summary>What <c>mlr fill-down --help</c> prints.</summary>
    public const string Usage =
        "Usage: mlr fill-down [options]\n" +
        "If a given record has a missing value for a given field, fill that from\n" +
        "the corresponding value from a previous record, if any.\n" +
        "By default, a 'missing' field either is absent, or has the empty-string value.\n" +
        "With -a, a field is 'missing' only if it is absent.\n" +
        "\n" +
        "Options:\n" +
        "--all               Operate on all fields in the input.\n" +
        "-a|--only-if-absent If a given record has a missing value for a given field,\n" +
        "                    fill that from the corresponding value from a previous\n" +
        "                    record, if any. By default, a 'missing' field either is\n" +
        "                    absent, or has the empty-string value. With -a, a field is\n" +
        "                    'missing' only if it is absent.\n" +
        "-f {a,b,c}          Field names for fill-down.\n" +
        "-h|--help           Show this message.\n";

    private static readonly Dictionary<string, VerbOptionHandler<State>> Handlers = new(StringComparer.Ordinal)
    {
        ["--all"] = (state, _, _) => SetAll(state),
        ["-a"] = (state, _, _) => SetOnlyIfAbsent(state),
        ["--only-if-absent"] = (state, _, _) => SetOnlyIfAbsent(state),
        ["-f"] = (state, option, cursor) => cursor.TakeList(option, names => state.FieldNames = names),
    };

    /// <summary>Gets the verb's registration entry.</summary>
    public static ReshapeVerbEntry Entry { get; } = new(Name, Usage, Parse);

    /// <summary>Parses <c>fill-down</c>'s flags.</summary>
    /// <param name="arguments">The whole argument list.</param>
    /// <param name="verbIndex">The index of the verb's name.</param>
    /// <returns>The parse result.</returns>
    public static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        State state = new();
        VerbParseResult? stop = VerbFlagLoop.Run(cursor, state, Handlers, Usage, string.Empty);
        if (stop is not null)
        {
            return stop;
        }

        if (state.FieldNames is null && !state.All)
        {
            return VerbParseResult.Failed("mlr fill-down: -f field names or --all required");
        }

        return VerbParseResult.Parsed(cursor.Index, _ => new FillDownTransformer(state.All ? null : state.FieldNames, state.OnlyIfAbsent));
    }

    private static string? SetAll(State state)
    {
        state.All = true;
        return null;
    }

    private static string? SetOnlyIfAbsent(State state)
    {
        state.OnlyIfAbsent = true;
        return null;
    }

    private sealed class State
    {
        public List<string>? FieldNames { get; set; }

        public bool All { get; set; }

        public bool OnlyIfAbsent { get; set; }
    }
}
