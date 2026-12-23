using System.Runtime.InteropServices;
using Snip.Gdu.Tui.Actions.Deletion;

namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>
/// Files on Windows. Paths are given to the system in their <c>\\?\</c> form, so that a name such as <c>notes.</c> or
/// <c>NUL</c> is that entry of its directory and not another file or a device.
/// </summary>
internal sealed class WindowsViewedFiles : IViewedFiles
{
    /// <inheritdoc/>
    public ViewedFileOpening Open(string path)
    {
        if (path.Contains('\0'))
        {
            return new ViewedFileOpening(null, $"Stat {path}: invalid argument");
        }

        string verbatim = WindowsDeletionFiles.Verbatim(Path.IsPathFullyQualified(path) ? path : Qualify(path));
        string operation = "GetFileAttributesEx";
        try
        {
            FileAttributes attributes = File.GetAttributes(verbatim);
            if (attributes.HasFlag(FileAttributes.Directory))
            {
                return ViewedFileOpening.NotRegular;
            }

            operation = "open";
            return new ViewedFileOpening(new FileStream(verbatim, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, bufferSize: 0), null);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return new ViewedFileOpening(null, $"{operation} {path}: {ReasonOf(failure)}");
        }
    }

    /// <inheritdoc/>
    public string ReasonOf(Exception failure)
    {
        ArgumentNullException.ThrowIfNull(failure);

        // The low half of the HRESULT is the system's error code.
        return Marshal.GetPInvokeErrorMessage(failure.HResult & 0xFFFF);
    }

    // The path of a tree read from a report may have no drive. Path.GetFullPath would make a device of one that ends in NUL.
    private static string Qualify(string path) => path.StartsWith('\\')
        ? Path.Join(Path.GetPathRoot(Environment.CurrentDirectory), path[1..])
        : Path.Join(Environment.CurrentDirectory, path);
}
