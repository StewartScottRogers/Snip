using Snip.Globset;

namespace Snip.Ripgrep.Options.FileTypes;

/// <summary>The text rg (the globset crate) gives for a glob that does not parse.</summary>
internal static class FileTypeGlobErrorText
{
    /// <summary>Formats rg's <c>error parsing glob '...': ...</c> message for a glob syntax error.</summary>
    /// <param name="error">The syntax error.</param>
    /// <returns>The message, without the <c>rg: </c> prefix.</returns>
    public static string Format(GlobSyntaxException error) => $"error parsing glob '{error.Pattern}': {Describe(error)}";

    private static string Describe(GlobSyntaxException error) => error.Error switch
    {
        GlobSyntaxError.UnclosedClass => "unclosed character class; missing ']'",
        GlobSyntaxError.InvalidRange => $"invalid range; '{error.InvalidRange.GetValueOrDefault().Start}' > '{error.InvalidRange.GetValueOrDefault().End}'",
        GlobSyntaxError.UnopenedAlternates => "unopened alternate group; missing '{' (maybe escape '}' with '[}]'?)",
        GlobSyntaxError.UnclosedAlternates => "unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)",
        GlobSyntaxError.DanglingEscape => "dangling '\\'",
        _ => "alternate groups nested too deeply",
    };
}
