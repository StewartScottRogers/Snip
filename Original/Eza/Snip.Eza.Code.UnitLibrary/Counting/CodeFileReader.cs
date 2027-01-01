using System.Text;
using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;
using Snip.UnixPaths;

namespace Snip.Eza.Code.Counting;

/// <summary>
/// Counts files by path, each once. Measured on eza 0.23.5: only a regular file is counted, so a symbolic link never is,
/// even named on the command line; a file that is not UTF-8 or cannot be read is left out without a word.
/// </summary>
/// <param name="metadata">Tells a regular file from anything else.</param>
/// <param name="cancellation">Looked at before each file is read and at each of its lines.</param>
internal sealed class CodeFileReader(IEntryMetadataReader metadata, CancellationToken cancellation = default)
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private readonly Dictionary<string, CodeLineCounts?> countsByPath = new(StringComparer.Ordinal);

    /// <summary>Counts a file.</summary>
    /// <param name="path">The file's path.</param>
    /// <returns>Its language and lines, or <see langword="null"/> when eza does not count it.</returns>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public CountedFile? Count(string path)
    {
        string fullPath = PathFiles.FullPath(path);
        if (CodeLanguages.OfPath(path) is not { } language)
        {
            return null;
        }

        if (!countsByPath.TryGetValue(fullPath, out CodeLineCounts? counts))
        {
            counts = Read(fullPath, language);
            countsByPath[fullPath] = counts;
        }

        return counts is { } lines ? new CountedFile(language.Name, lines) : null;
    }

    private CodeLineCounts? Read(string path, CodeLanguage language)
    {
        cancellation.ThrowIfCancellationRequested();
        try
        {
            return metadata.Read(path).Kind == EntryKind.File
                ? CodeLineCounter.Count(StrictUtf8.GetString(PathFiles.ReadAllBytes(path)), language.Comments, cancellation)
                : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            return null;
        }
    }
}
