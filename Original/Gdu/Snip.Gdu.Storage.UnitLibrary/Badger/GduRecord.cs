using Snip.UnixPaths;

namespace Snip.Gdu.Storage.Badger;

/// <summary>
/// What gdu's badger database holds for a directory, under its path (<c>storedRecord</c> in gdu's <c>stored.go</c>), in the
/// protocol buffers format of <c>storage_codec.go</c>.
/// </summary>
internal sealed record GduRecord
{
    /// <summary>The version of the records. A database of another has to be scanned again.</summary>
    public const long CurrentFormat = 2;

    /// <summary>The version of this one.</summary>
    public long Format { get; init; } = CurrentFormat;

    /// <summary><c>ZipDirectory</c> or <c>TarDirectory</c> inside a browsed archive, else empty.</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>Its flag.</summary>
    public char Flag { get; init; } = ' ';

    /// <summary>Its apparent size with everything below it.</summary>
    public long Size { get; init; }

    /// <summary>Its disk usage with everything below it.</summary>
    public long Usage { get; init; }

    /// <summary>The disk usage of the directory's own entry.</summary>
    public long OwnUsage { get; init; }

    /// <summary>How many items it is.</summary>
    public long ItemCount { get; init; }

    /// <summary>Its modification time; <see cref="DateTimeOffset.MinValue"/>, Go's zero time, for none.</summary>
    public DateTimeOffset Modified { get; init; }

    /// <summary>The device it lies on.</summary>
    public ulong Device { get; init; }

    /// <summary>What it holds.</summary>
    public IReadOnlyList<GduRecordEntry> Entries { get; init; } = [];

    /// <summary>The record's bytes.</summary>
    public byte[] ToBytes()
    {
        List<byte> message = [];
        ProtoMessage.WriteNumber(message, 1, (ulong)Format);
        GduRecordEntry.WriteText(message, 2, Type);
        ProtoMessage.WriteNumber(message, 3, Flag);
        ProtoMessage.WriteNumber(message, 4, (ulong)Size);
        ProtoMessage.WriteNumber(message, 5, (ulong)Usage);
        ProtoMessage.WriteNumber(message, 6, (ulong)OwnUsage);
        ProtoMessage.WriteNumber(message, 7, (ulong)ItemCount);
        GduRecordEntry.WriteTime(message, 8, Modified);
        ProtoMessage.WriteNumber(message, 11, Device);
        foreach (GduRecordEntry entry in Entries)
        {
            ProtoMessage.WriteBytes(message, 10, entry.ToBytes());
        }

        return [.. message];
    }

    /// <summary>Reads a record. Fields it does not know are passed over.</summary>
    /// <exception cref="BadgerCorruptException">The bytes are no record.</exception>
    public static GduRecord Parse(ReadOnlyMemory<byte> bytes)
    {
        Dictionary<int, ProtoField> fields = [];
        List<GduRecordEntry> entries = [];
        foreach (ProtoField field in ProtoMessage.Read(bytes))
        {
            if (field.Number == 10)
            {
                entries.Add(GduRecordEntry.Parse(field.Bytes));
            }
            else
            {
                fields[field.Number] = field;
            }
        }

        return new GduRecord
        {
            Format = (long)fields.GetValueOrDefault(1).Value,
            Type = PathBytes.TextOf(fields.GetValueOrDefault(2).Bytes.Span),
            Flag = GduRecordEntry.FlagOf(fields.GetValueOrDefault(3).Value),
            Size = (long)fields.GetValueOrDefault(4).Value,
            Usage = (long)fields.GetValueOrDefault(5).Value,
            OwnUsage = (long)fields.GetValueOrDefault(6).Value,
            ItemCount = (long)fields.GetValueOrDefault(7).Value,
            Modified = GduRecordEntry.TimeOf(fields, 8),
            Device = fields.GetValueOrDefault(11).Value,
            Entries = entries,
        };
    }
}
