using System.Text;
using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Git.Files;

/// <summary>
/// Reads the files of a git directory. Whoever made the repository chose what stands there, so only a regular file of a
/// bounded size is read: a pipe would never answer and a device never end.
/// </summary>
internal static class GitFileReader
{
    /// <summary>The most bytes read of a file git keeps to a line or a page: <c>.git</c>, <c>HEAD</c>, a ref, a configuration file.</summary>
    public const int SmallFileLimit = 1 << 20;

    /// <summary>Reads a whole file, or returns <see langword="null"/> when nothing is at the path.</summary>
    /// <param name="path">The file's path.</param>
    /// <param name="maximumLength">The most bytes it may hold.</param>
    /// <returns>The file's bytes, or <see langword="null"/>.</returns>
    /// <exception cref="InvalidDataException">The path leads to something else than a regular file, or to a longer one.</exception>
    public static byte[]? Read(string path, long maximumLength = int.MaxValue)
    {
        if (!SystemRegularFile.Exists(path))
        {
            return Path.Exists(path) ? throw new InvalidDataException($"'{path}' is not a regular file.") : null;
        }

        return new FileInfo(path).Length <= maximumLength
            ? File.ReadAllBytes(path)
            : throw new InvalidDataException($"'{path}' is longer than {maximumLength} bytes.");
    }

    /// <summary>Reads a small text file, or returns <see langword="null"/> when nothing is at the path.</summary>
    /// <param name="path">The file's path.</param>
    /// <returns>The file's text, or <see langword="null"/>.</returns>
    /// <exception cref="InvalidDataException">As for <see cref="Read"/>, with <see cref="SmallFileLimit"/>.</exception>
    public static string? ReadSmallText(string path) => Read(path, SmallFileLimit) is byte[] content ? Encoding.UTF8.GetString(content) : null;
}
