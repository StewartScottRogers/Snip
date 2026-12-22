namespace Snip.Bat;

/// <summary>Reads bat's input files from the real disk, with the error texts bat 0.27.0 prints: Rust's
/// <c>io::Error</c> text for the platform, and on Linux and macOS bat's own message for a directory.</summary>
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
        if (Directory.Exists(path))
        {
            return new BatFileContents(null, windows ? $"'{path}': Access is denied. (os error 5)" : $"'{path}' is a directory.");
        }

        try
        {
            return new BatFileContents(readAllBytes(path), null);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new BatFileContents(null, $"'{path}': {OperatingSystemText(error)}");
        }
    }

    /// <inheritdoc/>
    public long? Size(string path)
    {
        FileInfo file = new(path);
        return file.Exists ? file.Length : null;
    }

    /// <inheritdoc/>
    public bool Exists(string path) => Path.Exists(path);

    /// <summary>Rust's <c>io::Error</c> text for an error, as bat prints it on this platform.</summary>
    /// <param name="error">The error.</param>
    /// <returns>The text.</returns>
    internal string OperatingSystemText(Exception error) => windows ? WindowsText(error) : UnixText(error);

    private static string WindowsText(Exception error) => error switch
    {
        FileNotFoundException => "The system cannot find the file specified. (os error 2)",
        DirectoryNotFoundException => "The system cannot find the path specified. (os error 3)",
        UnauthorizedAccessException => "Access is denied. (os error 5)",
        _ => error.Message,
    };

    private static string UnixText(Exception error) => error switch
    {
        FileNotFoundException or DirectoryNotFoundException => "No such file or directory (os error 2)",
        UnauthorizedAccessException => "Permission denied (os error 13)",
        _ => error.Message,
    };
}
