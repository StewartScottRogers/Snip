namespace Snip.Ripgrep;

/// <summary>Reads a file of patterns or of paths named on the command line.</summary>
internal static class InputFile
{
    /// <summary>The file's text.</summary>
    /// <param name="path">The path as given.</param>
    /// <param name="environment">The machine.</param>
    /// <exception cref="RipgrepStoppedException">The file cannot be read.</exception>
    public static string ReadText(string path, RipgrepEnvironment environment)
    {
        try
        {
            return File.ReadAllText(Path.Combine(environment.WorkingDirectory, path));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw RipgrepStoppedException.FromRipgrep($"{path}: {FileSystemErrorText.Describe(exception, environment.IsWindows)}");
        }
    }
}
