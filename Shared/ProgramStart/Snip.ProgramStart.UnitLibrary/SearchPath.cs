namespace Snip.ProgramStart;

/// <summary>Reads the value of <c>PATH</c>, as Go and Rust both do.</summary>
public static class SearchPath
{
    /// <summary>Splits a search path. On Windows quotation marks are left out, and a <c>;</c> between them separates nothing.</summary>
    /// <param name="searchPath">The value of <c>PATH</c>.</param>
    /// <param name="isWindows">Whether to follow Windows.</param>
    /// <returns>The directories, the empty ones too.</returns>
    public static IEnumerable<string> Split(string searchPath, bool isWindows)
    {
        ArgumentNullException.ThrowIfNull(searchPath);
        if (!isWindows)
        {
            return searchPath.Split(':');
        }

        // Every second part between quotation marks was inside them.
        IEnumerable<string> parts = searchPath.Split('"').Select((part, index) => index % 2 == 0 ? part.Replace(';', '\0') : part);
        return string.Concat(parts).Split('\0');
    }
}
