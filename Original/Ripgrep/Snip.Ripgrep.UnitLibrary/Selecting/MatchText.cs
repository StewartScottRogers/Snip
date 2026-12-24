using Snip.Globset;
using Snip.Ripgrep.Options.FileTypes;
using Snip.Ripgrep.Searcher.Preprocessing;

namespace Snip.Ripgrep.Selecting;

/// <summary>Writes the rule that decided about an entry as rg's <c>--debug</c> shows it: the Rust value that stands for it.</summary>
internal static class MatchText
{
    /// <summary>The entry is hidden.</summary>
    public const string Hidden = "Hidden";

    /// <summary>There is a <c>-g</c> glob that selects files, and none matches this one.</summary>
    public const string NoOverride = "Override(Glob(UnmatchedIgnore))";

    /// <summary>There is a <c>-t</c>, and no selected type has a glob that matches.</summary>
    public const string NoType = "Types(Glob(UnmatchedIgnore))";

    /// <summary>A <c>-g</c> or <c>--iglob</c> glob matches.</summary>
    /// <param name="glob">The glob.</param>
    /// <param name="rejects">Whether it starts with <c>!</c>.</param>
    public static string ForOverride(GitignoreGlob glob, bool rejects) => $"Override(Glob(Matched({Describe(glob, rejects, "None")})))";

    /// <summary>A line of an ignore file matches.</summary>
    /// <param name="glob">The line's glob.</param>
    /// <param name="isWhitelist">Whether the line starts with <c>!</c>.</param>
    /// <param name="file">The ignore file, as rg names it.</param>
    public static string ForIgnoreFile(GitignoreGlob glob, bool isWhitelist, string file) =>
        $"Gitignore({Describe(glob, isWhitelist, $"Some({RustDebugText.Quote(file)})")})";

    /// <summary>A file type matches.</summary>
    /// <param name="type">The type.</param>
    public static string ForType(FileTypeDefinition type) =>
        $"Types(Glob(Matched {{ def: FileTypeDef {{ name: {RustDebugText.Quote(type.Name)}, globs: {RustDebugText.QuoteList(type.Globs)} }} }}))";

    private static string Describe(GitignoreGlob glob, bool startsWithNot, string from)
    {
        string original = startsWithNot ? "!" + glob.Pattern : glob.Pattern;
        return $"Glob {{ from: {from}, original: {RustDebugText.Quote(original)}, actual: {RustDebugText.Quote(ActualGlob(glob, startsWithNot))}, "
            + $"is_whitelist: {Bool(startsWithNot)}, is_only_dir: {Bool(glob.IsDirectoryOnly)} }}";
    }

    // The glob that ripgrep makes of the line.
    private static string ActualGlob(GitignoreGlob glob, bool startsWithNot)
    {
        string actual = WithoutMarks(glob, startsWithNot);
        bool matchesAnywhere = !glob.IsAnchored && actual != "**";
        actual = matchesAnywhere ? "**/" + actual : actual;
        return actual.EndsWith("/**", StringComparison.Ordinal) ? actual + "/*" : actual;
    }

    // Without the slashes that only say where and what it matches, and the backslash that takes a first character literally.
    private static string WithoutMarks(GitignoreGlob glob, bool startsWithNot)
    {
        string actual = glob.Pattern;
        if (actual.StartsWith('/') || (!startsWithNot && EscapesFirst(actual)))
        {
            actual = actual[1..];
        }

        return glob.IsDirectoryOnly ? WithoutLastSlash(actual) : actual;
    }

    private static bool EscapesFirst(string glob) => glob.StartsWith("\\!", StringComparison.Ordinal) || glob.StartsWith("\\#", StringComparison.Ordinal);

    // The slash itself can be escaped.
    private static string WithoutLastSlash(string glob) => glob.EndsWith("\\/", StringComparison.Ordinal) ? glob[..^2] : glob[..^1];

    private static string Bool(bool value) => value ? "true" : "false";
}
