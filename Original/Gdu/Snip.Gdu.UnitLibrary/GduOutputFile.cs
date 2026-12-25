using System.Globalization;
using Snip.Gdu.Scanner;
using Snip.Gdu.Storage;
using Snip.SideEffects;
using Snip.UnixPaths;

namespace Snip.Gdu;

/// <summary>
/// gdu's <c>--output-file</c> on disk: checked before the scan, then written whole once the export is ready. A regular file is replaced
/// by a new one written beside it, so an export that fails leaves it as it was; what is no regular file is written to as it is.
/// </summary>
/// <param name="path">The path as given.</param>
/// <param name="windows">Whether error texts are worded as on Windows.</param>
/// <param name="files">Reads what is at the path.</param>
internal sealed class GduOutputFile(string path, bool windows, IScanFileSystem files)
{
    // How many names Go's os.CreateTemp tries.
    private const int NamesTried = 10_000;

    private const string Opening = "opening output file: ";

    private readonly string _target = FindTarget(path, files);

    /// <summary>Gives the number in a new file's name; a test chooses it.</summary>
    internal Func<uint> NextNumber { get; init; } = () => (uint)Random.Shared.NextInt64(1L << 32);

    /// <summary>Writes bytes to an open file; a test lets it fail.</summary>
    internal Action<FileStream, ReadOnlyMemory<byte>> WriteBytes { get; init; } = (file, bytes) => file.Write(bytes.Span);

    /// <summary>
    /// Returns gdu's message when the file cannot be written, else null; changes nothing. A file that is not there is made beside the
    /// path and removed. A directory passes, as in gdu, and a pipe is not opened, as that would wait for its reader.
    /// </summary>
    public string? CheckWritable()
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        try
        {
            using IDisposable? opened = FindKind(files.GetEntry(_target)) switch
            {
                GduOutputTargetKind.Nothing => CreateBeside(),
                GduOutputTargetKind.RegularFile => OpenTarget(),
                _ => null,
            };
            return null;
        }
        catch (GduOutputFileException failure)
        {
            return failure.Message;
        }
    }

    /// <summary>Writes <paramref name="text"/> as the file's whole content.</summary>
    /// <param name="text">The export.</param>
    /// <returns>The lines of gdu's message when it could not be written, else null.</returns>
    public IReadOnlyList<string>? Write(string text)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        try
        {
            Write(new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text));
            return null;
        }
        catch (GduOutputFileException failure)
        {
            // gdu joins the failure of the write and that of closing the file, which is the same; a renaming fails only at closing.
            return failure.InnerException is null ? [failure.Message] : [failure.Message, failure.Message];
        }
    }

    /// <summary>Whether <paramref name="failure"/> is the file system refusing, which gdu reports, rather than a bug.</summary>
    /// <param name="failure">What was thrown.</param>
    public static bool IsFileFailure(Exception failure) => failure is IOException or UnauthorizedAccessException;

    // Go's EvalSymlinks, or the path as given. .NET cannot name a file whose name is not UTF-8, so a link to one is written through.
    private static string FindTarget(string path, IScanFileSystem files) =>
        EvaluatedLinkPath.Evaluate(path, files) is { } target && !PathBytes.HasByteOutsideUtf8(target) ? target : path;

    private GduOutputTargetKind FindKind(ScanEntry? entry) => IsWindowsDevice() ? GduOutputTargetKind.WrittenInPlace : entry switch
    {
        null => GduOutputTargetKind.Nothing,
        { Kind: ScanEntryKind.Directory } => GduOutputTargetKind.Directory,
        { Kind: ScanEntryKind.SymbolicLink } => FindKindThroughLink(),
        _ => KindOfFile(entry),
    };

    private GduOutputTargetKind KindOfFile(ScanEntry entry)
    {
        if (Path.EndsInDirectorySeparator(_target))
        {
            return GduOutputTargetKind.Nothing;
        }

        return RegularFileCheck.IsRegularFile(entry, files.IsWindows) ? GduOutputTargetKind.RegularFile : GduOutputTargetKind.WrittenInPlace;
    }

    // NUL, CON and the like, which System.IO says are not there.
    private bool IsWindowsDevice() =>
        files.IsWindows && UnusablePath.ReasonFor(_target, windows: true) is null && (RegularFileCheck.IsNulDevice(_target, isWindows: true) || Path.GetFullPath(_target).StartsWith(@"\\.\", StringComparison.Ordinal));

    // A link still in the path leads nowhere, through a Windows junction, or to what no path names, such as the pipe behind /dev/stdout.
    // File.Exists is not asked: it also finds a link that leads nowhere.
    private GduOutputTargetKind FindKindThroughLink()
    {
        if (files.GetLinkTarget(Path.GetFullPath(_target)) is { } there)
        {
            return there.Kind == ScanEntryKind.Directory ? GduOutputTargetKind.Directory : GduOutputTargetKind.WrittenInPlace;
        }

        return EvaluatedLinkPath.LeadsToOpenFile(Path.GetFullPath(_target), files) ? GduOutputTargetKind.WrittenInPlace : GduOutputTargetKind.Nothing;
    }

    private void Write(byte[] export)
    {
        GduOutputTargetKind kind = FindKind(files.GetEntry(_target));
        if (kind == GduOutputTargetKind.Directory)
        {
            throw Failure($"{Opening}open {_target}", new IOException(DirectoryRefusal()));
        }

        using ReplacementFile? beside = kind == GduOutputTargetKind.WrittenInPlace ? null : CreateBesideUnlessWritable(kind);
        if (beside is null)
        {
            WriteInPlace(export);
            return;
        }

        if (kind == GduOutputTargetKind.RegularFile)
        {
            Attempt($"chmod {beside.Path}", () => beside.CopyPermissionsFrom(_target));
        }

        Attempt($"write {beside.Path}", () =>
        {
            WriteBytes(beside.Content, export);
            beside.FinishContent();
        });
        MoveOverTarget(beside);
    }

    // The root of a drive cannot be opened at all.
    private string DirectoryRefusal() =>
        windows && Path.GetPathRoot(_target) == _target && Path.EndsInDirectorySeparator(_target) ? "The system cannot find the path specified." : "is a directory";

    // As in gdu, a file is written in place when none can be made beside it: its directory is closed, or its name leaves no room.
    private ReplacementFile? CreateBesideUnlessWritable(GduOutputTargetKind kind)
    {
        try
        {
            return CreateBeside();
        }
        catch (GduOutputFileException) when (kind == GduOutputTargetKind.RegularFile)
        {
            return null;
        }
    }

    // Go's os.CreateTemp(dir, ".<name>.*.tmp"): a random decimal number in place of the star, and another when the name is taken.
    private ReplacementFile CreateBeside()
    {
        for (int tried = 1; ; tried++)
        {
            string number = NextNumber().ToString(CultureInfo.InvariantCulture);
            string name = GoFilePath.Join(GoFilePath.DirectoryOf(_target), $".{GoFilePath.NameOf(_target)}.{number}.tmp");
            if (UnusablePath.ReasonFor(name, windows) is string reason)
            {
                throw new GduOutputFileException($"{Opening}open {name}: {reason}", null);
            }

            try
            {
                return ReplacementFile.Create(name, isForOwnerAlone: true);
            }
            catch (Exception failure) when (IsFileFailure(failure))
            {
                if (tried == NamesTried || files.GetEntry(name) is null)
                {
                    throw IsBelowAFile() ? new GduOutputFileException($"{Opening}open {name}: not a directory", failure) : Failure($"{Opening}open {name}", failure);
                }
            }
        }
    }

    // .NET says of a file given as a directory only that the directory is not there; Windows says the same.
    private bool IsBelowAFile() => !windows && FindNearestAbove() is { } above && LeadsToAFile(above);

    private ScanEntry? FindNearestAbove()
    {
        string above = GoFilePath.DirectoryOf(_target);
        while (files.GetEntry(above) is null && GoFilePath.DirectoryOf(above) != above)
        {
            above = GoFilePath.DirectoryOf(above);
        }

        return files.GetEntry(above);
    }

    private bool LeadsToAFile(ScanEntry entry)
    {
        ScanEntry? there = entry.Kind == ScanEntryKind.SymbolicLink ? files.GetLinkTarget(entry.FullPath) : entry;
        return there is not null && there.Kind != ScanEntryKind.Directory;
    }

    private FileStream OpenTarget()
    {
        try
        {
            return new FileStream(_target, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete, bufferSize: 0);
        }
        catch (Exception failure) when (IsFileFailure(failure))
        {
            throw Failure($"{Opening}open {_target}", failure);
        }
    }

    private void WriteInPlace(byte[] export)
    {
        using FileStream file = OpenTarget();
        Attempt($"write {_target}", () =>
        {
            if (file.CanSeek)
            {
                Overwrite(file, export);
            }
            else
            {
                WriteBytes(file, export);
            }
        });
    }

    // gdu empties the file first, and loses it when the disk is full (ADR-0366). Here what needs more room is written first, behind what
    // the file holds, and is cut off again when there is none.
    private void Overwrite(FileStream file, byte[] export)
    {
        int held = (int)Math.Min(file.Length, export.Length);
        if (held < export.Length)
        {
            Append(file, export.AsMemory(held));
        }

        file.Position = 0;
        WriteBytes(file, export.AsMemory(0, held));
        if (file.Length > export.Length)
        {
            file.SetLength(export.Length);
        }
    }

    private void Append(FileStream file, ReadOnlyMemory<byte> rest)
    {
        long held = file.Length;
        try
        {
            file.Position = held;
            WriteBytes(file, rest);
            file.Flush(flushToDisk: true);
        }
        catch (Exception failure) when (IsFileFailure(failure) && file.Length > held)
        {
            file.SetLength(held);
            throw;
        }
    }

    private void MoveOverTarget(ReplacementFile beside)
    {
        string operation = $"writing output file: rename {beside.Path} {_target}";
        string? refusal;
        try
        {
            refusal = beside.MoveOver(_target, files, FindRefusal);
        }
        catch (Exception failure) when (IsFileFailure(failure) || failure is ArgumentException)
        {
            throw new GduOutputFileException($"{operation}: {SystemErrorReason.Of(failure, windows)}", null);
        }

        if (refusal is not null)
        {
            throw new GduOutputFileException($"{operation}: {refusal}", null);
        }
    }

    // What another program put there during the write stays, unless it is what gdu replaces from the start.
    private string? FindRefusal(ScanEntry? entry) =>
        FindKind(entry) is GduOutputTargetKind.Nothing or GduOutputTargetKind.RegularFile ? null : "it is not a regular file";

    private void Attempt(string operation, Action step)
    {
        try
        {
            step();
        }
        catch (Exception failure) when (IsFileFailure(failure) || failure is ArgumentOutOfRangeException)
        {
            throw Failure(operation, failure);
        }
    }

    private GduOutputFileException Failure(string operation, Exception failure) =>
        new($"{operation}: {SystemErrorReason.Of(failure, windows)}", failure);
}
