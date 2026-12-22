using System.Diagnostics.CodeAnalysis;
using Snip.SideEffects;

namespace Snip.Fzf.Finder.History;

/// <summary>The real disk, opened with the sharing Go uses, so another program that has the file open is no obstacle.</summary>
[ExcludeFromCodeCoverage(Justification = "The real disk edge: creating a file with a mode exists only off Windows, so no single platform's tests reach every branch. FzfHistoryErrorsTests cover the wording.")]
internal sealed class DiskHistoryFiles : IFzfHistoryFiles
{
    /// <inheritdoc/>
    public byte[]? Read(string path)
    {
        if (path.Length == 0)
        {
            return null;
        }

        if (Directory.Exists(path))
        {
            throw FzfHistoryErrors.ForDirectory(path, OperatingSystem.IsWindows());
        }

        try
        {
            using FileStream file = SideEffectGate.ForThisProcess.OpenFile(
                path,
                new FileStreamOptions { Mode = FileMode.Open, Access = FileAccess.Read, Share = FileShare.ReadWrite | FileShare.Delete });
            using MemoryStream contents = new();
            file.CopyTo(contents);
            return contents.ToArray();
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            throw FzfHistoryErrors.ForOpening(path, error, OperatingSystem.IsWindows());
        }
    }

    /// <inheritdoc/>
    public void Write(string path, byte[] contents)
    {
        if (path.Length == 0)
        {
            throw FzfHistoryErrors.ForOpening(path, new FileNotFoundException(), OperatingSystem.IsWindows());
        }

        FileStreamOptions options = new() { Mode = FileMode.Create, Access = FileAccess.Write, Share = FileShare.ReadWrite | FileShare.Delete };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        try
        {
            using FileStream file = SideEffectGate.ForThisProcess.OpenFile(path, options);
            file.Write(contents);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            throw FzfHistoryErrors.ForOpening(path, error, OperatingSystem.IsWindows());
        }
    }
}
