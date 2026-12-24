using System.Diagnostics.CodeAnalysis;

namespace Snip.Miller;

/// <summary>A replacement on the real disk. <see cref="MillerDiskFiles.CreateReplacement"/> makes one, after it has asked <c>SideEffectGate</c>.</summary>
/// <param name="temporaryPath">The new file, which this run made.</param>
/// <param name="originalPath">The file it replaces.</param>
/// <param name="content">The new file, open and unbuffered.</param>
/// <param name="mode">The original's permissions, which mean nothing on Windows.</param>
/// <param name="reason">Words a failure as Go gives the operating system's reason.</param>
internal sealed class MillerDiskReplacementFile(string temporaryPath, string originalPath, FileStream content, UnixFileMode mode, Func<Exception, string> reason) : IMillerReplacementFile
{
    private bool isMoved;

    /// <inheritdoc/>
    public Stream Content => content;

    /// <inheritdoc/>
    public void ReplaceOriginal()
    {
        // On the disk before the original's name points to it, so that a power cut cannot leave an empty file under that name.
        content.Flush(flushToDisk: true);
        SetUnixMode(content, mode);
        content.Dispose();
        try
        {
            File.Move(temporaryPath, originalPath, overwrite: true);
        }
        catch (Exception exception) when (MillerDiskFiles.IsFileFailure(exception))
        {
            throw new IOException($"rename {temporaryPath} {originalPath}: {reason(exception)}", exception);
        }

        this.isMoved = true;
    }

    /// <summary>Closes the new file, and deletes it unless it has replaced the original.</summary>
    /// <exception cref="IOException">It could not be deleted; the message is Go's (<c>remove x: ...</c>).</exception>
    public void Dispose()
    {
        content.Dispose();
        if (this.isMoved)
        {
            return;
        }

        try
        {
            File.Delete(temporaryPath);
        }
        catch (Exception exception) when (MillerDiskFiles.IsFileFailure(exception))
        {
            throw new IOException($"remove {temporaryPath}: {reason(exception)}", exception);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static void SetUnixMode(FileStream file, UnixFileMode mode)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(file.SafeFileHandle, mode);
        }
    }
}
