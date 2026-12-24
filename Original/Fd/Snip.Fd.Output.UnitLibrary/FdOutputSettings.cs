namespace Snip.Fd.Output;

/// <summary>How fd prints each result.</summary>
/// <param name="NativeSeparator">The platform's own directory separator: '\' on Windows, '/' elsewhere.</param>
/// <param name="PathSeparator">
/// The separator printed in place of the native one (<c>--path-separator</c>, or <c>/</c> when fd
/// runs on Windows with <c>MSYSTEM</c> set), or <see langword="null"/> to print the native one.
/// </param>
/// <param name="NullSeparator">Whether each result ends in NUL (<c>-0</c>) rather than a newline.</param>
/// <param name="StripCurrentDirectoryPrefix">Whether a leading <c>./</c> is removed from each path.</param>
/// <param name="Format">The <c>--format</c> template, or <see langword="null"/> to print the path.</param>
public sealed record FdOutputSettings(
    char NativeSeparator,
    string? PathSeparator,
    bool NullSeparator,
    bool StripCurrentDirectoryPrefix,
    FdFormatTemplate? Format)
{
    /// <summary>Gets a value indicating whether control and invisible characters are written as text, as fd does at a terminal.</summary>
    public bool EscapesInvisibleCharacters { get; init; }
}
