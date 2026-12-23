using System.Text;

namespace Snip.Gdu;

/// <summary>gdu's <c>--write-config</c> on disk: replaces the config file with the run's settings.</summary>
internal static class GduConfigWriter
{
    /// <summary>Writes <paramref name="text"/> as the whole file.</summary>
    /// <param name="path">The config file, as given or gdu's default.</param>
    /// <param name="text">The YAML.</param>
    /// <param name="windows">Whether error texts are worded as on Windows.</param>
    /// <returns>gdu's message when the file could not be opened or written, else null.</returns>
    public static string? Write(string path, string text, bool windows)
    {
        using FileStream? file = GduTruncatedFile.Open(path, windows, out string? error);
        error ??= FindWriteFailure(file!, path, text);
        return error is null ? null : $"error writing config file {path}: {error}";
    }

    /// <summary>Writes the text to the open file, such as onto a disk that may be full.</summary>
    /// <param name="file">The file.</param>
    /// <param name="path">Its path as given.</param>
    /// <param name="text">The text.</param>
    /// <returns>Go's error text, or null once it is written.</returns>
    internal static string? FindWriteFailure(Stream file, string path, string text)
    {
        try
        {
            file.Write(Encoding.UTF8.GetBytes(text));
            return null;
        }
        catch (IOException failure)
        {
            return $"write {path}: {failure.Message}";
        }
    }
}
