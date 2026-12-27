using System.Buffers.Binary;
using System.Text;

namespace Snip.Miller;

/// <summary>
/// A time zone read from the bytes of a tz database file (TZif, RFC 8536), which answers as Go's <c>time</c> package does.
/// The bytes are untrusted: every count is checked against the file's length before anything is read or allocated.
/// </summary>
internal sealed class MillerTzifZone
{
    private const int HeaderLength = 44;

    private const int LocalTimeTypeLength = 6;

    /// <summary>No offset from UTC is taken beyond this, a week, the most a <c>TZ</c> string can say.</summary>
    private const int LargestOffsetSeconds = 7 * 24 * 3600;

    private const long EarliestSeconds = -62_135_596_800;

    private const long LatestSeconds = 253_402_300_799;

    private readonly long[] changes;

    private readonly byte[] changeTypes;

    private readonly LocalTimeType[] types;

    private readonly MillerPosixZone? closing;

    private MillerTzifZone(long[] changes, byte[] changeTypes, LocalTimeType[] types, MillerPosixZone? closing)
    {
        this.changes = changes;
        this.changeTypes = changeTypes;
        this.types = types;
        this.closing = closing;
    }

    /// <summary>Reads a file of version 1, or of version 2 or later from its 64-bit data.</summary>
    /// <param name="file">The file's bytes.</param>
    /// <returns>The zone, or <see langword="null"/> when the bytes are no such file.</returns>
    public static MillerTzifZone? Parse(ReadOnlySpan<byte> file)
    {
        if (ReadCounts(file) is not { } first)
        {
            return null;
        }

        if (file[4] == 0)
        {
            return ParseBlock(file, first, timeLength: 4);
        }

        ReadOnlySpan<byte> second = file[(int)Math.Min(first.BlockLength(4), file.Length)..];
        return ReadCounts(second) is { } counts ? ParseBlock(second, counts, timeLength: 8) : null;
    }

    /// <summary>Gives the zone's offset and abbreviation at an instant.</summary>
    /// <param name="epochSeconds">The instant, in seconds since the epoch.</param>
    /// <returns>The offset in seconds east of UTC, and the abbreviation.</returns>
    public (long OffsetSeconds, string Abbreviation) At(long epochSeconds)
    {
        int index = Array.BinarySearch(this.changes, epochSeconds);
        int passed = index >= 0 ? index + 1 : ~index;
        if (passed == this.changes.Length && this.closing is not null)
        {
            return this.closing.At(Math.Clamp(epochSeconds, EarliestSeconds, LatestSeconds));
        }

        LocalTimeType type = this.types[passed == 0 ? this.TypeBeforeTheFirstChange() : this.changeTypes[passed - 1]];
        return (type.OffsetSeconds, type.Abbreviation);
    }

    /// <summary>
    /// Go's choice: type 0 when no change uses it; else, when the first change is to daylight time, the last standard type
    /// listed before that one; else the first standard type; else type 0.
    /// </summary>
    private int TypeBeforeTheFirstChange()
    {
        if (!this.changeTypes.Contains((byte)0))
        {
            return 0;
        }

        return this.types[this.changeTypes[0]].IsDaylight && this.LastStandardTypeBefore(this.changeTypes[0]) is >= 0 and int before
            ? before
            : Math.Max(0, Array.FindIndex(this.types, type => !type.IsDaylight));
    }

    private int LastStandardTypeBefore(int type) => Array.FindLastIndex(this.types, Math.Max(0, type - 1), type, earlier => !earlier.IsDaylight);

    private static MillerTzifZone? ParseBlock(ReadOnlySpan<byte> data, Counts counts, int timeLength)
    {
        long length = counts.BlockLength(timeLength);
        if (length > data.Length || counts.Types == 0)
        {
            return null;
        }

        int count = (int)counts.Times;
        ReadOnlySpan<byte> times = data.Slice(HeaderLength, count * timeLength);
        byte[] changeTypes = data.Slice(HeaderLength + times.Length, count).ToArray();
        ReadOnlySpan<byte> records = data.Slice(HeaderLength + times.Length + count, (int)counts.Types * LocalTimeTypeLength);
        ReadOnlySpan<byte> names = data.Slice(HeaderLength + times.Length + count + records.Length, (int)counts.NameBytes);
        if (ReadTypes(records, names) is not { } types || Array.Exists(changeTypes, type => type >= types.Length))
        {
            return null;
        }

        // Only a file of version 2 or later has a closing string, on a line of its own.
        ReadOnlySpan<byte> footer = timeLength == 4 ? [] : data[(int)length..];
        return new MillerTzifZone(ReadTimes(times, timeLength), changeTypes, types, ClosingZone(footer));
    }

    private static long[] ReadTimes(ReadOnlySpan<byte> times, int timeLength)
    {
        long[] changes = new long[times.Length / timeLength];
        for (int change = 0; change < changes.Length; change++)
        {
            ReadOnlySpan<byte> at = times[(change * timeLength)..];
            changes[change] = timeLength == 4 ? BinaryPrimitives.ReadInt32BigEndian(at) : BinaryPrimitives.ReadInt64BigEndian(at);
        }

        return changes;
    }

    private static LocalTimeType[]? ReadTypes(ReadOnlySpan<byte> records, ReadOnlySpan<byte> names)
    {
        // A change names its type in one byte, so no more than 256 can be used.
        LocalTimeType[] types = new LocalTimeType[Math.Min(records.Length / LocalTimeTypeLength, 256)];
        for (int index = 0; index < types.Length; index++)
        {
            if (ReadType(records.Slice(index * LocalTimeTypeLength, LocalTimeTypeLength), names) is not { } type)
            {
                return null;
            }

            types[index] = type;
        }

        return types;
    }

    private static LocalTimeType? ReadType(ReadOnlySpan<byte> record, ReadOnlySpan<byte> names)
    {
        int offset = BinaryPrimitives.ReadInt32BigEndian(record);
        if (offset is < -LargestOffsetSeconds or > LargestOffsetSeconds || record[5] >= names.Length)
        {
            return null;
        }

        ReadOnlySpan<byte> name = names[record[5]..];
        int end = name.IndexOf((byte)0);
        return new LocalTimeType(offset, record[4] != 0, Encoding.ASCII.GetString(end < 0 ? name : name[..end]));
    }

    private static MillerPosixZone? ClosingZone(ReadOnlySpan<byte> footer)
    {
        if (footer.Length < 2 || footer[0] != (byte)'\n')
        {
            return null;
        }

        int end = footer[1..].IndexOf((byte)'\n');
        return end < 0 ? null : MillerPosixZone.Parse(Encoding.ASCII.GetString(footer.Slice(1, end)));
    }

    private static Counts? ReadCounts(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderLength || !data.StartsWith("TZif"u8))
        {
            return null;
        }

        return new Counts(Count(data, 20), Count(data, 24), Count(data, 28), Count(data, 32), Count(data, 36), Count(data, 40));
    }

    private static long Count(ReadOnlySpan<byte> header, int at) => BinaryPrimitives.ReadUInt32BigEndian(header[at..]);

    private readonly record struct LocalTimeType(int OffsetSeconds, bool IsDaylight, string Abbreviation);

    /// <summary>The six counts of a TZif header.</summary>
    private readonly record struct Counts(long UtIndicators, long StandardIndicators, long LeapSeconds, long Times, long Types, long NameBytes)
    {
        /// <summary>The length of the header and its data, whose times take <paramref name="timeLength"/> bytes each.</summary>
        public long BlockLength(int timeLength) =>
            HeaderLength + (this.Times * (timeLength + 1)) + (this.Types * LocalTimeTypeLength) + this.NameBytes
            + (this.LeapSeconds * (timeLength + 4)) + this.StandardIndicators + this.UtIndicators;
    }
}
