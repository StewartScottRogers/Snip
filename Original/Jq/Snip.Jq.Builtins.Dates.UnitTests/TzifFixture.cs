using System.Buffers.Binary;
using System.Text;

namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>Makes the bytes of a tz database file (TZif, RFC 8536).</summary>
internal static class TzifFixture
{
    /// <summary>A file with a version 1 block and, unless the version is 0, the same again in 64 bits and a closing string.</summary>
    public static byte[] Make(
        (long At, byte Type)[] changes,
        (int Offset, bool IsDaylightSaving, int Name)[] types,
        string names,
        string closing = "",
        byte version = (byte)'2')
    {
        MemoryStream file = new();
        WriteBlock(file, version, changes, types, names, timeLength: 4);
        if (version != 0)
        {
            WriteBlock(file, version, changes, types, names, timeLength: 8);
            file.Write(Encoding.ASCII.GetBytes("\n" + closing + "\n"));
        }

        return file.ToArray();
    }

    /// <summary>New York's first change and its rules of today: <c>LMT</c>, then <c>EST</c> and <c>EDT</c>.</summary>
    public static byte[] NewYork() => Make(
        [(-2_717_650_800, 2)],
        [(-17762, false, 0), (-14400, true, 4), (-18000, false, 8)],
        "LMT\0EDT\0EST\0",
        "EST5EDT,M3.2.0,M11.1.0");

    /// <summary>A source that knows the files given, and no other.</summary>
    public static JqZoneSource Source(string? folderVariable, params (string Path, byte[] File)[] files) =>
        new(path => files.Where(file => file.Path == path).Select(file => file.File).FirstOrDefault(), folderVariable);

    private static void WriteBlock(
        Stream file, byte version, (long At, byte Type)[] changes, (int Offset, bool IsDaylightSaving, int Name)[] types, string names, int timeLength)
    {
        byte[] header = new byte[44];
        "TZif"u8.CopyTo(header);
        header[4] = version;
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(32), changes.Length);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(36), types.Length);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(40), names.Length);
        file.Write(header);
        foreach ((long at, _) in changes)
        {
            byte[] time = new byte[8];
            BinaryPrimitives.WriteInt64BigEndian(time, at);
            file.Write(time.AsSpan(8 - timeLength));
        }

        file.Write([.. changes.Select(change => change.Type)]);
        foreach ((int offset, bool isDaylightSaving, int name) in types)
        {
            byte[] type = new byte[6];
            BinaryPrimitives.WriteInt32BigEndian(type, offset);
            type[4] = isDaylightSaving ? (byte)1 : (byte)0;
            type[5] = (byte)name;
            file.Write(type);
        }

        file.Write(Encoding.ASCII.GetBytes(names));
    }
}
