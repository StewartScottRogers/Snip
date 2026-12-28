using Snip.UnixPaths;

namespace Snip.Gdu.Storage.Badger;

/// <summary>One item of a directory's record (<c>storedEntry</c>). A directory is only named: its own record holds the rest.</summary>
internal sealed record GduRecordEntry
{
    private const long NanosecondsPerTick = 100;

    /// <summary>Its base name.</summary>
    public required string Name { get; init; }

    /// <summary>Whether it is a directory.</summary>
    public bool IsDirectory { get; init; }

    /// <summary>A file's flag.</summary>
    public char Flag { get; init; } = ' ';

    /// <summary>A file's apparent size.</summary>
    public long Size { get; init; }

    /// <summary>A file's disk usage.</summary>
    public long Usage { get; init; }

    /// <summary>The disk usage a file shares with others.</summary>
    public long SharedUsage { get; init; }

    /// <summary>A file's modification time; <see cref="DateTimeOffset.MinValue"/> for none.</summary>
    public DateTimeOffset Modified { get; init; }

    /// <summary>The inode of a file with several hard links, else 0.</summary>
    public ulong Inode { get; init; }

    /// <summary>The text of a symbolic link, else empty.</summary>
    public string SymlinkTarget { get; init; } = string.Empty;

    /// <summary>The entry's bytes.</summary>
    public byte[] ToBytes()
    {
        List<byte> message = [];
        WriteText(message, 1, Name);
        ProtoMessage.WriteNumber(message, 2, IsDirectory ? 1UL : 0UL);
        if (!IsDirectory)
        {
            ProtoMessage.WriteNumber(message, 3, Flag);
            ProtoMessage.WriteNumber(message, 4, (ulong)Size);
            ProtoMessage.WriteNumber(message, 5, (ulong)Usage);
            ProtoMessage.WriteNumber(message, 6, (ulong)SharedUsage);
            WriteTime(message, 7, Modified);
            ProtoMessage.WriteNumber(message, 9, Inode);
            WriteText(message, 10, SymlinkTarget);
        }

        return [.. message];
    }

    /// <summary>Reads an entry.</summary>
    /// <exception cref="BadgerCorruptException">The bytes are no entry.</exception>
    public static GduRecordEntry Parse(ReadOnlyMemory<byte> bytes)
    {
        Dictionary<int, ProtoField> fields = [];
        foreach (ProtoField field in ProtoMessage.Read(bytes))
        {
            fields[field.Number] = field;
        }

        return new GduRecordEntry
        {
            Name = PathBytes.TextOf(fields.GetValueOrDefault(1).Bytes.Span),
            IsDirectory = fields.GetValueOrDefault(2).Value != 0,
            Flag = FlagOf(fields.GetValueOrDefault(3).Value),
            Size = (long)fields.GetValueOrDefault(4).Value,
            Usage = (long)fields.GetValueOrDefault(5).Value,
            SharedUsage = (long)fields.GetValueOrDefault(6).Value,
            Modified = TimeOf(fields, 7),
            Inode = fields.GetValueOrDefault(9).Value,
            SymlinkTarget = PathBytes.TextOf(fields.GetValueOrDefault(10).Bytes.Span),
        };
    }

    /// <summary>Appends a text field, left out when empty.</summary>
    public static void WriteText(List<byte> message, int number, string text)
    {
        if (text.Length > 0)
        {
            ProtoMessage.WriteBytes(message, number, PathBytes.Of(text));
        }
    }

    /// <summary>Appends a time as two fields, seconds since the Unix epoch and nanoseconds; Go's zero time is left out.</summary>
    public static void WriteTime(List<byte> message, int secondsField, DateTimeOffset time)
    {
        if (time == DateTimeOffset.MinValue)
        {
            return;
        }

        long ticks = time.UtcTicks - DateTimeOffset.UnixEpoch.UtcTicks;
        long seconds = Math.DivRem(ticks, TimeSpan.TicksPerSecond, out long rest);
        if (rest < 0)
        {
            seconds--;
            rest += TimeSpan.TicksPerSecond;
        }

        // Written also when 0, to tell the epoch from no time.
        ProtoMessage.WriteVarint(message, (ulong)secondsField << 3);
        ProtoMessage.WriteVarint(message, (ulong)seconds);
        ProtoMessage.WriteNumber(message, secondsField + 1, (ulong)(rest * NanosecondsPerTick));
    }

    /// <summary>The time in two such fields, held within the years <see cref="DateTimeOffset"/> has.</summary>
    public static DateTimeOffset TimeOf(IReadOnlyDictionary<int, ProtoField> fields, int secondsField)
    {
        if (!fields.TryGetValue(secondsField, out ProtoField seconds))
        {
            return DateTimeOffset.MinValue;
        }

        long whole = Math.Clamp((long)seconds.Value, DateTimeOffset.MinValue.ToUnixTimeSeconds(), DateTimeOffset.MaxValue.ToUnixTimeSeconds() - 1);
        long nanoseconds = Math.Clamp((int)fields.GetValueOrDefault(secondsField + 1).Value, 0, 999_999_999);
        return DateTimeOffset.FromUnixTimeSeconds(whole).AddTicks(nanoseconds / NanosecondsPerTick);
    }

    /// <summary>The character a record's flag number stands for, a space for none or for no character.</summary>
    public static char FlagOf(ulong value) => value is > 0 and <= char.MaxValue ? (char)value : ' ';
}
