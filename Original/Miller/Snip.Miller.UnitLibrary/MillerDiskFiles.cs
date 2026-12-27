using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using Snip.Cancellation;
using Snip.Miller.Dsl.Functions;
using Snip.Miller.Options;
using Snip.Miller.Records;
using Snip.SideEffects;

namespace Snip.Miller;

/// <summary>
/// The real disk, as mlr 6.24.0 reads and writes it: text as <see cref="MillerTextEncoding"/>, with every byte and a byte order mark kept as data, and every
/// failure worded as Go words it, with the operating system's own reason (on Windows <c>The system cannot find the file
/// specified.</c>, elsewhere <c>no such file or directory</c>).
/// </summary>
/// <param name="windows">Whether this is Windows, which picks the wording of the reasons.</param>
/// <param name="nextNumber">Gives the numbers in the names of new temporary files; random ones without it.</param>
/// <param name="calls">Makes opening, reading and writing stop when the run is cancelled, also a pipe that nobody opens at the other end; without it nothing does.</param>
internal sealed class MillerDiskFiles(bool windows, Func<int>? nextNumber = null, CancellableCalls? calls = null) : IMillerFiles
{
    /// <summary>How many names are tried for a temporary file.</summary>
    private const int LargestNameCount = 1000;

    private readonly Func<int> nextNumber = nextNumber ?? (() => RandomNumberGenerator.GetInt32(int.MaxValue));

    private readonly CancellableCalls calls = calls ?? new CancellableCalls(CancellationToken.None);

    private readonly StringComparison pathComparison = windows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>The full path of the file <c>-I</c> is rewriting, or of the last one it rewrote.</summary>
    private string? rewrittenPath;

    /// <summary>Go opens a file so that others may still read, write and delete it: <c>tee</c> may write the file being read.</summary>
    private const FileShare SharedAsGoShares = FileShare.ReadWrite | FileShare.Delete;

    /// <summary>The <c>HResult</c> of Windows' error 123, a name no file can have (<c>a?b</c>).</summary>
    private const int InvalidNameResult = unchecked((int)0x8007007B);

    /// <summary>The <c>HResult</c> of Windows' error 32, a file another program does not share. .NET puts the path in the middle of its message.</summary>
    private const int SharingViolationResult = unchecked((int)0x80070020);

    /// <summary>The <c>HResult</c> of a write to a full disk: <c>ENOSPC</c> outside Windows, error 112 there. .NET adds the path to its message.</summary>
    private const int NoSpaceLeft = 28;

    private const int DiskFullResult = unchecked((int)0x80070070);

    /// <summary>Everything in the folder itself: without these, .NET leaves out what is hidden or a system file.</summary>
    private static readonly EnumerationOptions EveryName = new() { AttributesToSkip = FileAttributes.None, IgnoreInaccessible = false };

    private static readonly char[] Separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    private static readonly Type[] FileFailures = [typeof(IOException), typeof(UnauthorizedAccessException), typeof(ArgumentException)];

    /// <inheritdoc/>
    public MillerFileRead ReadText(string path)
    {
        try
        {
            return MillerFileRead.Success(this.ReadToEnd(path));
        }
        catch (IOException exception)
        {
            return MillerFileRead.Failure(exception.Message);
        }
    }

    /// <inheritdoc/>
    public Stream OpenInput(string path) => this.calls.Own(this.OpenExisting(path));

    /// <inheritdoc/>
    public Stream OpenVerbFile(string path) => new GoReadErrorStream(this.OpenInput(path), path, this.Reason);

    /// <summary>Opens a file as it is, for a command that gets the file itself.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The file, which its caller closes.</returns>
    /// <exception cref="IOException">As for <see cref="OpenInput"/>.</exception>
    public FileStream OpenExisting(string path)
    {
        this.ThrowIfNameIsRefused("open", path);
        if (Directory.Exists(path))
        {
            // Go opens a folder as it does a file, and only reading it fails: one that may not be listed is an open error.
            this.OpenFolder(path, "*").GetEnumerator().Dispose();
            throw new IOException($"read {path}: {(windows ? "Incorrect function." : "is a directory")}");
        }

        try
        {
            return this.calls.Call(() => new FileStream(path, FileMode.Open, FileAccess.Read, SharedAsGoShares));
        }
        catch (Exception exception) when (IsFileFailure(exception))
        {
            throw new IOException($"open {path}: {this.ReasonFor(path, exception)}", exception);
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<string>? NamesInFolder(string path)
    {
        if (NonUtf8Text.IsRefused(windows, path))
        {
            return null;
        }

        try
        {
            return [.. Directory.EnumerateFileSystemEntries(path, "*", EveryName).Select(entry => Path.GetFileName(entry))];
        }
        catch (Exception exception) when (IsFileFailure(exception))
        {
            return null;
        }
    }

    /// <summary>Opens a folder now, whose files are named as they are asked for.</summary>
    private IEnumerable<string> OpenFolder(string path, string pattern)
    {
        try
        {
            return Directory.EnumerateFiles(path, pattern);
        }
        catch (Exception exception) when (IsFileFailure(exception))
        {
            throw new IOException($"open {path}: {this.Reason(exception)}", exception);
        }
    }

    /// <summary>Reads a file as <see cref="MillerTextEncoding"/>, whatever byte order mark it starts with: mlr reads bytes, so the mark stays the first character (ADR-0368).</summary>
    private string ReadToEnd(string path)
    {
        using Stream file = this.OpenInput(path);
        using StreamReader text = new(file, MillerTextEncoding.Instance, detectEncodingFromByteOrderMarks: false);
        try
        {
            return text.ReadToEnd();
        }
        catch (Exception exception) when (IsFileFailure(exception))
        {
            throw new IOException($"read {path}: {this.Reason(exception)}", exception);
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> ReadPrograms(string path)
    {
        this.ThrowIfNameIsRefused("open", path);
        if (Directory.Exists(path))
        {
            return [.. this.OpenFolder(path, "*.mlr").Order(StringComparer.Ordinal).Select(file => this.ReadToEnd($"{path}/{Path.GetFileName(file)}"))];
        }

        this.ThrowIfMissing(path);
        return [this.ReadToEnd(path)];
    }

    /// <inheritdoc/>
    public TextWriter Open(string path, bool append)
    {
        this.ThrowIfNameIsRefused("open", path);
        SideEffectGate.ThrowIfFileWriteRefused(path);
        if (Directory.Exists(path))
        {
            throw new IOException($"open {path}: is a directory");
        }

        if (this.rewrittenPath is not null && this.rewrittenPath.Equals(Path.GetFullPath(path), this.pathComparison))
        {
            throw new IOException($"open {path}: -I is rewriting this file");
        }

        try
        {
            FileStream file = this.calls.Call(() => new FileStream(path, append ? FileMode.Append : FileMode.Create, FileAccess.Write, SharedAsGoShares));
            return new StreamWriter(new GoWriteErrorStream(this.calls.Own(file), path, this.Reason), MillerTextEncoding.Instance);
        }
        catch (Exception exception) when (IsFileFailure(exception))
        {
            throw new IOException($"open {path}: {this.Reason(exception)}", exception);
        }
    }

    /// <inheritdoc/>
    /// <remarks>Folder by folder from the top, as the path is written: Go's <c>MkdirAll</c> makes <c>x/y</c> too for <c>x/y/../z</c>.</remarks>
    public void CreateDirectory(string path)
    {
        this.ThrowIfNameIsRefused("mkdir", path);
        for (int end = NextFolderEnd(path, Path.GetPathRoot(path.AsSpan()).Length); end > 0; end = NextFolderEnd(path, end))
        {
            this.CreateOneDirectory(path[..end]);
        }
    }

    /// <inheritdoc/>
    /// <remarks>Outside Windows, Go does not count a path that goes through a file (<c>ENOTDIR</c>) as one that does not exist.</remarks>
    public void ThrowIfNotFound(string path)
    {
        this.ThrowIfNameIsRefused("stat", path);
        Exception? failure = FailureToFind(path);
        if (this.IsNotExist(path, failure))
        {
            throw new IOException($"{(windows ? "GetFileAttributesEx" : "stat")} {path}: {this.Reason(failure)}", failure);
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The new file is in the original's folder, so that moving it replaces the original in one step. It is made as a new file that only the
    /// user may read, whatever has its name being left alone, and gets the original's permissions when it is complete.
    /// </remarks>
    public IMillerReplacementFile CreateReplacement(string path)
    {
        this.ThrowIfMissing(path);
        using FileStream original = this.OpenExisting(path);
        if (!original.CanSeek)
        {
            throw new IOException($"{path} is a pipe or a device, and is not updateable in place");
        }

        SideEffectGate.ThrowIfFileWriteRefused(path);
        this.rewrittenPath = Path.GetFullPath(path);
        for (int left = LargestNameCount; ; left--)
        {
            string temporaryPath = TemporaryPath(path, this.nextNumber());
            try
            {
                return new MillerDiskReplacementFile(temporaryPath, path, new FileStream(temporaryPath, NewFileForTheUserAlone()), PermissionsOf(original), this.Reason);
            }
            catch (Exception exception) when (IsFileFailure(exception))
            {
                if (left == 1 || !IsTaken(temporaryPath))
                {
                    throw new IOException($"open {temporaryPath}: {this.Reason(exception)}", exception);
                }
            }
        }
    }

    /// <inheritdoc/>
    public MillerFileStatus? ReadStatus(string path)
    {
        if (NonUtf8Text.IsRefused(windows, path))
        {
            return null;
        }

        if (Directory.Exists(path))
        {
            DirectoryInfo directory = new(path);
            return new MillerFileStatus(directory.Name, 0, UnixMode(path, 0b111_111_111), new DateTimeOffset(directory.LastWriteTimeUtc).ToUnixTimeSeconds(), true);
        }

        if (!File.Exists(path))
        {
            return null;
        }

        FileInfo file = new(path);
        return new MillerFileStatus(file.Name, file.Length, UnixMode(path, file.IsReadOnly ? 0b100_100_100 : 0b110_110_110), new DateTimeOffset(file.LastWriteTimeUtc).ToUnixTimeSeconds(), false);
    }

    /// <summary>Refuses a name .NET would reach another file by, before the disk is asked anything about it (<see cref="NonUtf8Text"/>).</summary>
    private void ThrowIfNameIsRefused(string operation, string path)
    {
        if (NonUtf8Text.IsRefused(windows, path))
        {
            throw new IOException($"{operation} {path}: {NonUtf8Text.NameReason}");
        }
    }

    /// <summary>Words a failure as the operating system's reason, as Go's error text gives it.</summary>
    /// <param name="exception">What the file operation threw.</param>
    /// <returns>The reason.</returns>
    internal string Reason(Exception exception) => windows ? WindowsReason(exception) : GoReason(exception);

    /// <summary>Words a failure to find or open a path: outside Windows one that goes through a file is no missing file.</summary>
    private string ReasonFor(string path, Exception exception) =>
        !windows && exception is FileNotFoundException or DirectoryNotFoundException && GoesThroughAFile(path) ? "not a directory" : this.Reason(exception);

    private static bool GoesThroughAFile(string path)
    {
        string? folder = Path.GetDirectoryName(path);
        while (!string.IsNullOrEmpty(folder) && !File.Exists(folder))
        {
            folder = Path.GetDirectoryName(folder);
        }

        return !string.IsNullOrEmpty(folder);
    }

    /// <summary>Finds where the next folder name of a path ends, or gives -1 when no name is left.</summary>
    private static int NextFolderEnd(string path, int start)
    {
        int nameStart = path.AsSpan(start).IndexOfAnyExcept(Separators);
        if (nameStart < 0)
        {
            return -1;
        }

        int nameEnd = path.IndexOfAny(Separators, start + nameStart);
        return nameEnd < 0 ? path.Length : nameEnd;
    }

    private void CreateOneDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            return;
        }

        SideEffectGate.ThrowIfFileWriteRefused(path);
        if (File.Exists(path))
        {
            throw new IOException($"mkdir {path}: {(windows ? "The system cannot find the path specified." : "not a directory")}");
        }

        try
        {
            Directory.CreateDirectory(path);
        }
        catch (Exception exception) when (IsFileFailure(exception))
        {
            throw new IOException($"mkdir {path}: {this.Reason(exception)}", exception);
        }
    }

    private static bool IsDiskFull(Exception exception) => exception.HResult is NoSpaceLeft or DiskFullResult;

    private static string WindowsReason(Exception exception) => exception switch
    {
        FileNotFoundException or ArgumentException => "The system cannot find the file specified.",
        DirectoryNotFoundException => "The system cannot find the path specified.",
        UnauthorizedAccessException => "Access is denied.",
        PathTooLongException => "The filename or extension is too long.",
        _ => WindowsResultReason(exception),
    };

    private static string WindowsResultReason(Exception exception) => exception.HResult switch
    {
        NoSpaceLeft or DiskFullResult => "There is not enough space on the disk.",
        InvalidNameResult => "The filename, directory name, or volume label syntax is incorrect.",
        SharingViolationResult => "The process cannot access the file because it is being used by another process.",
        _ => WithoutPath(exception.Message),
    };

    private static string GoReason(Exception exception) => exception switch
    {
        FileNotFoundException or ArgumentException or DirectoryNotFoundException => "no such file or directory",
        UnauthorizedAccessException => "permission denied",
        PathTooLongException => "file name too long",
        _ => GoResultReason(exception),
    };

    private static string GoResultReason(Exception exception) =>
        IsDiskFull(exception) ? "no space left on device" : StartingInLowerCase(WithoutPath(exception.Message));

    /// <summary>Takes away the full path .NET puts after the operating system's own text: <c>Too many levels of symbolic links : '/x/y'</c>.</summary>
    private static string WithoutPath(string message)
    {
        int path = message.IndexOf(" : '", StringComparison.Ordinal);
        return path < 0 ? message : message[..path];
    }

    /// <summary>Go's own texts for the errors outside Windows are the C library's, in lower case.</summary>
    private static string StartingInLowerCase(string message) => string.Concat(message[..Math.Min(1, message.Length)].ToLowerInvariant(), message.AsSpan(Math.Min(1, message.Length)));

    /// <summary>Tells whether an exception is one a file operation throws when it fails.</summary>
    /// <param name="exception">What was thrown.</param>
    /// <returns>Whether it is.</returns>
    internal static bool IsFileFailure(Exception exception) => FileFailures.Any(type => type.IsInstanceOfType(exception));

    /// <summary>Names a temporary file in the folder of the file it replaces, as mlr writes such a name.</summary>
    /// <param name="path">The file to replace.</param>
    /// <param name="number">The number in the name.</param>
    /// <returns>The path, which starts with <c>.</c> when the file's names no folder.</returns>
    internal static string TemporaryPath(string path, int number)
    {
        string? folder = Path.GetDirectoryName(path);
        return Path.Combine(string.IsNullOrEmpty(folder) ? "." : folder, $"mlr-in-place-{number}");
    }

    /// <summary>Tells whether anything has a name: a file, a folder, or a link, also one that leads nowhere.</summary>
    private static bool IsTaken(string path) => new FileInfo(path).Attributes != (FileAttributes)(-1);

    /// <summary>Throws as Go's <c>os.Stat</c> words it. Of a file that is there but tells nothing, such as a device, opening it says what is wrong.</summary>
    private void ThrowIfMissing(string path)
    {
        this.ThrowIfNotFound(path);
        if (FailureToFind(path) is Exception failure && (!windows || failure.HResult == InvalidNameResult))
        {
            throw new IOException($"{(windows ? "CreateFile" : "stat")} {path}: {this.ReasonFor(path, failure)}", failure);
        }
    }

    /// <summary>Tells what Go's <c>os.IsNotExist</c> tells of a failure to find a path.</summary>
    private bool IsNotExist(string path, [NotNullWhen(true)] Exception? failure) =>
        failure is FileNotFoundException or DirectoryNotFoundException && (windows || !GoesThroughAFile(path));

    private static Exception? FailureToFind(string path)
    {
        try
        {
            _ = File.GetAttributes(path);
            return null;
        }
        catch (Exception exception) when (IsFileFailure(exception))
        {
            return exception;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static FileStreamOptions NewFileForTheUserAlone()
    {
        // CreateNew never opens what exists and never follows a link.
        FileStreamOptions options = new() { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.Read, BufferSize = 0 };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        return options;
    }

    /// <summary>Gives the permissions of an open file, so a link's target's and never the link's own.</summary>
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static UnixFileMode PermissionsOf(FileStream file) =>
        OperatingSystem.IsWindows() ? UnixFileMode.None : File.GetUnixFileMode(file.SafeFileHandle);

    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static int UnixMode(string path, int windowsMode) =>
        OperatingSystem.IsWindows() ? windowsMode : (int)File.GetUnixFileMode(path);
}

