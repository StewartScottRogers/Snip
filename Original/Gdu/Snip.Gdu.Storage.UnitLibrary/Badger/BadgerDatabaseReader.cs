using System.Globalization;
using System.Text;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Storage.Badger;

/// <summary>
/// What a badger database holds: the newest version of each key, from the tables the manifest lists and from the logs not yet
/// turned into tables. A large value is read from its value log when it is asked for.
/// </summary>
internal sealed class BadgerDatabaseReader
{
    // Above any table or log badger writes for gdu, and below what one array holds.
    private const long LargestFile = 1L << 30;
    private const int PointerLength = 12;

    private readonly Dictionary<string, (ulong Version, byte Meta, ReadOnlyMemory<byte> Value)> _newest = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ScanEntry> _files;
    private readonly string _directory;
    private readonly BadgerBudget _budget;

    private BadgerDatabaseReader(string directory, IReadOnlyList<ScanEntry> files)
    {
        _directory = directory;
        _files = files.ToDictionary(file => file.Name, StringComparer.Ordinal);
        _budget = BadgerBudget.ForFiles(files.Sum(file => Math.Min(file.ApparentSize, LargestFile)));
    }

    /// <summary>The highest version of any key, 0 for a database without one.</summary>
    public ulong MaxVersion { get; private set; }

    /// <summary>Reads a database.</summary>
    /// <param name="directory">The database's absolute path.</param>
    /// <param name="files">Its files, each a regular one; none for a database that is not there yet.</param>
    /// <exception cref="BadgerCorruptException">A file is malformed or missing.</exception>
    public static BadgerDatabaseReader Open(string directory, IReadOnlyList<ScanEntry> files)
    {
        BadgerDatabaseReader database = new(directory, files);
        if (files.Count > 0)
        {
            database.ReadTables();
            database.ReadLogs();
        }

        return database;
    }

    /// <summary>The value of a key.</summary>
    /// <returns>The value, or <see langword="null"/> when the database has none.</returns>
    /// <exception cref="BadgerCorruptException">The value log that holds it is malformed or missing.</exception>
    public ReadOnlyMemory<byte>? Get(ReadOnlySpan<byte> key)
    {
        if (!_newest.TryGetValue(Encoding.Latin1.GetString(key), out var found) || (found.Meta & BadgerEntry.Deleted) != 0)
        {
            return null;
        }

        return (found.Meta & BadgerEntry.ValuePointer) == 0 ? found.Value : ReadFromValueLog(found.Value);
    }

    private void ReadTables()
    {
        foreach ((ulong id, bool compressed) in BadgerManifest.ReadTables(ReadFile(BadgerManifest.FileName)))
        {
            foreach (BadgerEntry entry in BadgerTable.Read(ReadFile(string.Create(CultureInfo.InvariantCulture, $"{id:D6}.sst")), compressed, _budget))
            {
                Take(entry);
            }
        }
    }

    private void ReadLogs()
    {
        foreach (string name in _files.Keys.Where(name => name.EndsWith(".mem", StringComparison.Ordinal)).OrderBy(NumberOf))
        {
            foreach (BadgerEntry entry in BadgerLog.Replay(ReadFile(name)))
            {
                Take(entry);
            }
        }
    }

    /// <summary>The number a table's or log's name starts with.</summary>
    /// <exception cref="BadgerCorruptException">The name has none that fits.</exception>
    public static uint NumberOf(string name) => uint.TryParse(name.AsSpan(0, Math.Max(name.IndexOf('.', StringComparison.Ordinal), 0)), NumberStyles.None, CultureInfo.InvariantCulture, out uint number)
        ? number
        : throw new BadgerCorruptException($"unable to parse the number of {name}");

    // Of the entries of one version, the one met last counts: the logs are newer than the tables, and are read after them.
    private void Take(BadgerEntry entry)
    {
        ulong version = BadgerLog.VersionOf(entry);
        _budget.Charge(entry.Key.Length * sizeof(char));
        string key = Encoding.Latin1.GetString(entry.Key.Span[..^BadgerEntry.VersionLength]);
        MaxVersion = Math.Max(MaxVersion, version);
        if (!_newest.TryGetValue(key, out var held) || version >= held.Version)
        {
            _newest[key] = (version, entry.Meta, entry.Value);
        }
    }

    private byte[] ReadFile(string name)
    {
        ScanEntry file = Find(name);
        if (file.ApparentSize > LargestFile)
        {
            throw new BadgerCorruptException($"{name} is larger than snip disk reads");
        }

        using FileStream stream = Open(name);
        byte[] content = new byte[stream.Length];
        stream.ReadExactly(content);
        return content;
    }

    private ScanEntry Find(string name) =>
        _files.TryGetValue(name, out ScanEntry? file) ? file : throw new BadgerCorruptException($"file does not exist: {name}");

    private FileStream Open(string name) => new(Path.Join(_directory, name), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    // A pointer is the log's number, the length of the entry and where it starts, low byte first.
    private ReadOnlyMemory<byte> ReadFromValueLog(ReadOnlyMemory<byte> pointer)
    {
        if (pointer.Length != PointerLength)
        {
            throw new BadgerCorruptException("a pointer into a value log is malformed");
        }

        uint id = ByteReading.LittleEndian32(pointer, 0);
        uint length = ByteReading.LittleEndian32(pointer, 4);
        uint offset = ByteReading.LittleEndian32(pointer, 8);
        string name = string.Create(CultureInfo.InvariantCulture, $"{id:D6}.vlog");
        Find(name);
        using FileStream log = Open(name);
        if (length > log.Length - offset)
        {
            throw new BadgerCorruptException($"a value reaches past the end of {name}");
        }

        _budget.Charge(length);
        byte[] bytes = new byte[length];
        log.Position = offset;
        log.ReadExactly(bytes);
        int at = 0;
        return BadgerLog.TryReadEntry(bytes, ref at, out BadgerEntry entry) ? entry.Value : throw new BadgerCorruptException($"checksum mismatch in {name}");
    }
}
