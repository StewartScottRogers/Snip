namespace Snip.Miller.Options;

/// <summary>
/// What the injected file reader gives back: a file's whole text, or why it could not be read,
/// in Go's words (<c>open missing.csv: no such file or directory</c>).
/// </summary>
/// <param name="Contents">The file's text, or <see langword="null"/> when it could not be read.</param>
/// <param name="ErrorText">Why the file could not be read, or <see langword="null"/> when it was.</param>
public sealed record MillerFileRead(string? Contents, string? ErrorText)
{
    /// <summary>Gets a value indicating whether the file could be opened, also when reading it then failed, which Go words <c>read x: ...</c>, as for a folder.</summary>
    public bool WasOpened => this.ErrorText is null || this.ErrorText.StartsWith("read ", StringComparison.Ordinal);

    /// <summary>Makes the result of a file that was read.</summary>
    /// <param name="contents">The file's text.</param>
    /// <returns>The result.</returns>
    public static MillerFileRead Success(string contents) => new(contents, null);

    /// <summary>Makes the result of a file that could not be read.</summary>
    /// <param name="errorText">Why, as Go's error reads: <c>open x: ...</c>, or <c>read x: ...</c> once it was open.</param>
    /// <returns>The result.</returns>
    public static MillerFileRead Failure(string errorText) => new(null, errorText);
}
