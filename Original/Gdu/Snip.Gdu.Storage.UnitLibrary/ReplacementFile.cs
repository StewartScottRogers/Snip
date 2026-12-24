using System.Diagnostics.CodeAnalysis;
using Snip.Gdu.Scanner;
using Snip.SideEffects;

namespace Snip.Gdu.Storage;

/// <summary>
/// A new file that is written beside another and renamed over it once it is whole, so a run that is killed or a disk that is full
/// leaves the other as it was (ADR-0366). Disposing it removes it, unless it was renamed.
/// </summary>
public sealed class ReplacementFile : IDisposable
{
    private bool _isMoved;

    private ReplacementFile(string path, FileStream content)
    {
        Path = path;
        Content = content;
    }

    /// <summary>Gets its own path, as given.</summary>
    public string Path { get; }

    /// <summary>Gets the stream its content is written to.</summary>
    public FileStream Content { get; }

    /// <summary>Creates the file. What is at the path already, also a link that leads nowhere, is never opened or replaced.</summary>
    /// <param name="path">The new file's own path.</param>
    /// <param name="isForOwnerAlone">Whether only its owner may read it, where a file has such permissions, until <see cref="CopyPermissionsFrom"/>.</param>
    /// <returns>The empty file.</returns>
    /// <exception cref="SideEffectRefusedException">File writes are refused here.</exception>
    /// <exception cref="IOException">Something is at the path, or no file can be created there.</exception>
    /// <exception cref="UnauthorizedAccessException">The directory is closed to this user.</exception>
    public static ReplacementFile Create(string path, bool isForOwnerAlone)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        FileStreamOptions options = new() { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (isForOwnerAlone)
        {
            KeepToTheOwner(options);
        }

        return new ReplacementFile(path, new FileStream(path, options));
    }

    /// <summary>Gives it the read, write and execute permissions of the file at a path; does nothing on Windows, or when no file is there.</summary>
    /// <param name="path">The other file's path.</param>
    [ExcludeFromCodeCoverage(Justification = "Windows has no such permissions, so no one system runs both ways.")]
    public void CopyPermissionsFrom(string path)
    {
        const UnixFileMode Permissions = (UnixFileMode)0b111_111_111;
        if (!OperatingSystem.IsWindows() && File.Exists(path))
        {
            File.SetUnixFileMode(Content.SafeFileHandle, File.GetUnixFileMode(path) & Permissions);
        }
    }

    /// <summary>Ends the writing. What the disk refuses only once it has to store the content is raised here.</summary>
    public void FinishContent()
    {
        Content.Flush(flushToDisk: true);
        Content.Dispose();
    }

    /// <summary>Looks at what is at a path, and renames the finished file over it unless that may not be replaced.</summary>
    /// <param name="path">The path it is to have.</param>
    /// <param name="files">Reads what is at the path, without following a link.</param>
    /// <param name="findRefusal">Tells why what was found there may not be replaced, or <see langword="null"/>.</param>
    /// <returns>The refusal, or <see langword="null"/> when the file has the path now.</returns>
    public string? MoveOver(string path, IScanFileSystem files, Func<ScanEntry?, string?> findRefusal)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(findRefusal);

        // Keep the look and the renaming next to each other: what is put at the path between them is lost, unless nothing was there.
        ScanEntry? replaced = files.GetEntry(path);
        if (findRefusal(replaced) is string refusal)
        {
            return refusal;
        }

        File.Move(Path, path, overwrite: replaced is not null);
        _isMoved = true;
        return null;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // The handle first: what is still held in memory after a failed write would be written again, and fail again.
        Content.SafeFileHandle.Dispose();
        Content.Dispose();
        if (!_isMoved)
        {
            RemoveIfPossible();
        }
    }

    private void RemoveIfPossible()
    {
        try
        {
            File.Delete(Path);
        }
        catch (Exception failure) when (ScanDatabase.IsFileFailure(failure))
        {
            // Its directory is gone or closed: the write has failed already, for the same reason.
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Does nothing on Windows, where coverage is measured; the tests check the mode elsewhere.")]
    private static void KeepToTheOwner(FileStreamOptions options)
    {
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }
    }
}
