using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Miller;

/// <summary>
/// Reads a zone's abbreviations from the bytes of its file in the tz database (TZif, RFC 8536, version 2 or later): from the
/// listed changes, and after the last of them from the file's closing POSIX <c>TZ</c> string.
/// </summary>
internal static class MillerTzifAbbreviations
{
    private const int HeaderLength = 44;

    private const int LocalTimeTypeLength = 6;

    /// <summary>Gives the abbreviation the zone has at an instant.</summary>
    /// <param name="file">The file's bytes.</param>
    /// <param name="epochSeconds">The instant, in seconds since the epoch.</param>
    /// <param name="offsetSeconds">The zone's offset at that instant, which chooses between the closing string's two names.</param>
    /// <returns>The abbreviation, or <see langword="null"/> when the bytes are no such file or do not tell.</returns>
    public static string? Find(ReadOnlySpan<byte> file, long epochSeconds, long offsetSeconds)
    {
        if (ReadCounts(file) is not { } first)
        {
            return null;
        }

        ReadOnlySpan<byte> second = Skip(file, first.BlockLength(4));
        return ReadCounts(second) is { } counts && counts.BlockLength(8) <= second.Length
            ? NameAt(second[HeaderLength..], counts, epochSeconds, offsetSeconds)
            : null;
    }

    /// <summary>The name at an instant, from the version 2 data and the closing string after it.</summary>
    private static string? NameAt(ReadOnlySpan<byte> block, Counts counts, long epochSeconds, long offsetSeconds)
    {
        int changes = 0;
        while (changes < counts.Times && BinaryPrimitives.ReadInt64BigEndian(block[(changes * 8)..]) <= epochSeconds)
        {
            changes++;
        }

        return changes == counts.Times && changes > 0
            ? FromClosingString(block[((int)counts.BlockLength(8) - HeaderLength)..], offsetSeconds)
            : ListedName(block, counts, changes);
    }

    /// <summary>The name of the type in force after <paramref name="changes"/> changes; before the first, type 0.</summary>
    private static string? ListedName(ReadOnlySpan<byte> block, Counts counts, int changes)
    {
        int type = changes == 0 ? 0 : block[((int)counts.Times * 8) + changes - 1];
        if (type >= counts.Types)
        {
            return null;
        }

        int types = (int)counts.Times * 9;
        ReadOnlySpan<byte> names = block.Slice(types + ((int)counts.Types * LocalTimeTypeLength), (int)counts.NameBytes);
        int start = block[types + (type * LocalTimeTypeLength) + 5];
        int end = start < names.Length ? names[start..].IndexOf((byte)0) : -1;
        return end < 0 ? null : Encoding.ASCII.GetString(names.Slice(start, end));
    }

    private static string? FromClosingString(ReadOnlySpan<byte> footer, long offsetSeconds)
    {
        Match match = PosixZone.Match(Encoding.ASCII.GetString(footer).Trim('\n'));
        if (!match.Success)
        {
            return null;
        }

        long standard = OffsetOf(match.Groups["standardOffset"].Value);
        if (offsetSeconds == standard)
        {
            return match.Groups["standard"].Value.Trim('<', '>');
        }

        Group daylightOffset = match.Groups["daylightOffset"];
        long daylight = daylightOffset.Success ? OffsetOf(daylightOffset.Value) : standard + 3600;
        return match.Groups["daylight"].Success && offsetSeconds == daylight ? match.Groups["daylight"].Value.Trim('<', '>') : null;
    }

    /// <summary>A POSIX offset counts west of Greenwich, so <c>-5:30</c> is 19800 seconds east of it.</summary>
    private static long OffsetOf(string posix)
    {
        string[] parts = posix.TrimStart('+', '-').Split(':');
        long seconds = 0;
        for (int index = 0; index < 3; index++)
        {
            seconds = (seconds * 60) + (index < parts.Length ? long.Parse(parts[index], CultureInfo.InvariantCulture) : 0);
        }

        return posix.StartsWith('-') ? seconds : -seconds;
    }

    private static ReadOnlySpan<byte> Skip(ReadOnlySpan<byte> file, long length) => file[(int)Math.Min(length, file.Length)..];

    private static Counts? ReadCounts(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderLength || !data.StartsWith("TZif"u8) || data[4] < '2')
        {
            return null;
        }

        return new Counts(Count(data, 20), Count(data, 24), Count(data, 28), Count(data, 32), Count(data, 36), Count(data, 40));
    }

    private static long Count(ReadOnlySpan<byte> header, int at) => BinaryPrimitives.ReadUInt32BigEndian(header[at..]);

    private static readonly Regex PosixZone = new(@"^(?<standard><[^>]+>|[A-Za-z]+)(?<standardOffset>[+-]?\d{1,3}(:\d\d){0,2})((?<daylight><[^>]+>|[A-Za-z]+)(?<daylightOffset>[+-]?\d{1,3}(:\d\d){0,2})?(,.*)?)?$", RegexOptions.CultureInvariant);

    /// <summary>The six counts of a TZif header.</summary>
    private readonly record struct Counts(long UtIndicators, long StandardIndicators, long LeapSeconds, long Times, long Types, long NameBytes)
    {
        /// <summary>The length of the header and its data, whose times take <paramref name="timeLength"/> bytes each.</summary>
        public long BlockLength(int timeLength) =>
            HeaderLength + (this.Times * (timeLength + 1)) + (this.Types * LocalTimeTypeLength) + this.NameBytes
            + (this.LeapSeconds * (timeLength + 4)) + this.StandardIndicators + this.UtIndicators;
    }
}
