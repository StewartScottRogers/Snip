using System.Globalization;
using System.Text;

namespace Snip.Gdu.Scanner.Archives;

/// <summary>
/// The PAX records before a tar entry, which replace what its header says: a path, size or time that does not fit there,
/// and the real path and size of a file with holes. They are read and refused as Go's <c>archive/tar</c> does.
/// </summary>
internal sealed class PaxRecords
{
    private const string SparseOffset = "GNU.sparse.offset";
    private const string SparseLength = "GNU.sparse.numbytes";
    private const int ShortestRecord = 5;

    private static readonly HashSet<string> TextKeys = ["path", "linkpath", "uname", "gname"];
    private static readonly HashSet<string> SparseVersions = ["0.0", "0.1", "1.0"];

    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);
    private int _sparseMapValues;

    private PaxRecords()
    {
    }

    /// <summary>Gets the entry's path, or <see langword="null"/> when the header's holds.</summary>
    public string? Path => Value("path");

    /// <summary>Gets the size of the entry's data, or <see langword="null"/> when the header's holds.</summary>
    public long? Size => Number("size");

    /// <summary>Gets the entry's modification time, or <see langword="null"/> when the header's holds.</summary>
    public DateTimeOffset? ModificationTime => Time("mtime");

    /// <summary>Gets a value indicating whether the entry is a file with holes, in one of GNU tar's PAX formats (0.0, 0.1 or 1.0).</summary>
    public bool IsSparse
    {
        get
        {
            string version = $"{Value("GNU.sparse.major")}.{Value("GNU.sparse.minor")}";
            return version == "." ? _sparseMapValues > 0 || Value("GNU.sparse.map") is not null : SparseVersions.Contains(version);
        }
    }

    /// <summary>Gets the path of a file with holes, whose header names a placeholder.</summary>
    public string? SparsePath => Value("GNU.sparse.name");

    /// <summary>Gets the size of a file with holes, holes included.</summary>
    public long? SparseSize => Number("GNU.sparse.size") ?? Number("GNU.sparse.realsize");

    /// <summary>Reads records, each <c>length key=value</c> and a line feed.</summary>
    /// <param name="bytes">The records.</param>
    /// <exception cref="UnreadableArchiveException">A record is malformed.</exception>
    public static PaxRecords Parse(ReadOnlySpan<byte> bytes)
    {
        PaxRecords records = new();
        while (!bytes.IsEmpty)
        {
            ReadOnlySpan<byte> record = TakeRecord(ref bytes);
            int equals = record.IndexOf((byte)'=');
            ThrowIf(equals <= 0);
            records.Add(Encoding.UTF8.GetString(record[..equals]), Encoding.UTF8.GetString(record[(equals + 1)..]));
        }

        return records;
    }

    /// <summary>Checks the records nothing here uses but Go reads as numbers.</summary>
    /// <exception cref="UnreadableArchiveException">One is not a number.</exception>
    public void CheckUnusedNumbers()
    {
        Number("uid");
        Number("gid");
        Time("atime");
        Time("ctime");
    }

    // Leaves the text between the record's length and its line feed. The length counts the whole record, itself included.
    private static ReadOnlySpan<byte> TakeRecord(ref ReadOnlySpan<byte> bytes)
    {
        int start = bytes.IndexOf((byte)' ') + 1;
        bool hasLength = long.TryParse(bytes[..Math.Max(start - 1, 0)], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long length);
        ThrowIf(!hasLength || length < ShortestRecord || length > bytes.Length || length <= start);
        int end = (int)length - 1;
        ThrowIf(bytes[end] != '\n');
        ReadOnlySpan<byte> record = bytes[start..end];
        bytes = bytes[(end + 1)..];
        return record;
    }

    private void Add(string key, string value)
    {
        ThrowIf((TextKeys.Contains(key) ? value : key).Contains('\0'));
        if (key != SparseOffset && key != SparseLength)
        {
            _values[key] = value;
            return;
        }

        // GNU's format 0.0 repeats the two keys in turn for each stretch of data.
        ThrowIf(key != (_sparseMapValues % 2 == 0 ? SparseOffset : SparseLength) || value.Contains(','));
        _sparseMapValues++;
    }

    // An empty value leaves the header's in place.
    private string? Value(string key) => _values.TryGetValue(key, out string? value) && value.Length > 0 ? value : null;

    private long? Number(string key) => Value(key) is string text ? ParseNumber(text) : null;

    // Decimal seconds since the Unix epoch; the fraction goes the way of the sign.
    private DateTimeOffset? Time(string key)
    {
        if (Value(key) is not string text)
        {
            return null;
        }

        int point = text.IndexOf('.');
        long seconds = ParseNumber(point < 0 ? text : text[..point]);
        string fraction = point < 0 ? string.Empty : text[(point + 1)..];
        ThrowIf(fraction.Any(digit => !char.IsAsciiDigit(digit)));
        long ticks = long.Parse(fraction.PadRight(7, '0')[..7], CultureInfo.InvariantCulture);
        return ArchiveTime.FromUnixSeconds(seconds, text[0] == '-' ? -ticks : ticks);
    }

    private static long ParseNumber(string text)
    {
        ThrowIf(!long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number));
        return number;
    }

    private static void ThrowIf(bool refused)
    {
        if (refused)
        {
            throw new UnreadableArchiveException("its PAX records are damaged");
        }
    }
}
