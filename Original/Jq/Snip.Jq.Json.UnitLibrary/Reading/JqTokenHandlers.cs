namespace Snip.Jq.Json.Reading;

/// <summary>Picks the handler for a structural character from a table, in the order <c>[{:,]}</c>.</summary>
internal static class JqTokenHandlers
{
    private const string StructuralCharacters = "[{:,]}";

    public static string? Apply(Func<JqParserState, string?>[] handlers, JqParserState state, byte character)
    {
        return handlers[StructuralCharacters.IndexOf((char)character, StringComparison.Ordinal)](state);
    }
}
