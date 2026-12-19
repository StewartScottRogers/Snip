using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>mlr 6.24.0's <c>fill-empty</c>: its flags, its usage and its registration entry.</summary>
internal static class FillEmptyVerb
{
    /// <summary>The verb's name.</summary>
    public const string Name = "fill-empty";

    /// <summary>What <c>mlr fill-empty --help</c> prints.</summary>
    public const string Usage =
        "Usage: mlr fill-empty [options]\n" +
        "Fills empty-string fields with specified fill-value.\n" +
        "Options:\n" +
        "-v {string} Fill-value: defaults to \"N/A\"\n" +
        "-S          Don't infer type -- so '-v 0' would fill string 0 not int 0.\n" +
        "-h|--help   Show this message.\n";

    private static readonly Dictionary<string, VerbOptionHandler<State>> Handlers = new(StringComparer.Ordinal)
    {
        ["-v"] = (state, option, cursor) => cursor.TakeValue(option, value => state.FillText = value),
        ["-S"] = (state, _, _) => KeepAsString(state),
    };

    /// <summary>Gets the verb's registration entry.</summary>
    public static ReshapeVerbEntry Entry { get; } = new(Name, Usage, Parse);

    /// <summary>Parses <c>fill-empty</c>'s flags.</summary>
    /// <param name="arguments">The whole argument list.</param>
    /// <param name="verbIndex">The index of the verb's name.</param>
    /// <returns>The parse result.</returns>
    public static VerbParseResult Parse(IReadOnlyList<string> arguments, int verbIndex)
    {
        VerbArgumentCursor cursor = new(Name, arguments, verbIndex);
        State state = new();
        VerbParseResult? stop = VerbFlagLoop.Run(cursor, state, Handlers, Usage, string.Empty);
        return stop ?? VerbParseResult.Parsed(cursor.Index, options => new FillEmptyTransformer(FillValue(state, options)));
    }

    private static MillerValue FillValue(State state, VerbConstructionOptions options) =>
        state.InferType ? options.InferType(state.FillText) : MillerValue.FromString(state.FillText);

    private static string? KeepAsString(State state)
    {
        state.InferType = false;
        return null;
    }

    private sealed class State
    {
        public string FillText { get; set; } = "N/A";

        public bool InferType { get; set; } = true;
    }
}
