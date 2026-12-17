namespace Snip.Ignore;

/// <summary>
/// One problem found while loading ignore files. The rest of the file still applies. The text an upstream prints for
/// it is each port's to build.
/// </summary>
/// <param name="Path">The ignore file: its full path, or for an explicit file the path as it was given.</param>
/// <param name="LineNumber">The 1-based line with the problem, or null when the file could not be read.</param>
/// <param name="Line">The line without its trailing blanks but with any leading <c>!</c>, or null when the file could not be read.</param>
/// <param name="Exception">
/// A <see cref="Globset.GlobSyntaxException"/> for a line; otherwise why the file could not be read.
/// </param>
public sealed record IgnoreFileError(string Path, int? LineNumber, string? Line, Exception Exception);
