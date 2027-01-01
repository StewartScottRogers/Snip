using Snip.Gdu.Tui.Processes;
using Snip.SideEffects;

namespace Snip.Gdu.Tui.Actions.Export;

/// <summary>
/// Writes the export to disk, into the file itself as Go's <c>os.Create</c> does: a link is followed, and an existing file keeps
/// its permissions. Unlike gdu, it does not empty the file first: what needs more room is written first and cut off again when
/// there is none, so that a full disk leaves an existing file as it was (ADR-0366, ADR-0548).
/// </summary>
/// <param name="isWindows">Whether error texts are worded as on Windows.</param>
internal sealed class ExportFiles(bool isWindows) : IExportFiles
{
    /// <summary>Writes bytes to the open file; a test lets it fail.</summary>
    internal Action<FileStream, ReadOnlyMemory<byte>> WriteBytes { get; init; } = (file, bytes) => file.Write(bytes.Span);

    /// <inheritdoc/>
    public string? Write(string path, ReadOnlyMemory<byte> export)
    {
        if (SideEffectGate.FindFileWriteRefusal(path) is string refusal)
        {
            return $"Error creating file: {refusal}";
        }

        if (Directory.Exists(path))
        {
            return $"Error creating file: open {path}: is a directory";
        }

        FileStream file;
        try
        {
            file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete, bufferSize: 0);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return $"Error creating file: open {path}: {ReasonFor(failure)}";
        }

        try
        {
            using (file)
            {
                Overwrite(file, export);
            }
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return $"Error writing to file: write {path}: {ReasonFor(failure)}";
        }

        return null;
    }

    // Go's words. A path .NET refuses as an argument is the empty one, which Go asks the system for and does not find.
    private string ReasonFor(Exception failure) => failure switch
    {
        ArgumentException => Worded("The system cannot find the file specified.", "no such file or directory"),
        UnauthorizedAccessException => Worded("Access is denied.", "permission denied"),
        DirectoryNotFoundException => Worded("The system cannot find the path specified.", "no such file or directory"),
        _ => GoSystemError.Text(failure.HResult & 0xFFFF),
    };

    private string Worded(string windows, string elsewhere) => isWindows ? windows : elsewhere;

    // A pipe or a terminal has no length and no position: it is only written to.
    private void Overwrite(FileStream file, ReadOnlyMemory<byte> export)
    {
        if (!file.CanSeek)
        {
            WriteBytes(file, export);
            return;
        }

        int held = (int)Math.Min(file.Length, export.Length);
        if (held < export.Length)
        {
            Append(file, export[held..]);
        }

        file.Position = 0;
        WriteBytes(file, export[..held]);
        if (file.Length > export.Length)
        {
            file.SetLength(export.Length);
        }
    }

    private void Append(FileStream file, ReadOnlyMemory<byte> rest)
    {
        long length = file.Length;
        try
        {
            file.Position = length;
            WriteBytes(file, rest);
            file.Flush(flushToDisk: true);
        }
        catch (IOException) when (file.Length > length)
        {
            file.SetLength(length);
            throw;
        }
    }
}
