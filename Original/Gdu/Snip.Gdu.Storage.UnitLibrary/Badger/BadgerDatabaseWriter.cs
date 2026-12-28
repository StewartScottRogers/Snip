using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Snip.Gdu.Scanner;
using Snip.SideEffects;

namespace Snip.Gdu.Storage.Badger;

/// <summary>
/// Adds keys to a badger database the way badger does before it makes tables of them: in new <c>.mem</c> files, which badger
/// replays when it opens the database, with large values in a new value log. Nothing that is there is changed, and what is cut
/// short is left out by whoever reads it, so a run that is killed or a disk that is full leaves the database as it was.
/// </summary>
internal static class BadgerDatabaseWriter
{
    // badger's ValueThreshold: a larger value goes to a value log.
    private const int LargestInline = 1 << 20;

    // A log becomes one of badger's tables in memory, 16 MiB in gdu with its overhead.
    private const int LogBytes = 4 << 20;
    private const int LongestKey = 65000;

    /// <summary>Adds keys with their values, all of one version, in the order given.</summary>
    /// <param name="directory">The database's absolute path.</param>
    /// <param name="files">The files it has now.</param>
    /// <param name="version">A version above every one in it.</param>
    /// <param name="pairs">The keys and values.</param>
    /// <returns>Why they could not be added, or <see langword="null"/>.</returns>
    /// <exception cref="SideEffectRefusedException">File writes are refused here.</exception>
    public static string? Append(string directory, IReadOnlyList<ScanEntry> files, ulong version, IEnumerable<(byte[] Key, byte[] Value)> pairs)
    {
        SideEffectGate.ThrowIfFileWriteRefused(directory);
        uint valueLogId = NextNumber(files, ".vlog");
        List<byte> valueLog = [.. BadgerLog.Header()];
        List<List<byte>> logs = [[.. BadgerLog.Header()]];
        foreach ((byte[] key, byte[] value) in pairs)
        {
            if (key.Length > LongestKey)
            {
                return $"Key with size {key.Length} exceeded {LongestKey} limit";
            }

            byte[] versioned = Versioned(key, version);
            byte[] entry = value.Length <= LargestInline
                ? BadgerLog.Encode(versioned, 0, value)
                : BadgerLog.Encode(versioned, BadgerEntry.ValuePointer, Store(valueLog, valueLogId, versioned, value));
            if (logs[^1].Count + entry.Length > LogBytes && logs[^1].Count > BadgerLog.HeaderLength)
            {
                logs.Add([.. BadgerLog.Header()]);
            }

            logs[^1].AddRange(entry);
        }

        return Write(directory, files, valueLog, valueLogId, logs);
    }

    /// <summary>Creates a file that only its owner may read, and stores its content on the disk; removes it when that fails.</summary>
    /// <exception cref="SideEffectRefusedException">File writes are refused here.</exception>
    /// <exception cref="IOException">Something is at the path, or the file cannot be written.</exception>
    public static void CreateFile(string path, byte[] content)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        FileStreamOptions options = new() { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        KeepToTheOwner(options);
        using FileStream file = new(path, options);
        Store(file, path, content);
    }

    // The value log first, as the other files point into it.
    private static string? Write(string directory, IReadOnlyList<ScanEntry> files, List<byte> valueLog, uint valueLogId, List<List<byte>> logs)
    {
        try
        {
            if (valueLog.Count > BadgerLog.HeaderLength)
            {
                CreateFile(Path.Join(directory, string.Create(CultureInfo.InvariantCulture, $"{valueLogId:D6}.vlog")), [.. valueLog]);
            }

            uint number = NextNumber(files, ".mem");
            foreach (List<byte> log in logs)
            {
                CreateFile(Path.Join(directory, string.Create(CultureInfo.InvariantCulture, $"{number++:D5}.mem")), [.. log]);
            }

            return null;
        }
        catch (Exception failure) when (ScanDatabase.IsFileFailure(failure))
        {
            return failure.Message;
        }
    }

    private static uint NextNumber(IReadOnlyList<ScanEntry> files, string extension) =>
        files.Where(file => file.Name.EndsWith(extension, StringComparison.Ordinal)).Select(file => BadgerDatabaseReader.NumberOf(file.Name)).DefaultIfEmpty().Max() + 1;

    private static byte[] Versioned(byte[] key, ulong version)
    {
        byte[] versioned = new byte[key.Length + BadgerEntry.VersionLength];
        key.CopyTo(versioned, 0);
        BinaryPrimitives.WriteUInt64BigEndian(versioned.AsSpan(key.Length), ulong.MaxValue - version);
        return versioned;
    }

    // Returns the pointer to the value: the log's number, the entry's length and where it starts.
    private static byte[] Store(List<byte> valueLog, uint id, byte[] key, byte[] value)
    {
        byte[] entry = BadgerLog.Encode(key, 0, value);
        byte[] pointer = new byte[12];
        BinaryPrimitives.WriteUInt32LittleEndian(pointer, id);
        BinaryPrimitives.WriteUInt32LittleEndian(pointer.AsSpan(4), (uint)entry.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(pointer.AsSpan(8), (uint)valueLog.Count);
        valueLog.AddRange(entry);
        return pointer;
    }

    [ExcludeFromCodeCoverage(Justification = "Its failure needs a disk that fails while a file is written.")]
    private static void Store(FileStream file, string path, byte[] content)
    {
        try
        {
            file.Write(content);
            file.Flush(flushToDisk: true);
        }
        catch (IOException)
        {
            file.SafeFileHandle.Dispose();
            File.Delete(path);
            throw;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Does nothing on Windows, where coverage is measured.")]
    private static void KeepToTheOwner(FileStreamOptions options)
    {
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }
    }
}
