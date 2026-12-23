using System.Globalization;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.Xls;

/// <summary>One BIFF record.</summary>
/// <param name="Code">The record's type.</param>
/// <param name="Length">The length its header claims.</param>
/// <param name="Data">Its data, shorter than claimed at the end of the file.</param>
internal readonly record struct XlsRecord(int Code, int Length, byte[] Data);

/// <summary>
/// Reads BIFF records as xlrd 2.0.2's <c>Book</c> does (<c>get2bytes</c>, <c>get_record_parts</c>,
/// <c>get_record_parts_conditional</c> and <c>getbof</c>, <c>book.py</c>), no more bytes in all than
/// <see cref="XlsLimits"/> allows.
/// </summary>
internal sealed class XlsRecordReader
{
    private const int GlobalsStream = 0x0005;
    private const int WorksheetStream = 0x0010;
    private const int WorkspaceStream = 0x0100;
    private const int ExcelFourWorkbookVersion = 45;

    private static readonly Dictionary<int, int> BofLengths = new() { [0x0809] = 8, [0x0409] = 6, [0x0209] = 6, [0x0009] = 4 };
    private static readonly Dictionary<int, int> OldVersions = new() { [0x04] = 40, [0x02] = 30, [0x00] = 21 };
    private static readonly Dictionary<int, int> ThirdPartyVersions = new() { [0x0000] = 21, [0x0007] = 21, [0x0200] = 21, [0x0300] = 30, [0x0400] = 40 };

    private readonly byte[] bytes;
    private long readable;

    /// <summary>Starts reading.</summary>
    /// <param name="bytes">The bytes that hold the workbook stream.</param>
    /// <param name="start">Where the stream starts in them.</param>
    /// <param name="limits">The bounds on what may be read.</param>
    public XlsRecordReader(byte[] bytes, int start, XlsLimits limits)
    {
        this.bytes = bytes;
        Start = start;
        Position = start;
        readable = ((long)bytes.Length * limits.ReadPasses) + limits.ReadAllowance;
    }

    /// <summary>Gets where the stream starts.</summary>
    public int Start { get; }

    /// <summary>Gets or sets the position of the next record.</summary>
    public long Position { get; set; }

    /// <summary>Whether a record's type is one of the four <c>BOF</c> types.</summary>
    /// <param name="code">The record's type.</param>
    /// <returns>Whether it opens a stream.</returns>
    public static bool IsBof(int code) => BofLengths.ContainsKey(code);

    /// <summary><c>get_record_parts</c>: the next record.</summary>
    /// <returns>The record.</returns>
    /// <exception cref="PythonException"><c>struct.error</c> at the end of the file.</exception>
    public XlsRecord Read()
    {
        ReadOnlySpan<byte> header = XlsBytes.Fields(bytes, Position, 4);
        int length = XlsBytes.UInt16(header[2..]);
        readable -= 4 + length;
        if (readable < 0)
        {
            throw XlsErrors.Memory("the xls file's records are read more often than snip allows");
        }

        XlsRecord record = new(XlsBytes.UInt16(header), length, XlsBytes.Slice(bytes, Position + 4, length).ToArray());
        Position += 4 + length;
        return record;
    }

    /// <summary><c>get_record_parts_conditional</c>: the next record when it has the type given; otherwise it stays unread.</summary>
    /// <param name="code">The type wanted.</param>
    /// <returns>The record's data, or <see langword="null"/>.</returns>
    public byte[]? ReadIf(int code) => XlsBytes.UInt16(XlsBytes.Fields(bytes, Position, 4)) == code ? Read().Data : null;

    /// <summary><c>getbof(XL_WORKBOOK_GLOBALS)</c>: the BIFF version of the workbook's <c>BOF</c> record, 80 for BIFF8.</summary>
    /// <returns>The version, 0 when it cannot be told.</returns>
    /// <exception cref="PythonException"><c>XLRDError</c> when there is no such record.</exception>
    public int ReadGlobalsBof() => ReadBof(GlobalsStream);

    /// <summary><c>getbof(XL_WORKSHEET)</c>, whose version xlrd ignores.</summary>
    /// <exception cref="PythonException"><c>XLRDError</c> when there is no worksheet's <c>BOF</c> record.</exception>
    public void ReadWorksheetBof() => ReadBof(WorksheetStream);

    private int ReadBof(int wantedStream)
    {
        long start = Position;
        (int opcode, int length) = ReadBofHeader(start);
        ReadOnlySpan<byte> data = XlsBytes.Slice(bytes, start + 4, length);
        if (data.Length < length)
        {
            throw BofError("Incomplete BOF record[2]; met end of file");
        }

        Position = start + 4 + length;
        Span<byte> fields = stackalloc byte[Math.Max(length, 8)];
        fields.Clear();
        data.CopyTo(fields);
        return CheckStream(wantedStream, opcode, fields);
    }

    /// <summary>The <c>BOF</c>'s type and length; a position before the stream, which only damage gives, reads as its end.</summary>
    private (int Opcode, int Length) ReadBofHeader(long start)
    {
        ReadOnlySpan<byte> header = HeaderAt(start);
        if (header.Length < 2)
        {
            throw BofError("Expected BOF record; met end of file");
        }

        int opcode = XlsBytes.UInt16(header);
        if (!IsBof(opcode))
        {
            throw BofError($"Expected BOF record; found {PythonBytes.Repr(XlsBytes.Slice(bytes, start, 8).ToArray())}");
        }

        if (header.Length < 4)
        {
            throw BofError("Incomplete BOF record[1]; met end of file");
        }

        int length = XlsBytes.UInt16(header[2..]);
        return length is >= 4 and <= 20
            ? (opcode, length)
            : throw BofError(string.Create(CultureInfo.InvariantCulture, $"Invalid length ({length}) for BOF record type 0x{opcode:x4}"));
    }

    private ReadOnlySpan<byte> HeaderAt(long start) => start < 0 ? [] : XlsBytes.Slice(bytes, start, 4);

    private static int CheckStream(int wantedStream, int opcode, ReadOnlySpan<byte> fields)
    {
        int version2 = XlsBytes.UInt16(fields);
        int stream = XlsBytes.UInt16(fields[2..]);
        (int build, int year) = opcode == 0x0809 ? (XlsBytes.UInt16(fields[4..]), XlsBytes.UInt16(fields[6..])) : (0, 0);
        int version = opcode == 0x0809 ? VersionFrom(version2, build, year) : OldVersionFrom(opcode, stream);
        return IsWanted(wantedStream, stream, version) ? version : throw UnwantedStream(opcode, version2, stream, build, year, version);
    }

    /// <summary>The version a <c>BOF</c> record before BIFF5 names by its type; a BIFF4 one may begin a workbook.</summary>
    private static int OldVersionFrom(int opcode, int stream) =>
        opcode == 0x0409 && stream == WorkspaceStream ? ExcelFourWorkbookVersion : OldVersions[opcode >> 8];

    private static PythonException UnwantedStream(int opcode, int version2, int stream, int build, int year, int version) =>
        version >= 50 && stream == WorkspaceStream
            ? BofError("Workspace file -- no spreadsheet data")
            : BofError(string.Create(CultureInfo.InvariantCulture, $"BOF not workbook/worksheet: op=0x{opcode:x4} vers=0x{version2:x4} strm=0x{stream:x4} build={build} year={year} -> BIFF{version}"));

    private static bool IsWanted(int wantedStream, int stream, int version) =>
        stream == wantedStream
        || (version == ExcelFourWorkbookVersion && wantedStream == GlobalsStream)
        || (version < 50 && stream == WorksheetStream);

    private static int VersionFrom(int version2, int build, int year) => version2 switch
    {
        0x0600 => 80,
        0x0500 => IsExcelFive(build, year) ? 50 : 70,
        _ => ThirdPartyVersions.GetValueOrDefault(version2),
    };

    private static bool IsExcelFive(int build, int year) => year < 1994 || build is 2412 or 3218 or 3321;

    private static PythonException BofError(string message) => XlsErrors.Xlrd("Unsupported format, or corrupt file: " + message);
}
