namespace Snip.Gdu.Options;

/// <summary>The outcome of reading a config file: its text, or Go's error text.</summary>
/// <param name="Text">The file's text, or null when it could not be read.</param>
/// <param name="Error">Go's error text when it could not be read (<c>open x.yaml: The system cannot find the file specified.</c>), else null.</param>
/// <param name="NotFound">Whether it could not be read because it does not exist.</param>
public sealed record GduConfigFileRead(string? Text, string? Error, bool NotFound)
{
    /// <summary>A file read whole.</summary>
    /// <param name="text">The file's text.</param>
    public static GduConfigFileRead Read(string text) => new(text, null, false);

    /// <summary>A file that could not be read.</summary>
    /// <param name="error">Go's error text.</param>
    /// <param name="notFound">Whether the file does not exist.</param>
    public static GduConfigFileRead Failed(string error, bool notFound) => new(null, error, notFound);
}
