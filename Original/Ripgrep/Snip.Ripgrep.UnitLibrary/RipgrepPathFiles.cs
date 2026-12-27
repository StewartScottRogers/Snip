using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Unicode;
using Snip.Ignore;
using Snip.ProgramStart;
using Snip.Ripgrep.Options.Flags;
using Snip.UnixPaths;
using Snip.Walk;

namespace Snip.Ripgrep;

/// <summary>
/// What <c>snip search</c> asks the disk about one path. Off Windows a path that holds bytes which are not UTF-8 is asked about by its
/// bytes, because .NET's own functions would answer for the file named with U+FFFD beside it (ADR-0473).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
internal static class RipgrepPathFiles
{
    /// <summary>Gets the disk to walk.</summary>
    public static IWalkFileSystem WalkedDisk { get; } =
        OperatingSystem.IsWindows() ? new DiskWalkFileSystem(listsAsRust: true) : new UnixRipgrepWalkFileSystem(new DiskWalkFileSystem());

    /// <summary>Gets the disk to read ignore files from.</summary>
    public static IIgnoreFileSystem IgnoreFiles { get; } =
        OperatingSystem.IsWindows() ? new DiskIgnoreFileSystem() : new UnixRipgrepIgnoreFileSystem(new DiskIgnoreFileSystem());

    /// <summary>Gets the system to look for the programs of <c>--pre</c>, <c>-z</c> and <c>--hostname-bin</c> on.</summary>
    public static ProgramFileSystem Programs { get; } = OperatingSystem.IsWindows()
        ? ProgramFileSystem.OfThisProcess
        : ProgramFileSystem.OfThisProcess with { CurrentDirectory = PathFiles.WorkingDirectory, Look = LookForProgram };

    /// <summary>Tells whether a path leads to a directory.</summary>
    /// <param name="path">The path.</param>
    public static bool IsDirectory(string path) =>
        IsReadByBytes(path) ? UnixRipgrepPathStatus.OfTarget(path)?.IsDirectory == true : Directory.Exists(path);

    /// <summary>Tells whether a path leads to something that is not a directory.</summary>
    /// <param name="path">The path.</param>
    public static bool IsFile(string path) =>
        IsReadByBytes(path) ? UnixRipgrepPathStatus.OfTarget(path) is { IsDirectory: false } : File.Exists(path);

    /// <summary>Opens a file to read from its start, whoever else has it open.</summary>
    /// <param name="fullPath">The file.</param>
    public static FileStream Open(string fullPath) =>
        IsReadByBytes(fullPath)
            ? UnixFiles.OpenFile(fullPath)
            : new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, bufferSize: 0, FileOptions.SequentialScan);

    /// <summary>Reads a whole file as text, as <see cref="File.ReadAllText(string)"/> does.</summary>
    /// <param name="fullPath">The file.</param>
    public static string ReadText(string fullPath) =>
        IsReadByBytes(fullPath) ? TextOf(PathFiles.ReadAllBytes(fullPath)) : File.ReadAllText(fullPath);

    /// <summary>
    /// Reads a file that names paths. Off Windows one that is not all UTF-8 is read as <see cref="PathBytes"/> reads it, so each path
    /// keeps its own bytes.
    /// </summary>
    /// <param name="fullPath">The file.</param>
    public static string ReadPathText(string fullPath) =>
        OperatingSystem.IsWindows() ? File.ReadAllText(fullPath) : PathTextOf(PathFiles.ReadAllBytes(fullPath), isWindows: false);

    /// <summary>The text of bytes that name paths.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="isWindows">Whether the paths are Windows', which are text.</param>
    public static string PathTextOf(byte[] bytes, bool isWindows) => isWindows || Utf8.IsValid(bytes) ? TextOf(bytes) : PathBytes.TextOf(bytes);

    /// <summary>Gives the length of the path a link holds, or 0 when no link is there.</summary>
    /// <param name="path">The full path.</param>
    public static long LinkTextLength(string path)
    {
        string? target = IsReadByBytes(path) ? UnixFiles.ReadLinkText(path) : new FileInfo(path).LinkTarget;
        return target is null ? 0 : PathBytes.Of(target).Length;
    }

    /// <summary>Gives the time of a file that a sort goes by, in UTC.</summary>
    /// <param name="path">The full path.</param>
    /// <param name="key">Which time.</param>
    /// <returns>The time, or <see langword="null"/> when no file is there.</returns>
    public static DateTime? TimeOf(string path, RipgrepSortKey key)
    {
        if (!IsFile(path))
        {
            return null;
        }

        if (!IsReadByBytes(path))
        {
            return key switch
            {
                RipgrepSortKey.Modified => File.GetLastWriteTimeUtc(path),
                RipgrepSortKey.Accessed => File.GetLastAccessTimeUtc(path),
                _ => File.GetCreationTimeUtc(path),
            };
        }

        return UnixRipgrepPathStatus.OfTarget(path) is UnixRipgrepPathStatus status
            ? key switch
            {
                RipgrepSortKey.Modified => status.LastWriteTime,
                RipgrepSortKey.Accessed => status.AccessTime,
                _ => status.BirthTime,
            }
            : null;
    }

    private static bool IsReadByBytes(string path) => !OperatingSystem.IsWindows() && PathBytes.HasByteOutsideUtf8(path);

    // A byte order mark chooses the encoding and is no part of the text.
    private static string TextOf(byte[] bytes)
    {
        using StreamReader reader = new(new MemoryStream(bytes), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    private static ProgramFileKind LookForProgram(string path)
    {
        if (!IsReadByBytes(path))
        {
            return ProgramFileSystem.OfThisProcess.Look(path);
        }

        return UnixRipgrepPathStatus.OfTarget(path) is not UnixRipgrepPathStatus status ? ProgramFileKind.Missing
            : status.IsDirectory ? ProgramFileKind.Directory
            : status.IsExecutable ? ProgramFileKind.Executable
            : ProgramFileKind.NotExecutable;
    }
}
