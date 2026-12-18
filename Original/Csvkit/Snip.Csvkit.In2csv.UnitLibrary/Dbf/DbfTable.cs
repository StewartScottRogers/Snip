using System.Buffers.Binary;
using System.Globalization;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.In2csv.Dbf;

/// <summary>
/// dbfread 2.0.7's <c>DBF(path, load=True, recfactory=...)</c> (<c>dbfread/dbf.py</c>) as agate-dbf 0.2.4's
/// <c>from_dbf</c> calls it: the 32-byte header, the field descriptors up to a <c>\r</c> or <c>\n</c>, their checks,
/// the memo file a memo field needs, then every record not marked deleted, as a row of values.
/// </summary>
internal sealed class DbfTable
{
    private const int HeaderSize = 32;
    private const int FieldDescriptorSize = 32;
    private static readonly string[] MemoExtensions = [".fpt", ".FPT", ".dbt", ".DBT"];

    private DbfTable(IReadOnlyList<string> fieldNames, IReadOnlyList<IReadOnlyList<object?>> records)
    {
        FieldNames = fieldNames;
        Records = records;
    }

    /// <summary>Gets the field names (<c>dbf.field_names</c>).</summary>
    public IReadOnlyList<string> FieldNames { get; }

    /// <summary>Gets the records' values (<c>dbf.records</c> through agate-dbf's <c>recfactory</c>).</summary>
    public IReadOnlyList<IReadOnlyList<object?>> Records { get; }

    /// <summary>Reads the table at <paramref name="path"/>.</summary>
    /// <param name="path">The table's path, which names its memo file.</param>
    /// <param name="bytes">The table's bytes.</param>
    /// <param name="readFile">Reads another file's bytes, or returns <see langword="null"/> when there is none.</param>
    /// <returns>The table.</returns>
    /// <exception cref="PythonException">What dbfread raises for a malformed table or a missing memo file.</exception>
    public static DbfTable Read(string path, byte[] bytes, Func<string, byte[]?> readFile)
    {
        DbfBytes file = new(bytes);
        byte[] header = DbfBytes.Exactly(file.Read(HeaderSize), HeaderSize);
        int databaseVersion = header[0];
        int headerLength = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(8));
        int recordLength = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(10));
        string encoding = DbfCodePages.Guess(header[29]);
        List<DbfField> fields = ReadFields(file, encoding);
        CheckFields(fields);
        DbfMemoFile? memoFile = OpenMemoFile(path, fields, databaseVersion, readFile);
        DbfFieldParser parser = new(encoding, databaseVersion, memoFile);
        return new DbfTable([.. fields.Select(field => field.Name)], ReadRecords(file, headerLength, recordLength, fields, parser));
    }

    /// <summary><c>_read_field_headers</c>: 32-byte descriptors until a <c>\r</c>, a <c>\n</c> or the end.</summary>
    private static List<DbfField> ReadFields(DbfBytes file, string encoding)
    {
        List<DbfField> fields = [];
        DbfFieldParser decoder = new(encoding, 0, null);
        while (true)
        {
            byte[] separator = file.Read(1);
            if (EndsTheFields(separator))
            {
                return fields;
            }

            fields.Add(ReadField(DbfBytes.Exactly([.. separator, .. file.Read(FieldDescriptorSize - 1)], FieldDescriptorSize), decoder));
        }
    }

    private static bool EndsTheFields(byte[] separator) => separator.Length == 0 || separator[0] == '\r' || separator[0] == '\n';

    /// <summary>A descriptor: the name up to its first NUL, the type, the length (a <c>C</c> field's decimal count its high byte).</summary>
    private static DbfField ReadField(byte[] descriptor, DbfFieldParser decoder)
    {
        char type = (char)descriptor[11];
        int length = descriptor[16] | (type == 'C' ? descriptor[17] << 8 : 0);
        int nameEnd = Array.IndexOf(descriptor, (byte)0, 0, 11);
        string name = decoder.DecodeText(descriptor[..(nameEnd < 0 ? 11 : nameEnd)]);
        return new DbfField(name, type, length);
    }

    /// <summary><c>_check_headers</c>: an <c>I</c> field is 4 bytes, an <c>L</c> field 1, and every type is known.</summary>
    private static void CheckFields(List<DbfField> fields)
    {
        foreach (DbfField field in fields)
        {
            if ((LengthError(field) ?? TypeError(field)) is string error)
            {
                throw new PythonException("ValueError", error);
            }
        }
    }

    private static string? LengthError(DbfField field) =>
        ExpectedLength(field.Type) is int expected && field.Length != expected
            ? string.Create(CultureInfo.InvariantCulture, $"Field type {field.Type} must have length {expected} (was {field.Length})")
            : null;

    private static int? ExpectedLength(char type) => type switch
    {
        'I' => 4,
        'L' => 1,
        _ => null,
    };

    private static string? TypeError(DbfField field) =>
        DbfFieldParser.SupportedTypes.Contains(field.Type, StringComparison.Ordinal) ? null : $"Unknown field type: {PythonStrings.Repr(field.Type.ToString())}";

    /// <summary>
    /// <c>_get_memofilename</c> and <c>_open_memofile</c>: with an <c>M</c>, <c>G</c>, <c>P</c> or <c>B</c> field, the
    /// table's name with <c>.fpt</c>, then <c>.dbt</c>, either case (dbfread globs case-insensitively); none is
    /// <c>MissingMemoFile</c>.
    /// </summary>
    private static DbfMemoFile? OpenMemoFile(string path, List<DbfField> fields, int databaseVersion, Func<string, byte[]?> readFile)
    {
        if (!fields.Any(field => "MGPB".Contains(field.Type, StringComparison.Ordinal)))
        {
            return null;
        }

        string stem = path[..^CsvkitInputFile.Extension(path).Length];
        foreach (string memoPath in MemoExtensions.Select(extension => stem + extension))
        {
            if (readFile(memoPath) is byte[] memo)
            {
                return DbfMemoFile.Open(memoPath, memo, databaseVersion);
            }
        }

        throw new PythonException("MissingMemoFile", $"missing memo file for {path}");
    }

    /// <summary><c>_iter_records(b' ')</c>: from the header's end, records marked <c>' '</c> until <c>0x1A</c> or the end.</summary>
    private static List<IReadOnlyList<object?>> ReadRecords(DbfBytes file, int headerLength, int recordLength, List<DbfField> fields, DbfFieldParser parser)
    {
        List<IReadOnlyList<object?>> records = [];
        file.Position = headerLength;
        while (true)
        {
            byte[] separator = file.Read(1);
            if (separator.Length == 0 || separator[0] == 0x1A)
            {
                return records;
            }

            if (separator[0] == ' ')
            {
                records.Add(ReadRecord(file, fields, parser));
            }
            else
            {
                file.Position += Math.Max(recordLength - 1, 0);
            }
        }
    }

    private static List<object?> ReadRecord(DbfBytes file, List<DbfField> fields, DbfFieldParser parser)
    {
        List<object?> values = [];
        foreach (DbfField field in fields)
        {
            values.Add(parser.Parse(field, file.Read(field.Length)));
        }

        return values;
    }
}
