using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using Snip.Csvkit.Arguments.Input;
using Snip.SideEffects;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>
/// Database files on the real disk. Every change asks <see cref="SideEffectGate"/> first (ADR-0213), behind the
/// <see cref="ReadOnlySqliteFileStore"/> that the MCP server uses.
/// </summary>
public sealed class DiskSqliteFileStore : ISqliteFileStore
{
    private static readonly Action<string, string> CopyAccessHere = SelectForThisPlatform();
    private static readonly Func<string, string> FollowLinksHere = SelectLinkFollowingForThisPlatform();

    /// <inheritdoc/>
    public string ResolvePath(string path) => FollowLinksHere(Path.GetFullPath(path));

    /// <inheritdoc/>
    public Stream? OpenRead(string path) => OpenExisting(path, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <inheritdoc/>
    public Stream? OpenToReplace(string path) => OpenExisting(path, FileAccess.ReadWrite, FileShare.Read);

    /// <inheritdoc/>
    public Stream CreateNew(string path)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        return new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 1 << 16);
    }

    /// <inheritdoc/>
    public void CopyAccess(string source, string target)
    {
        SideEffectGate.ThrowIfFileWriteRefused(target);
        CopyAccessHere(source, target);
    }

    /// <inheritdoc/>
    public void FlushToDisk(Stream file) => ((FileStream)file).Flush(flushToDisk: true);

    /// <inheritdoc/>
    public void Move(string source, string target, bool replaceExisting)
    {
        SideEffectGate.ThrowIfFileWriteRefused(target);
        File.Move(source, target, replaceExisting);
    }

    /// <inheritdoc/>
    public void Delete(string path)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        File.Delete(path);
    }

    private static FileStream? OpenExisting(string path, FileAccess access, FileShare share)
    {
        // Before it is opened, since opening it would wait for a program to write to it.
        UnixNamedPipe.RequireNone(path);
        try
        {
            // Unbuffered, so that reading a part again shows what is in the file by then.
            return RequireSeekable(new FileStream(path, FileMode.Open, access, share, bufferSize: 0));
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

    private static FileStream RequireSeekable(FileStream file)
    {
        if (file.CanSeek)
        {
            return file;
        }

        file.Dispose();
        throw new IOException($"{file.Name} is a pipe or a device, not a file");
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

    [SupportedOSPlatform("windows")]
    private static string FollowLinksOnWindows(string fullPath)
    {
        FileInfo file = new(fullPath);
        return file.LinkTarget is null ? file.FullName : file.ResolveLinkTarget(returnFinalTarget: true)!.FullName;
    }

    // .NET reads a link's .. from the text in front of the link, so behind a link to a directory it would name another file.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static Func<string, string> SelectLinkFollowingForThisPlatform() =>
        OperatingSystem.IsWindows() ? FollowLinksOnWindows : SystemPathFollowing.OnDisk.WithoutFinalLinks;

    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static Action<string, string> SelectForThisPlatform() =>
        OperatingSystem.IsWindows() ? CopyWindowsAccessList : CopyUnixMode;
}
