using Snip.Globset;

namespace Snip.Bat.Syntax.Selection.Mapping;

/// <summary>The text bat (the globset crate) gives for a <c>--map-syntax</c> glob that does not parse.</summary>
internal static class GlobErrorText
{
    /// <summary>Formats globset's <c>error parsing glob '...': ...</c> message for a glob syntax error.</summary>
    /// <param name="error">The syntax error.</param>
    /// <returns>The message, without bat's <c>[bat error]: </c> prefix.</returns>
    public static string Format(GlobSyntaxException error) => $"error parsing glob '{error.Pattern}': {Describe(error)}";

    private static string Describe(GlobSyntaxException error) => error.Error switch
    {
        GlobSyntaxError.UnclosedClass => "unclosed character class; missing ']'",
        GlobSyntaxError.InvalidRange => $"invalid range; '{error.InvalidRange.GetValueOrDefault().Start}' > '{error.InvalidRange.GetValueOrDefault().End}'",
        GlobSyntaxError.UnopenedAlternates => "unopened alternate group; missing '{' (maybe escape '}' with '[}]'?)",
        GlobSyntaxError.UnclosedAlternates => "unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)",
        _ => "dangling '\\'",
    };
}
