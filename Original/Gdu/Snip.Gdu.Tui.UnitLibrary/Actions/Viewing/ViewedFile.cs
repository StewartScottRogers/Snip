using Snip.Gdu.Tui.Actions.Viewing.Compressed;

namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>
/// A file read a part at a time, as gdu's viewer reads it, on whatever thread asks. It opens at the first part. Disposing
/// it stops a read that is running, waits for it to stop, and closes the file.
/// </summary>
/// <param name="files">The disk.</param>
/// <param name="path">The file.</param>
internal sealed class ViewedFile(IViewedFiles files, string path) : IDisposable
{
    /// <summary>The most lines of one part: gdu asks for 500 and reads one more.</summary>
    public const int LinesInPart = 501;

    private readonly Lock gate = new();
    private volatile bool isLeft;
    private Stream? source;
    private ViewedLineReader? lines;

    /// <summary>Reads the next part.</summary>
    /// <returns>The part, empty once the file has been disposed.</returns>
    public ViewedPart ReadPart()
    {
        lock (gate)
        {
            try
            {
                return isLeft ? ViewedPart.Empty : ReadNow();
            }
            catch (OperationCanceledException)
            {
                return ViewedPart.Empty;
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        isLeft = true;
        lock (gate)
        {
            source?.Dispose();
        }
    }

    private ViewedPart ReadNow() => lines is null ? OpenAndRead() : ReadLines(lines);

    private ViewedPart OpenAndRead()
    {
        ViewedFileOpening opening = files.Open(path);
        if (opening.Content is null)
        {
            return ViewedPart.Empty with
            {
                IsNotRegular = opening.Failure is null,
                OpeningFailure = opening.Failure is null ? null : $"Error opening file: {opening.Failure}",
            };
        }

        source = new InterruptibleStream(opening.Content, () => isLeft, failure => $"read {path}: {files.ReasonOf(failure)}");
        try
        {
            lines = new ViewedLineReader(ViewedText.Of(source));
        }
        catch (ViewedFileException failure)
        {
            source.Dispose();
            return ViewedPart.Empty with { OpeningFailure = Describe(failure) };
        }

        return ReadLines(lines);
    }

    private static ViewedPart ReadLines(ViewedLineReader reader)
    {
        List<string> read = [];
        while (read.Count < LinesInPart && reader.TryRead(out string? line))
        {
            read.Add(line);
        }

        return new ViewedPart(read)
        {
            IsLast = read.Count < LinesInPart,
            ReadFailure = reader.Failure is null || read.Count == LinesInPart ? null : Describe(reader.Failure),
        };
    }

    private static string Describe(ViewedFileException failure) => $"Error reading file: {failure.Message}";
}
