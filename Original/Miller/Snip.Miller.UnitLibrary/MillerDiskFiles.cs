using System.Diagnostics.CodeAnalysis;
using System.Text;
using Snip.Miller.Dsl.Functions;
using Snip.Miller.Options;
using Snip.SideEffects;

namespace Snip.Miller;

/// <summary>
/// The real disk, as mlr 6.24.0 reads and writes it: text as UTF-8 with a byte order mark kept as data, and every
/// failure worded as Go words it, with the operating system's own reason (on Windows <c>The system cannot find the file
/// specified.</c>, elsewhere <c>no such file or directory</c>).
/// </summary>
/// <param name="windows">Whether this is Windows, which picks the wording of the reasons.</param>
internal sealed class MillerDiskFiles(bool windows) : IMillerFiles
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Go opens a file so that others may still read, write and delete it: <c>tee</c> may write the file being read.</summary>
    private const FileShare SharedAsGoShares = FileShare.ReadWrite | FileShare.Delete;

    /// <summary>The <c>HResult</c> of Windows' error 123, a name no file can have (<c>a?b</c>).</summary>
    private const int InvalidNameResult = unchecked((int)0x8007007B);

    private static readonly char[] Separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    private static readonly Type[] FileFailures = [typeof(IOException), typeof(UnauthorizedAccessException), typeof(ArgumentException)];

    /// <inheritdoc/>
    public MillerFileRead ReadText(string path)
    {
        try
        {
            return MillerFileRead.Success(File.ReadAllText(path, Utf8));
        }
        catch (Exception exception) when (IsFileFailure(exception))
        {
            return MillerFileRead.Failure($"open {path}: {this.Reason(exception)}");
        }
    }

    /// <inheritdoc/>
    public TextReader OpenInput(string path)
    {
        if (Directory.Exists(path))
        {
            throw new IOException($"read {path}: {(windows ? "Incorrect function." : "is a directory")}");
        }

        try
        {
            return new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, SharedAsGoShares), Utf8, detectEncodingFromByteOrderMarks: false);
        }
        catch (Exception exception) when (IsFileFailure(exception))
        {
            throw new IOException($"open {path}: {this.Reason(exception)}", exception);
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> ReadPrograms(string path)
    {
        if (Directory.Exists(path))
        {
            return [.. Directory.GetFiles(path, "*.mlr").Order(StringComparer.Ordinal).Select(file => File.ReadAllText(file, Utf8))];
        }

        if (!File.Exists(path))
        {
            throw new IOException(windows
                ? $"GetFileAttributesEx {path}: The system cannot find the file specified."
                : $"stat {path}: no such file or directory");
        }

        return [File.ReadAllText(path, Utf8)];
    }

    /// <inheritdoc/>
    public TextWriter Open(string path, bool append)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        if (Directory.Exists(path))
        {
            throw new IOException($"open {path}: is a directory");
        }

        try
        {
            return new StreamWriter(new FileStream(path, append ? FileMode.Append : FileMode.Create, FileAccess.Write, SharedAsGoShares), Utf8);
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
        for (int end = NextFolderEnd(path, Path.GetPathRoot(path.AsSpan()).Length); end > 0; end = NextFolderEnd(path, end))
        {
            this.CreateOneDirectory(path[..end]);
        }
    }

    /// <inheritdoc/>
    public MillerFileStatus? ReadStatus(string path)
    {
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

    /// <summary>Words a failure as the operating system's reason, as Go's error text gives it.</summary>
    /// <param name="exception">What the file operation threw.</param>
    /// <returns>The reason.</returns>
    internal string Reason(Exception exception) => windows ? WindowsReason(exception) : GoReason(exception);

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

    private static string WindowsReason(Exception exception) => exception switch
    {
        FileNotFoundException or ArgumentException => "The system cannot find the file specified.",
        DirectoryNotFoundException => "The system cannot find the path specified.",
        UnauthorizedAccessException => "Access is denied.",
        _ => exception.HResult == InvalidNameResult ? "The filename, directory name, or volume label syntax is incorrect." : exception.Message,
    };

    private static string GoReason(Exception exception) => exception switch
    {
        FileNotFoundException or ArgumentException or DirectoryNotFoundException => "no such file or directory",
        UnauthorizedAccessException => "permission denied",
        _ => exception.Message,
    };

    private static bool IsFileFailure(Exception exception) => FileFailures.Any(type => type.IsInstanceOfType(exception));

    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static int UnixMode(string path, int windowsMode) =>
        OperatingSystem.IsWindows() ? windowsMode : (int)File.GetUnixFileMode(path);
}

