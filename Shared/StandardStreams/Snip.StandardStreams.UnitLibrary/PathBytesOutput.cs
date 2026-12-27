using Snip.UnixPaths;

namespace Snip.StandardStreams;

/// <summary>
/// Writes text that holds the bytes of a path which are not UTF-8, as <see cref="PathBytes"/> holds them (ADR-0454). A port asks for it
/// at each write of a name; every other write turns such a byte into U+FFFD, the name of another file.
/// </summary>
public static class PathBytesOutput
{
    /// <summary>
    /// Writes the text. Off Windows the process's own standard output and error get the bytes it stands for. A writer of the
    /// caller's own, as the .NET API and the MCP server give a command, takes only text and gets U+FFFD for what is not UTF-8.
    /// </summary>
    /// <param name="writer">The run's standard output or error.</param>
    /// <param name="text">The text. On Windows it is written as it is, because no path there holds bytes.</param>
    public static void Write(TextWriter writer, string text) =>
        Write(writer, text, OperatingSystem.IsWindows(), ProcessStandardStreams.FindStreamOf);

    /// <summary>
    /// Tells whether a writer is over the process's own standard output or error, so that <see cref="Write(TextWriter, string)"/> gives it
    /// the bytes off Windows. A port that must never name another file asks before it writes a name that is not UTF-8.
    /// </summary>
    /// <param name="writer">The run's standard output or error.</param>
    /// <returns><see langword="false"/> for a writer of the caller's own, which takes only text.</returns>
    public static bool TakesBytes(TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        return ProcessStandardStreams.FindStreamOf(writer) is not null;
    }

    /// <summary>Writes the text on the given kind of system.</summary>
    /// <param name="writer">The run's standard output or error.</param>
    /// <param name="text">The text.</param>
    /// <param name="isWindows">Whether the text's half surrogate pairs are those of Windows names rather than bytes.</param>
    /// <param name="findStream">Gives the stream of the process that a writer writes to, or <see langword="null"/>.</param>
    internal static void Write(TextWriter writer, string text, bool isWindows, Func<TextWriter, Stream?> findStream)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(text);

        // A quick look first: nearly no text holds such a byte. Some pairs of surrogates pass it too, and come out right below.
        if (isWindows || !text.AsSpan().ContainsAnyInRange('\uDC80', '\uDCFF'))
        {
            writer.Write(text);
        }
        else if (findStream(writer) is Stream stream)
        {
            writer.Flush();
            stream.Write(PathBytes.Of(text));
        }
        else
        {
            writer.Write(PathBytes.ReplacementTextOf(text));
        }
    }
}
