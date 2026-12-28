using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Snip.Gdu.Storage.Badger;

/// <summary>
/// A log of badger's: a <c>.mem</c> file, which holds what is not yet in a table, or a <c>.vlog</c> file, which holds large
/// values. 20 bytes of header, then entries, each with a CRC-32C.
/// </summary>
internal static class BadgerLog
{
    /// <summary>The length of a log's header: the key that encrypted it, 0 for none, and a random vector.</summary>
    public const int HeaderLength = 20;

    private const uint LongestKey = 1 << 16;

    /// <summary>A header for a log that is not encrypted.</summary>
    public static byte[] Header()
    {
        byte[] header = new byte[HeaderLength];
        RandomNumberGenerator.Fill(header.AsSpan(8));
        return header;
    }

    /// <summary>Encodes one entry.</summary>
    public static byte[] Encode(ReadOnlySpan<byte> key, byte meta, ReadOnlySpan<byte> value)
    {
        List<byte> entry = new(key.Length + value.Length + 24) { meta, 0 };
        ProtoMessage.WriteVarint(entry, (ulong)key.Length);
        ProtoMessage.WriteVarint(entry, (ulong)value.Length);
        ProtoMessage.WriteVarint(entry, 0); // never expires
        entry.AddRange(key);
        entry.AddRange(value);
        byte[] bytes = new byte[entry.Count + sizeof(uint)];
        entry.CopyTo(bytes);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(entry.Count), ByteReading.Crc32C(bytes.AsSpan(0, entry.Count)));
        return bytes;
    }

    /// <summary>
    /// Reads the entry at an offset. A log ends at the first one that is cut short, has no key or a wrong checksum: that is how badger
    /// finds the end of what was written.
    /// </summary>
    /// <param name="log">The log, or a part of it that starts with an entry.</param>
    /// <param name="offset">Where the entry starts; moved past it.</param>
    /// <param name="entry">The entry.</param>
    /// <returns><see langword="false"/> at the end of the log.</returns>
    public static bool TryReadEntry(ReadOnlyMemory<byte> log, ref int offset, out BadgerEntry entry)
    {
        entry = default;
        ReadOnlySpan<byte> data = log.Span;
        int at = offset + 2;
        if (at > data.Length || !TryReadLengths(data, ref at, out int keyLength, out int valueLength))
        {
            return false;
        }

        int end = at + keyLength + valueLength;
        if (BinaryPrimitives.ReadUInt32BigEndian(data[end..]) != ByteReading.Crc32C(data[offset..end]))
        {
            return false;
        }

        entry = new BadgerEntry(log.Slice(at, keyLength), data[offset], log.Slice(at + keyLength, valueLength));
        offset = end + sizeof(uint);
        return true;
    }

    /// <summary>The entries of a <c>.mem</c> file that count: those outside a transaction, and those of each transaction that was ended.</summary>
    /// <exception cref="BadgerCorruptException">The file is encrypted.</exception>
    public static IEnumerable<BadgerEntry> Replay(ReadOnlyMemory<byte> log)
    {
        CheckNotEncrypted(log);
        List<BadgerEntry> pending = [];
        int offset = HeaderLength;
        while (TryReadEntry(log, ref offset, out BadgerEntry entry))
        {
            if (Accept(entry, pending) is not IReadOnlyList<BadgerEntry> committed)
            {
                yield break;
            }

            foreach (BadgerEntry counted in committed)
            {
                yield return counted;
            }
        }
    }

    // The entries that count now that this one is read, or null where badger stops: at an entry that breaks a transaction.
    private static IReadOnlyList<BadgerEntry>? Accept(BadgerEntry entry, List<BadgerEntry> pending)
    {
        if ((entry.Meta & BadgerEntry.InTransaction) != 0)
        {
            return Hold(entry, pending);
        }

        if ((entry.Meta & BadgerEntry.EndsTransaction) != 0)
        {
            return Commit(entry, pending);
        }

        return pending.Count == 0 ? [entry] : null;
    }

    private static BadgerEntry[]? Hold(BadgerEntry entry, List<BadgerEntry> pending)
    {
        if (pending.Count > 0 && VersionOf(pending[0]) != VersionOf(entry))
        {
            return null;
        }

        pending.Add(entry);
        return [];
    }

    private static BadgerEntry[]? Commit(BadgerEntry end, List<BadgerEntry> pending)
    {
        if (!Ends(end, pending))
        {
            return null;
        }

        BadgerEntry[] committed = [.. pending];
        pending.Clear();
        return committed;
    }

    /// <summary>The version at the end of an entry's key; badger counts it down from the highest number.</summary>
    public static ulong VersionOf(BadgerEntry entry) => entry.Key.Length > BadgerEntry.VersionLength
        ? ulong.MaxValue - BinaryPrimitives.ReadUInt64BigEndian(entry.Key.Span[^BadgerEntry.VersionLength..])
        : throw new BadgerCorruptException("a key is too short to have a version");

    private static void CheckNotEncrypted(ReadOnlyMemory<byte> log)
    {
        if (log.Length >= sizeof(ulong) && BinaryPrimitives.ReadUInt64BigEndian(log.Span) != 0)
        {
            throw new BadgerCorruptException("a log is encrypted");
        }
    }

    private static bool Ends(BadgerEntry end, List<BadgerEntry> pending) =>
        pending.Count > 0 && ulong.TryParse(Encoding.ASCII.GetString(end.Value.Span), NumberStyles.None, CultureInfo.InvariantCulture, out ulong version)
        && version == VersionOf(pending[0]);

    // The lengths of the key and value, and past the expiry time; false when the entry cannot be whole.
    private static bool TryReadLengths(ReadOnlySpan<byte> data, ref int at, out int keyLength, out int valueLength)
    {
        keyLength = valueLength = 0;
        if (!TryReadNumbers(data, ref at, out ulong key, out ulong value) || !Fits(key, value, data.Length - at - sizeof(uint)))
        {
            return false;
        }

        (keyLength, valueLength) = ((int)key, (int)value);
        return true;
    }

    // The lengths of the key and value, then the expiry time.
    private static bool TryReadNumbers(ReadOnlySpan<byte> data, ref int at, out ulong key, out ulong value)
    {
        value = 0;
        return ByteReading.TryReadVarint(data, ref at, out key) && ByteReading.TryReadVarint(data, ref at, out value)
            && ByteReading.TryReadVarint(data, ref at, out _);
    }

    private static bool Fits(ulong key, ulong value, long left) =>
        key is > 0 and <= LongestKey && value <= int.MaxValue && (long)key + (long)value <= left;
}
