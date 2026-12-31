using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.Walk;

namespace Snip.Diff;

/// <summary><see cref="IDiffFileSystem"/> on the real disk. A pipe is opened too, as a shell's <c>&lt;(command)</c> gives one.</summary>
internal sealed class DiskDiffFileSystem : IDiffFileSystem
{
    // ENOENT, which is also Windows' ERROR_FILE_NOT_FOUND; ERROR_PATH_NOT_FOUND; EACCES and ERROR_ACCESS_DENIED.
    private const int NotFound = 2;
    private const int PathNotFound = 3;
    private const int WindowsAccessDenied = 5;
    private const int UnixAccessDenied = 13;

    private static readonly EnumerationOptions EveryEntry = new() { AttributesToSkip = 0, IgnoreInaccessible = false };

    private readonly DiskWalkFileSystem disk = new();

    /// <inheritdoc/>
    public string? LinkTarget(string path)
    {
        if (Path.EndsInDirectorySeparator(path))
        {
            return null;
        }

        try
        {
            return new FileInfo(path).LinkTarget is { } target ? AsWritten(target, path) : null;
        }
        catch (Exception exception) when (DiffSession.ReasonFor(exception) is not null)
        {
            // Looking at the path then says why.
            return null;
        }
    }

    /// <summary>
    /// A link's target as the pinned Windows build, an MSYS program, writes it (ADR-0597): <c>/</c> between names, and a full
    /// path under <c>/cygdrive</c>, on the link's own drive where the target names none.
    /// </summary>
    /// <param name="target">The target Windows holds.</param>
    /// <param name="linkFullPath">The link's full path.</param>
    /// <returns>The words diff writes.</returns>
    internal static string AsMsysWrites(string target, string linkFullPath)
    {
        string slashed = target.Replace('\\', '/');
        if (slashed.Length > 1 && slashed[1] == ':')
        {
            return $"/cygdrive/{char.ToLowerInvariant(slashed[0])}{slashed[2..]}";
        }

        bool rooted = slashed.StartsWith('/') && !slashed.StartsWith("//", StringComparison.Ordinal);
        return rooted ? $"/cygdrive/{char.ToLowerInvariant(linkFullPath[0])}{slashed}" : slashed;
    }

    /// <inheritdoc/>
    public bool IsDirectory(string path) => Directory.Exists(path);

    /// <inheritdoc/>
    public bool Exists(string path) => Path.Exists(path);

    /// <inheritdoc/>
    public DiffEntry Look(string path)
    {
        FollowedFile followed;
        try
        {
            followed = disk.Follow(path);
        }
        catch (IOException refusal)
        {
            throw Clearer(refusal);
        }

        DiffEntryKind kind = KindOf(path, followed.Attributes);
        return new DiffEntry(kind, followed.Identity, kind == DiffEntryKind.File ? LengthOf(path) : 0);
    }

    /// <inheritdoc/>
    public IEnumerable<string> List(string path) =>
        Directory.EnumerateFileSystemEntries(path, "*", EveryEntry).Select(entry => Path.GetFileName(entry));

    /// <inheritdoc/>
    public (Stream Content, DateTime ModifiedUtc) Open(string path)
    {
        FileStream content = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return (content, File.GetLastWriteTimeUtc(content.SafeFileHandle));
    }

    /// <summary>Gives the system's refusal the exception that says which it was.</summary>
    /// <param name="refusal">What was thrown, with the system's error number in its <see cref="Exception.HResult"/>.</param>
    /// <returns>A more exact exception, or the one given.</returns>
    internal static Exception Clearer(IOException refusal) => (refusal.HResult & 0xFFFF) switch
    {
        NotFound or PathNotFound => new FileNotFoundException(refusal.Message, refusal),
        WindowsAccessDenied or UnixAccessDenied => new UnauthorizedAccessException(refusal.Message, refusal),
        _ => refusal,
    };

    private static long LengthOf(string path)
    {
        FileInfo file = new(path);
        return (file.ResolveLinkTarget(returnFinalTarget: true) as FileInfo ?? file).Length;
    }

    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static string AsWritten(string target, string path) =>
        OperatingSystem.IsWindows() ? AsMsysWrites(target, Path.GetFullPath(path)) : target;

    // Not measured: coverage is measured on Windows only, where the other platforms' arm cannot run.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static DiffEntryKind KindOf(string path, FileAttributes attributes)
    {
        if (OperatingSystem.IsWindows())
        {
            return attributes.HasFlag(FileAttributes.Directory) ? DiffEntryKind.Directory : DiffEntryKind.File;
        }

        return Stat(path, out FileStatus status) == 0 ? DiffEntry.KindOfMode(status.Mode) : throw new FileNotFoundException(path);
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_Stat")]
    private static extern int Stat([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out FileStatus status);

    /// <summary>The field used here of the runtime's <c>FileStatus</c>, with room to spare after it (ADR-0014).</summary>
    [StructLayout(LayoutKind.Explicit, Size = 512)]
    private struct FileStatus
    {
        [FieldOffset(4)]
        public int Mode;
    }
}
