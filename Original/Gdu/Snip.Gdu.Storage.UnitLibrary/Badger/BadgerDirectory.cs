using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using Snip.Gdu.Scanner;
using Snip.Gdu.Scanner.Filters;
using Snip.SideEffects;

namespace Snip.Gdu.Storage.Badger;

/// <summary>
/// The directory a badger database lives in: what may be used as one (gdu's <c>checkBadgerDatabase</c>), whether another
/// program has it open, and making and removing it.
/// </summary>
/// <param name="path">The directory's path as given.</param>
/// <param name="windows">Whether the machine runs Windows, which locks a database differently.</param>
/// <param name="files">Reads what is at the path.</param>
internal sealed class BadgerDirectory(string path, bool windows, IScanFileSystem files)
{
    private const string LockName = "LOCK";

    private static readonly HashSet<string> OtherNames = new(StringComparer.Ordinal)
    {
        BadgerManifest.FileName, BadgerManifest.FileName + "-REWRITE", "KEYREGISTRY", "KEYREGISTRY-REWRITE", "DISCARD", LockName,
    };

    private string? _fullPath;

    /// <summary>The directory's absolute path, settled by the first use, as the terminal UI can move the working directory.</summary>
    public string FullPath => _fullPath ??= Path.GetFullPath(path);

    /// <summary>Why what is at the path may not be used, or <see langword="null"/> when it is a database, an empty directory or nothing.</summary>
    public string? FindRefusal()
    {
        if (files.GetEntry(FullPath) is not ScanEntry entry)
        {
            return null;
        }

        if (entry.Kind != ScanEntryKind.Directory)
        {
            return "it is not a directory";
        }

        try
        {
            return FindContentRefusal(List());
        }
        catch (DirectoryReadException failure)
        {
            return failure.Message;
        }
    }

    /// <summary>The files of the database in the order of their names; none when nothing is at the path.</summary>
    /// <exception cref="DirectoryReadException">The directory cannot be read.</exception>
    public IReadOnlyList<ScanEntry> List() => files.GetEntry(FullPath) is null
        ? []
        : [.. files.ReadDirectory(FullPath).OrderBy(entry => entry.Name, StringComparer.Ordinal)];

    /// <summary>
    /// Whether a program holds the database. badger keeps <c>LOCK</c> open on Windows, so that nothing else opens it; elsewhere
    /// it writes its process number into it.
    /// </summary>
    public bool IsInUse()
    {
        string lockPath = Path.Join(FullPath, LockName);
        if (files.GetEntry(lockPath) is not { Kind: ScanEntryKind.RegularFile, IsPipeSocketOrDevice: false })
        {
            return false;
        }

        try
        {
            using FileStream held = new(lockPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return !windows && IsRunning(held);
        }
        catch (Exception failure) when (ScanDatabase.IsFileFailure(failure))
        {
            return true;
        }
    }

    /// <summary>Makes the directory, and those that lead to it, and writes a manifest into it unless one is there.</summary>
    /// <returns>Why it could not be done, or <see langword="null"/>.</returns>
    /// <exception cref="SideEffectRefusedException">File writes are refused here.</exception>
    public string? Create()
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        try
        {
            CreateDirectory(FullPath);
            string manifest = Path.Join(FullPath, BadgerManifest.FileName);
            if (files.GetEntry(manifest) is null)
            {
                BadgerDatabaseWriter.CreateFile(manifest, BadgerManifest.Empty());
            }

            return null;
        }
        catch (Exception failure) when (ScanDatabase.IsFileFailure(failure))
        {
            return failure.Message;
        }
    }

    /// <summary>
    /// Deletes the database's files and leaves the directory. Only files with badger's names are deleted, the manifest last, so
    /// that what is left after a failure is still a database that may be replaced.
    /// </summary>
    /// <returns>Why it could not be done, or <see langword="null"/>.</returns>
    /// <exception cref="SideEffectRefusedException">File writes are refused here.</exception>
    public string? Empty()
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        if (IsInUse())
        {
            return "another process is using this badger database";
        }

        try
        {
            // Looked at again: only what may be replaced is deleted.
            IReadOnlyList<ScanEntry> entries = List();
            if (FindContentRefusal(entries) is string refusal)
            {
                return refusal;
            }

            foreach (ScanEntry entry in entries.OrderBy(entry => entry.Name == BadgerManifest.FileName))
            {
                File.Delete(Path.Join(FullPath, entry.Name));
            }

            return null;
        }
        catch (Exception failure) when (BadgerCorruptException.IsExpected(failure))
        {
            return failure.Message;
        }
    }

    private static string? FindContentRefusal(IReadOnlyList<ScanEntry> entries)
    {
        ScanEntry? foreign = entries.FirstOrDefault(entry => entry.Kind != ScanEntryKind.RegularFile || entry.IsPipeSocketOrDevice || !IsBadgerFileName(entry.Name));
        if (foreign is not null)
        {
            return $"{foreign.Name} is not a file of a badger database";
        }

        return entries.Count > 0 && !entries.Any(entry => entry.Name == BadgerManifest.FileName) ? "it is not a badger database" : null;
    }

    private static bool IsRunning(FileStream lockFile)
    {
        byte[] start = new byte[20];
        int length = lockFile.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);
        if (!int.TryParse(Encoding.ASCII.GetString(start, 0, length).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int id))
        {
            return false;
        }

        try
        {
            using Process holder = Process.GetProcessById(id);
            return true;
        }
        catch (Exception failure) when (failure is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return false;
        }
    }

    // badger makes its directory for its owner alone.
    [ExcludeFromCodeCoverage(Justification = "Windows has no such permissions, so no one system runs both ways.")]
    private static void CreateDirectory(string fullPath)
    {
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(fullPath);
        }
        else
        {
            Directory.CreateDirectory(fullPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    // gdu's ^(\d+\.(sst|vlog|mem)|(MANIFEST|KEYREGISTRY)(-REWRITE)?|DISCARD|LOCK)$
    private static bool IsBadgerFileName(string name) => OtherNames.Contains(name) || IsNumberedName(name);

    private static bool IsNumberedName(string name)
    {
        int dot = name.IndexOf('.', StringComparison.Ordinal);
        return dot > 0 && !name.AsSpan(0, dot).ContainsAnyExceptInRange('0', '9') && name[dot..] is ".sst" or ".vlog" or ".mem";
    }
}
