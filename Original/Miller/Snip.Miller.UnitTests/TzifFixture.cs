using System.Buffers.Binary;
using System.Text;

namespace Snip.Miller;

/// <summary>Builds the bytes of a tz database file (TZif, RFC 8536) with an empty version 1 block, as <c>zic -b slim</c> writes it.</summary>
internal static class TzifFixture
{
    /// <summary>Gets a zone like Asia/Kolkata in shape: local mean time (<c>LMT</c>) until instant 100, then <c>IST</c>.</summary>
    public static byte[] Kolkata { get; } = Build([(100, 1)], [(21_208, 0), (19_800, 4)], "LMT\0IST\0", "IST-5:30");

    /// <summary>Builds a file.</summary>
    /// <param name="changes">Each change's instant and the index of the type in force from it.</param>
    /// <param name="types">Each type's offset and the index of its name in <paramref name="names"/>.</param>
    /// <param name="names">The names, each ended by a NUL.</param>
    /// <param name="closing">The POSIX <c>TZ</c> string for instants after the last change.</param>
    /// <param name="daylight">Each type's daylight flag; without it none is daylight time.</param>
    /// <returns>The bytes.</returns>
    public static byte[] Build((long At, byte Type)[] changes, (int Offset, byte Name)[] types, string names, string closing, byte[]? daylight = null)
    {
        using MemoryStream file = new();
        WriteHeader(file, 0, 0, 0);
        WriteHeader(file, changes.Length, types.Length, names.Length);
        byte[] number = new byte[8];
        foreach ((long at, _) in changes)
        {
            BinaryPrimitives.WriteInt64BigEndian(number, at);
            file.Write(number);
        }

        foreach ((_, byte type) in changes)
        {
            file.WriteByte(type);
        }

        int type0 = 0;
        foreach ((int offset, byte name) in types)
        {
            BinaryPrimitives.WriteInt32BigEndian(number, offset);
            file.Write(number.AsSpan(0, 4));
            file.WriteByte(daylight?[type0++] ?? 0);
            file.WriteByte(name);
        }

        file.Write(Encoding.ASCII.GetBytes(names + "\n" + closing + "\n"));
        return file.ToArray();
    }

    private static void WriteHeader(MemoryStream file, int times, int types, int nameBytes)
    {
        byte[] header = new byte[44];
        "TZif2"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(32), times);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(36), types);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(40), nameBytes);
        file.Write(header);
    }
}
