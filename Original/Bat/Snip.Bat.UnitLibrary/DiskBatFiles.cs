using Snip.Bat.Themes.Selection;

namespace Snip.Bat;

/// <summary>Reads bat's input files from the real disk, with the error texts bat 0.27.0 prints: Rust's
/// <c>io::Error</c> text for the platform, and on Linux and macOS bat's own message for a directory. A name is shown with its control characters made visible, as bat shows it.</summary>
/// <param name="windows">Whether to give Windows' error texts rather than those of Linux and macOS.</param>
/// <param name="readAllBytes">Reads a whole file: <see cref="File.ReadAllBytes(string)"/>, or a fake in tests.</param>
internal sealed class DiskBatFiles(bool windows, Func<string, byte[]> readAllBytes) : IBatFiles
{
    /// <summary>Creates the reader over <see cref="File.ReadAllBytes(string)"/>.</summary>
    /// <param name="windows">Whether to give Windows' error texts.</param>
    public DiskBatFiles(bool windows)
        : this(windows, File.ReadAllBytes)
    {
    }

    /// <inheritdoc/>
    public BatFileContents Read(string path)
    {
        string name = TerminalTextSanitizer.Sanitize(path);
        if (Directory.Exists(path))
        {
            return new BatFileContents(null, windows ? $"'{name}': Access is denied. (os error 5)" : $"'{name}' is a directory.");
        }

        try
        {
            return new BatFileContents(readAllBytes(path), null);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new BatFileContents(null, $"'{name}': {OperatingSystemText(error)}");
        }
        catch (ArgumentException) // .NET refuses the name before the system sees it.
        {
            return new BatFileContents(null, $"'{name}': {RefusedNameText(path)}");
        }
    }

    /// <inheritdoc/>
    // FileInfo throws for a name that Path.Exists only denies.
    public long? Size(string path) =>
        Path.Exists(path) && new FileInfo(path) is { Exists: true } file ? file.Length : null;

    /// <inheritdoc/>
    public bool Exists(string path) => Path.Exists(path);

    /// <summary>Rust's <c>io::Error</c> text for an error, as bat prints it on this platform.</summary>
    /// <param name="error">The error.</param>
    /// <returns>The text.</returns>
    internal string OperatingSystemText(Exception error) => SystemErrorText.Of(error, windows);

    // Rust's text for a NUL, and Windows' own for a name of blanks only.
    private string RefusedNameText(string path) => path.Contains('\0')
        ? windows ? "strings passed to WinAPI cannot contain NULs" : "file name contained an unexpected NUL byte"
        : "The filename, directory name, or volume label syntax is incorrect. (os error 123)";
}
