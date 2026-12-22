using Snip.Globset;

namespace Snip.Ripgrep.Selecting;

/// <summary>The text rg 16.0.0 gives for a <c>-g</c> glob or an ignore-file line that does not parse.</summary>
internal static class GlobErrorText
{
    /// <summary>Formats <c>error parsing glob '...': ...</c>.</summary>
    /// <param name="glob">The glob as the user wrote it, with any <c>!</c>.</param>
    /// <param name="problem">What is wrong with it.</param>
    public static string Format(string glob, GlobSyntaxException problem) => $"error parsing glob '{glob}': {Describe(problem)}";

    private static string Describe(GlobSyntaxException problem) => problem.Error switch
    {
        GlobSyntaxError.UnclosedClass => "unclosed character class; missing ']'",
        GlobSyntaxError.InvalidRange => $"invalid range; '{problem.InvalidRange.GetValueOrDefault().Start}' > '{problem.InvalidRange.GetValueOrDefault().End}'",
        GlobSyntaxError.UnopenedAlternates => "unopened alternate group; missing '{' (maybe escape '}' with '[}]'?)",
        GlobSyntaxError.UnclosedAlternates => "unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)",
        GlobSyntaxError.DanglingEscape => "dangling '\\'",
        _ => "alternate groups nested too deeply",
    };
}
