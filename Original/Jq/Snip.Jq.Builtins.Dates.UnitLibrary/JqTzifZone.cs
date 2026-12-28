using System.Buffers.Binary;
using System.Text;

namespace Snip.Jq.Builtins.Dates;

/// <summary>
/// A zone read from the bytes of a tz database file (TZif, RFC 8536), answering as jq-1.8.2's Linux build does with
/// hand-made files: before the first change, or without any, the first type that is not daylight saving time; from the
/// last change on, the file's closing <c>TZ</c> string. Leap seconds are not applied. The bytes are untrusted: every
/// count is checked against the file's length before anything is read or allocated.
/// </summary>
internal sealed class JqTzifZone : JqUnixZone
{
    private const int HeaderLength = 44;

    private const int LocalTimeTypeLength = 6;

    /// <summary>A change names its type in one byte, so no file has a use for more types.</summary>
    private const int MostTypes = 256;

    /// <summary>The longest block of abbreviations taken; the tz database's are some tens of bytes.</summary>
    private const int LongestNames = 4096;

    /// <summary>No offset from UTC is taken beyond a week, the most a <c>TZ</c> string can say.</summary>
    private const int LargestOffsetSeconds = 7 * 24 * 3600;

    private readonly long[] changes;

    private readonly byte[] changeTypes;

    private readonly JqZoneMoment[] types;

    private readonly JqUnixZone? closing;

    private readonly int firstType;

    private readonly JqZoneMoment standard;

    private readonly JqZoneMoment daylight;

    private JqTzifZone(long[] changes, byte[] changeTypes, JqZoneMoment[] types, JqUnixZone? closing)
    {
        this.changes = changes;
        this.changeTypes = changeTypes;
        this.types = types;
        this.closing = changes.Length == 0 ? null : closing;
        firstType = Math.Max(0, Array.FindIndex(types, type => !type.IsDaylightSaving));
        standard = LastUsed(isDaylightSaving: false) ?? types[0];
        daylight = LastUsed(isDaylightSaving: true) ?? standard;
    }

    /// <inheritdoc/>
    public override string StandardName => standard.Abbreviation;

    /// <inheritdoc/>
    public override string DaylightName => daylight.Abbreviation;

    /// <inheritdoc/>
    public override long StandardOffsetSeconds => standard.OffsetSeconds;

    /// <summary>Reads a file of version 1, or of version 2 or later from its 64-bit data.</summary>
    /// <param name="file">The file's bytes.</param>
    /// <param name="readClosing">Reads the closing <c>TZ</c> string as the platform's C library does.</param>
    /// <returns>The zone, or <see langword="null"/> when the bytes are no such file.</returns>
    public static JqTzifZone? Parse(ReadOnlySpan<byte> file, Func<string, JqUnixZone?> readClosing)
    {
        if (ReadCounts(file) is not { } first)
        {
            return null;
        }

        if (file[4] == 0)
        {
            return ParseBlock(file, first, timeLength: 4, readClosing);
        }

        ReadOnlySpan<byte> second = file[(int)Math.Min(first.BlockLength(4), file.Length)..];
        return ReadCounts(second) is { } counts ? ParseBlock(second, counts, timeLength: 8, readClosing) : null;
    }

    /// <inheritdoc/>
    public override JqZoneMoment At(long seconds)
    {
        int found = Array.BinarySearch(changes, seconds);
        int passed = found >= 0 ? found + 1 : ~found;
        if (passed == changes.Length && closing is not null)
        {
            return closing.At(seconds);
        }

        return types[passed == 0 ? firstType : changeTypes[passed - 1]];
    }

    /// <summary>What <c>tzname</c> and <c>timezone</c> keep: the last type of a kind that a change leads to, or else one listed.</summary>
    private JqZoneMoment? LastUsed(bool isDaylightSaving)
    {
        JqZoneMoment? last = null;
        foreach (JqZoneMoment type in types.Concat(changeTypes.Select(index => types[index])))
        {
            last = type.IsDaylightSaving == isDaylightSaving ? type : last;
        }

        return last;
    }

    private static JqTzifZone? ParseBlock(ReadOnlySpan<byte> data, Counts counts, int timeLength, Func<string, JqUnixZone?> readClosing)
    {
        long length = counts.BlockLength(timeLength);
        if (length > data.Length || !counts.HasUsableTypes())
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
        return new JqTzifZone(ReadTimes(times, timeLength), changeTypes, types, Closing(footer, readClosing));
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

    private static JqZoneMoment[]? ReadTypes(ReadOnlySpan<byte> records, ReadOnlySpan<byte> names)
    {
        JqZoneMoment[] types = new JqZoneMoment[records.Length / LocalTimeTypeLength];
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

    private static JqZoneMoment? ReadType(ReadOnlySpan<byte> record, ReadOnlySpan<byte> names)
    {
        int offset = BinaryPrimitives.ReadInt32BigEndian(record);
        if (offset is < -LargestOffsetSeconds or > LargestOffsetSeconds || record[5] >= names.Length)
        {
            return null;
        }

        ReadOnlySpan<byte> name = names[record[5]..];
        int end = name.IndexOf((byte)0);
        return new JqZoneMoment(offset, record[4] != 0, Encoding.ASCII.GetString(end < 0 ? name : name[..end]));
    }
    private static JqUnixZone? Closing(ReadOnlySpan<byte> footer, Func<string, JqUnixZone?> readClosing)
    {
        if (footer.Length < 2 || footer[0] != (byte)'\n')
        {
            return null;
        }

        int end = footer[1..].IndexOf((byte)'\n');
        return end <= 0 ? null : readClosing(Encoding.ASCII.GetString(footer.Slice(1, end)));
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

    /// <summary>The six counts of a TZif header.</summary>
    private readonly record struct Counts(long UtIndicators, long StandardIndicators, long LeapSeconds, long Times, long Types, long NameBytes)
    {
        /// <summary>The length of the header and its data, whose times take <paramref name="timeLength"/> bytes each.</summary>
        public long BlockLength(int timeLength) =>
            HeaderLength + (Times * (timeLength + 1)) + (Types * LocalTimeTypeLength) + NameBytes
            + (LeapSeconds * (timeLength + 4)) + StandardIndicators + UtIndicators;

        /// <summary>Whether there is a type, and neither types nor names are more than are taken.</summary>
        public bool HasUsableTypes() => Types is > 0 and <= MostTypes && NameBytes <= LongestNames;
    }
}
