using Snip.Jq.Parser;

namespace Snip.Jq.Evaluator.Modules;

/// <summary>The stderr text of jq-1.8.2's linker messages (src/linker.c and <c>locfile_locate</c>).</summary>
internal static class JqModuleText
{
    private const string TopLevel = " at <top-level>, line ";

    /// <summary>A linker message (<c>module not found</c>, <c>circular import</c>, a bad path): jq's own newline, then the reporter's.</summary>
    public static string Plain(string message, string newline) => $"jq: error: {message}{newline}{newline}";

    /// <summary>A file that could not be loaded.</summary>
    public static string LoadFailure(string path, string reason, string newline) => $"jq: error loading data file {path}: {reason}{newline}{newline}";

    /// <summary>A library that has a main expression, which jq reports with its prefix twice.</summary>
    public static string LibraryHasMain(string newline) => $"jq: error: jq: error: {LibraryHasMainMessage}{newline}";

    /// <summary>Gets the message of a library that has a main expression.</summary>
    public static string LibraryHasMainMessage => "library should only have function definitions, not a main expression";

    /// <summary>An error located in a module's file: as in the main program, with the file's path for <c>&lt;top-level&gt;</c>.</summary>
    public static string Located(byte[] source, JqSyntaxError error, string path, string newline)
    {
        string text = JqErrorRenderer.Render(source, error, newline);
        int marker = text.LastIndexOf(TopLevel, text.IndexOf(newline, StringComparison.Ordinal), StringComparison.Ordinal);
        return string.Concat(text.AsSpan(0, marker), $" at {path}, line ", text.AsSpan(marker + TopLevel.Length));
    }
}
