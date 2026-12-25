using Snip.Globset;

namespace Snip.Fd;

/// <summary>What fd 10.5.2, by its globset crate, says about a glob that does not parse.</summary>
internal static class FdGlobErrorText
{
    /// <summary>Returns the text, such as <c>error parsing glob '[': unclosed character class; missing ']'</c>.</summary>
    /// <param name="glob">The glob as given.</param>
    /// <param name="error">What is wrong with it.</param>
    /// <returns>The text, without a line feed.</returns>
    public static string Describe(string glob, GlobSyntaxException error) => $"error parsing glob '{glob}': {Reason(error)}";

    // Groups may nest as deep as they like in fd, so that error of globset's does not occur.
    private static string Reason(GlobSyntaxException glob) => glob.Error switch
    {
        GlobSyntaxError.UnclosedClass => "unclosed character class; missing ']'",
        GlobSyntaxError.InvalidRange => $"invalid range; '{glob.InvalidRange.GetValueOrDefault().Start}' > '{glob.InvalidRange.GetValueOrDefault().End}'",
        GlobSyntaxError.UnopenedAlternates => "unopened alternate group; missing '{' (maybe escape '}' with '[}]'?)",
        GlobSyntaxError.UnclosedAlternates => "unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)",
        _ => "dangling '\\'",
    };
}
