using System.Text;

namespace Snip.Csvkit.In2csv.UnitTests.Dbf;

/// <summary>Builds dBASE files by hand: the 32-byte header, 32-byte field descriptors, a <c>\r</c>, the records and <c>0x1A</c>.</summary>
internal static class DbfFixture
{
    /// <summary>
    /// A cp1252 table (language driver 3) of NAME C(10), AGE N(3), BORN D, PAID L and RATE F(6): Alice, a deleted
    /// record, and Zoé with a blank date and rate.
    /// </summary>
    internal static byte[] People { get; } = Table(
        0x03,
        0x03,
        [("NAME", 'C', 10, 0), ("AGE", 'N', 3, 0), ("BORN", 'D', 8, 0), ("PAID", 'L', 1, 0), ("RATE", 'F', 6, 2)],
        [" Alice      3019900115T  1.50", "*Gone       0119991231F  0.00", " Zo\u00e9         4        F      "]);

    /// <summary>The CSV of <see cref="People"/>.</summary>
    internal const string PeopleCsv = "NAME,AGE,BORN,PAID,RATE\nAlice,30,1990-01-15,True,1.5\nZo\u00e9,4,,False,\n";

    /// <summary>A table: the version and language driver bytes, the fields (name, type, length, decimal count) and each record's text in Latin-1, its first character the deletion flag.</summary>
    internal static byte[] Table(byte version, byte languageDriver, (string Name, char Type, int Length, int Decimals)[] fields, string[] records) =>
        Table(version, languageDriver, fields, records.Select(record => Encoding.Latin1.GetBytes(record)).ToArray());

    /// <summary>A table whose records are given as bytes.</summary>
    internal static byte[] Table(byte version, byte languageDriver, (string Name, char Type, int Length, int Decimals)[] fields, byte[][] records)
    {
        List<byte> bytes = [.. Header(version, languageDriver, fields.Length, records.Length, 1 + fields.Sum(field => field.Length % 256 + (field.Type == 'C' ? field.Decimals * 256 : 0)))];
        foreach ((string name, char type, int length, int decimals) in fields)
        {
            bytes.AddRange(Field(name, type, length, decimals));
        }

        bytes.Add((byte)'\r');
        foreach (byte[] record in records)
        {
            bytes.AddRange(record);
        }

        bytes.Add(0x1A);
        return [.. bytes];
    }

    /// <summary>The 32-byte header.</summary>
    internal static byte[] Header(byte version, byte languageDriver, int fieldCount, int recordCount, int recordLength)
    {
        byte[] header = new byte[32];
        header[0] = version;
        header[1] = 124;
        header[2] = 1;
        header[3] = 2;
        BitConverter.TryWriteBytes(header.AsSpan(4), recordCount);
        BitConverter.TryWriteBytes(header.AsSpan(8), (ushort)(32 + (32 * fieldCount) + 1));
        BitConverter.TryWriteBytes(header.AsSpan(10), (ushort)recordLength);
        header[29] = languageDriver;
        return header;
    }

    /// <summary>A 32-byte field descriptor.</summary>
    internal static byte[] Field(string name, char type, int length, int decimals)
    {
        byte[] field = new byte[32];
        Encoding.Latin1.GetBytes(name).CopyTo(field, 0);
        field[11] = (byte)type;
        field[16] = (byte)length;
        field[17] = (byte)decimals;
        return field;
    }
}
