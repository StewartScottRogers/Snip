using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.Ignore;
using Snip.ProgramStart;
using Snip.UnixPaths;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// What <c>snip find</c> asks the disk about one path. Off Windows a path that holds bytes which are not UTF-8 is asked about by its bytes,
/// because .NET's own functions would answer for the file named with U+FFFD beside it (ADR-0454).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
internal static class FdPathFiles
{
    // The longest path the system resolves; realpath writes no more.
    private const int LongestUnixPath = 4096;

    // What File.GetLastWriteTimeUtc gives for a path that leads to nothing.
    private static readonly DateTime TimeOfNoFile = DateTime.FromFileTimeUtc(0);

    /// <summary>Gets the disk to walk.</summary>
    public static IWalkFileSystem WalkedDisk { get; } =
        OperatingSystem.IsWindows() ? new DiskWalkFileSystem(listsAsRust: true) : new UnixFdWalkFileSystem(new DiskWalkFileSystem(listsAsRust: true));

    /// <summary>Gets the disk to read ignore files from.</summary>
    public static IIgnoreFileSystem IgnoreFiles { get; } =
        OperatingSystem.IsWindows() ? new DiskIgnoreFileSystem() : new UnixFdIgnoreFileSystem(new DiskIgnoreFileSystem());

    /// <summary>Gets the system to look for the programs of <c>-x</c> and <c>-X</c> on.</summary>
    public static ProgramFileSystem Programs { get; } = OperatingSystem.IsWindows()
        ? ProgramFileSystem.OfThisProcess
        : ProgramFileSystem.OfThisProcess with { CurrentDirectory = PathFiles.WorkingDirectory, Look = LookForProgram };

    /// <summary>Tells whether a path leads to a directory.</summary>
    /// <param name="path">The path.</param>
    public static bool IsDirectory(string path) =>
        IsReadByBytes(path) ? UnixFdPathStatus.OfTarget(path)?.Kind == Output.FdFileKind.Directory : Directory.Exists(path);

    /// <summary>
    /// Tells whether a search path leads to a directory once every link is followed, as fd asks it (ADR-0479). On Windows
    /// <see cref="Directory.Exists(string?)"/> says yes for a link to a folder that is not there; off Windows it drops <c>..</c> from the
    /// text first, so <c>a-file/..</c> would pass.
    /// </summary>
    /// <param name="path">The full path.</param>
    public static bool IsSearchDirectory(string path) => OperatingSystem.IsWindows()
        ? Directory.Exists(path) && ((File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0 || LeadsToDirectory(path))
        : UnixFdPathStatus.OfTarget(path)?.Kind == Output.FdFileKind.Directory;

    /// <summary>Tells whether the user may go into a directory, without which fd cannot make it its working directory.</summary>
    /// <param name="path">The full path of a directory.</param>
    public static bool MaySearch(string path) => OperatingSystem.IsWindows() || new UnixFdEntryTypeReader().IsExecutable(path, mayLeadToDirectory: true);

    /// <summary>
    /// Gives the root <c>snip find -a</c> walks for a search path that is a directory. Off Windows it is the real path, every link
    /// followed; on Windows the path as Windows reads it, links kept (measured, ADR-0479).
    /// </summary>
    /// <param name="workingDirectory">The full path relative search paths start from.</param>
    /// <param name="path">The search path as given.</param>
    public static string AbsoluteSearchRoot(string workingDirectory, string path) => OperatingSystem.IsWindows()
        ? FdSearchRoots.AbsoluteRoot(workingDirectory, path, isWindows: true)
        : RealUnixPath(Path.Combine(workingDirectory, path)) ?? FdSearchRoots.AbsoluteRoot(workingDirectory, path, isWindows: false);

    /// <summary>Tells whether a link or other reparse point on Windows ends at a directory: a loop of links ends nowhere.</summary>
    private static bool LeadsToDirectory(string path)
    {
        try
        {
            return new DirectoryInfo(path).ResolveLinkTarget(returnFinalTarget: true) is not FileSystemInfo target || Directory.Exists(target.FullName);
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <summary>
    /// Tells whether a full path leads to a file, a directory or anything else once every link is followed. .NET's own functions
    /// say yes for a link to nothing.
    /// </summary>
    /// <param name="path">The path.</param>
    public static bool LeadsSomewhere(string path) =>
        OperatingSystem.IsWindows() ? Path.Exists(path) && CanBeFollowed(path) : UnixFdPathStatus.OfTarget(path) is not null;

    private static bool CanBeFollowed(string path)
    {
        try
        {
            _ = new DiskWalkFileSystem().Follow(Path.GetFullPath(path));
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Tells whether a link is at a full path.</summary>
    /// <param name="path">The path.</param>
    public static bool IsLink(string path) =>
        IsReadByBytes(path) ? UnixFiles.ReadLinkText(path) is not null : new FileInfo(path).LinkTarget is not null;

    /// <summary>What a link leads to once every link is followed, whose own name may be any bytes, or the path itself when it is no link or cannot be followed.</summary>
    /// <param name="path">The link's full path.</param>
    /// <returns>A full path.</returns>
    /// <exception cref="IOException">The link cannot be followed.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may not follow it.</exception>
    public static string FinalTarget(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            return File.ResolveLinkTarget(ListedPath.OfPlainPath(path), returnFinalTarget: true)?.FullName ?? path;
        }

        return UnixFiles.ReadLinkText(path) is null ? path : RealUnixPath(path) ?? path;
    }

    /// <summary>Gives the length of a file, or of the path a link holds.</summary>
    /// <param name="path">The entry's full path.</param>
    /// <exception cref="IOException">It cannot be read.</exception>
    public static long LengthOfEntry(string path) =>
        IsReadByBytes(path) ? UnixFdPathStatus.OfEntryOrThrow(path).Length : new FileInfo(ListedPath.OfEntry(path)).Length;

    /// <summary>Gives when an entry was last modified, in UTC, or 1601 when nothing is there, as .NET does.</summary>
    /// <param name="path">The entry's path, as <see cref="ListedPath.OfEntry(string)"/> writes it.</param>
    public static DateTime LastWriteTimeOfEntry(string path) =>
        IsReadByBytes(path) ? UnixFdPathStatus.OfEntry(path)?.LastWriteTime ?? TimeOfNoFile : File.GetLastWriteTimeUtc(path);

    /// <summary>Tells whether a directory holds nothing.</summary>
    /// <param name="path">The directory's full path.</param>
    /// <exception cref="IOException">It cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may not read it.</exception>
    public static bool IsEmptyDirectory(string path) => PathFiles.IsEmptyDirectory(ListedPath.OfFolder(path));

    /// <summary>Gives the one path without links that a path of Linux or macOS leads to.</summary>
    /// <param name="path">The path, as <see cref="PathBytes"/> reads it.</param>
    /// <returns>The real path, read by <see cref="PathBytes"/>, or <see langword="null"/> when the system gives none.</returns>
    internal static string? RealUnixPath(string path)
    {
        byte[] real = new byte[LongestUnixPath];
        return ResolvePath(PathBytes.NullTerminated(path), real) == 0 ? null : PathBytes.TextOf(real.AsSpan(0, Array.IndexOf(real, (byte)0)));
    }

    private static ProgramFileKind LookForProgram(string path)
    {
        const int AnyExecute = 0x49;
        if (!IsReadByBytes(path))
        {
            return ProgramFileSystem.OfThisProcess.Look(path);
        }

        return UnixFdPathStatus.OfTarget(path) is not UnixFdPathStatus status ? ProgramFileKind.Missing
            : status.Kind == Output.FdFileKind.Directory ? ProgramFileKind.Directory
            : (status.Mode & AnyExecute) != 0 ? ProgramFileKind.Executable
            : ProgramFileKind.NotExecutable;
    }

    private static bool IsReadByBytes(string path) => !OperatingSystem.IsWindows() && PathBytes.HasByteOutsideUtf8(path);

    [DllImport("libc", EntryPoint = "realpath")]
    private static extern nint ResolvePath(byte[] path, [Out] byte[] resolved);
}
