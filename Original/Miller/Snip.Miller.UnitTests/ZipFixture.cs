using System.Buffers.Binary;
using System.Text;

namespace Snip.Miller;

/// <summary>Builds the bytes of a zip, stored entries as Go's <c>zoneinfo.zip</c> has them, with no checksums, which the reader does not check.</summary>
internal static class ZipFixture
{
    /// <summary>Builds a zip.</summary>
    /// <param name="entries">Each entry's name and data.</param>
    /// <returns>The bytes.</returns>
    public static byte[] Stored(params (string Name, byte[] Data)[] entries)
    {
        using MemoryStream zip = new();
        using MemoryStream directory = new();
        foreach ((string name, byte[] data) in entries)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(name);
            byte[] local = new byte[30];
            BinaryPrimitives.WriteUInt32LittleEndian(local, 0x04034b50);
            BinaryPrimitives.WriteUInt16LittleEndian(local.AsSpan(26), (ushort)bytes.Length);
            byte[] central = new byte[46];
            BinaryPrimitives.WriteUInt32LittleEndian(central, 0x02014b50);
            BinaryPrimitives.WriteUInt32LittleEndian(central.AsSpan(24), (uint)data.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(central.AsSpan(28), (ushort)bytes.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(central.AsSpan(42), (uint)zip.Length);
            directory.Write(central);
            directory.Write(bytes);
            zip.Write(local);
            zip.Write(bytes);
            zip.Write(data);
        }

        byte[] end = new byte[22];
        BinaryPrimitives.WriteUInt32LittleEndian(end, 0x06054b50);
        BinaryPrimitives.WriteUInt16LittleEndian(end.AsSpan(10), (ushort)entries.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(end.AsSpan(12), (uint)directory.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(end.AsSpan(16), (uint)zip.Length);
        zip.Write(directory.ToArray());
        zip.Write(end);
        return zip.ToArray();
    }
}
