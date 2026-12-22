using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using Snip.SideEffects;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>Database files on the real disk.</summary>
public sealed class DiskSqliteFileStore : ISqliteFileStore
{
    private static readonly Action<string, string> CopyAccessHere = SelectForThisPlatform();

    /// <inheritdoc/>
    public string ResolvePath(string path)
    {
        FileInfo file = new(path);
        return file.LinkTarget is null ? file.FullName : file.ResolveLinkTarget(returnFinalTarget: true)!.FullName;
    }

    /// <inheritdoc/>
    public Stream? OpenRead(string path) => OpenExisting(path, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <inheritdoc/>
    public Stream? OpenToReplace(string path) => OpenExisting(path, FileAccess.ReadWrite, FileShare.Read);

    /// <inheritdoc/>
    public Stream CreateNew(string path) =>
        SideEffectGate.ForThisProcess.OpenFile(path, new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.ReadWrite, Share = FileShare.None, BufferSize = 1 << 16 });

    /// <inheritdoc/>
    public void CopyAccess(string source, string target)
    {
        SideEffectGate.ForThisProcess.ThrowIfFileChangeRefused(target);
        CopyAccessHere(source, target);
    }

    /// <inheritdoc/>
    public void FlushToDisk(Stream file) => ((FileStream)file).Flush(flushToDisk: true);

    /// <inheritdoc/>
    public void Move(string source, string target, bool replaceExisting) =>
        SideEffectGate.ForThisProcess.MoveFile(source, target, replaceExisting);

    /// <inheritdoc/>
    public void Delete(string path) => SideEffectGate.ForThisProcess.DeleteFile(path);

    // Unbuffered, so that reading a part again shows what is in the file by then.
    private static FileStream? OpenExisting(string path, FileAccess access, FileShare share)
    {
        try
        {
            return SideEffectGate.ForThisProcess.OpenFile(path, new FileStreamOptions { Mode = FileMode.Open, Access = access, Share = share, BufferSize = 0 });
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

    // The bytes of the descriptor are set, not its rules, so that inherited entries stay marked as inherited.
    [SupportedOSPlatform("windows")]
    private static void CopyWindowsAccessList(string source, string target)
    {
        FileSecurity access = new();
        access.SetSecurityDescriptorBinaryForm(
            new FileInfo(source).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm(),
            AccessControlSections.Access);
        new FileInfo(target).SetAccessControl(access);
    }

    [ExcludeFromCodeCoverage(Justification = "Runs on Linux and macOS, where a test covers it; coverage is measured on Windows only.")]
    [UnsupportedOSPlatform("windows")]
    private static void CopyUnixMode(string source, string target) => File.SetUnixFileMode(target, File.GetUnixFileMode(source));

    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static Action<string, string> SelectForThisPlatform() =>
        OperatingSystem.IsWindows() ? CopyWindowsAccessList : CopyUnixMode;
}
