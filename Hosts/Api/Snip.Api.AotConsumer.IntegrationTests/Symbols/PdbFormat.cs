using System.Buffers.Binary;
using System.Reflection.PortableExecutable;
using System.Text;

namespace Snip.Api.AotConsumer.Symbols;

/// <summary>
/// Windows: the PE's CodeView (RSDS) debug directory entry against the native PDB's own GUID and age.
/// </summary>
internal sealed class PdbFormat : INativeSymbolFormat
{
    private const int PdbInfoStream = 1;
    private const int DbiStream = 3;

    // PDB info stream: Version (u32), Signature (u32), Age (u32), then the 16-byte GUID.
    private const int AgeOffset = 8;
    private const int GuidOffset = 12;
    private const int DbiHeaderSize = 64;
    private const int ModuleInfoFixedSize = 64;

    /// <inheritdoc />
    public string? ReadBinaryId(byte[] binary)
    {
        using PEReader reader = new(new MemoryStream(binary, writable: false));
        foreach (DebugDirectoryEntry entry in reader.ReadDebugDirectory())
        {
            if (entry.Type == DebugDirectoryEntryType.CodeView)
            {
                CodeViewDebugDirectoryData data = reader.ReadCodeViewDebugDirectoryData(entry);
                return Format(data.Guid, (uint)data.Age);
            }
        }

        return null;
    }

    /// <inheritdoc />
    public string? ReadSymbolId(byte[] symbols)
    {
        byte[] info = MsfFile.Parse(symbols).ReadStream(PdbInfoStream);
        return Format(new Guid(info.AsSpan(GuidOffset, 16)), BinaryPrimitives.ReadUInt32LittleEndian(info.AsSpan(AgeOffset)));
    }

    /// <inheritdoc />
    public int SymbolIdOffset(byte[] symbols) => MsfFile.Parse(symbols).FileOffset(PdbInfoStream, GuidOffset);

    /// <inheritdoc />
    public IReadOnlyList<NativeFunction> ReadFunctions(byte[] binary, byte[] symbols)
    {
        using PEReader reader = new(new MemoryStream(binary, writable: false));
        SectionInfo[] sections =
        [
            .. reader.PEHeaders.SectionHeaders.Select(s => new SectionInfo((ulong)s.VirtualSize, s.SectionCharacteristics.HasFlag(SectionCharacteristics.MemExecute))),
        ];
        return ReadFunctions(symbols, sections);
    }

    /// <summary>Lists the procedure records of every module of a PDB.</summary>
    /// <param name="symbols">The PDB's bytes.</param>
    /// <param name="sections">The binary's sections, in order; a record's segment is a 1-based index into them.</param>
    /// <returns>The functions.</returns>
    public static IReadOnlyList<NativeFunction> ReadFunctions(byte[] symbols, IReadOnlyList<SectionInfo> sections)
    {
        MsfFile msf = MsfFile.Parse(symbols);
        byte[] dbi = msf.ReadStream(DbiStream);

        // DBI header: ModInfoSize is the i32 at offset 24; the module substream follows the 64-byte header.
        int modulesSize = BinaryPrimitives.ReadInt32LittleEndian(dbi.AsSpan(24));
        List<NativeFunction> functions = [];
        int cursor = DbiHeaderSize;
        int end = DbiHeaderSize + modulesSize;
        while (cursor < end)
        {
            // Module info: the stream number of its symbols is the u16 at +34, their byte size the u32 at +36.
            ushort stream = BinaryPrimitives.ReadUInt16LittleEndian(dbi.AsSpan(cursor + 34));
            uint symbolBytes = BinaryPrimitives.ReadUInt32LittleEndian(dbi.AsSpan(cursor + 36));
            cursor += ModuleInfoFixedSize;
            cursor = SkipCString(dbi, SkipCString(dbi, cursor));
            cursor = (cursor + 3) & ~3;
            if (stream != ushort.MaxValue && symbolBytes > 4)
            {
                AddProcedures(msf.ReadStream(stream), (int)symbolBytes, sections, functions);
            }
        }

        return functions;
    }

    private static string Format(Guid guid, uint age) => $"{guid:D} age {age}";

    private static int SkipCString(byte[] data, int start) => Array.IndexOf(data, (byte)0, start) + 1;

    private static void AddProcedures(byte[] stream, int symbolBytes, IReadOnlyList<SectionInfo> sections, List<NativeFunction> functions)
    {
        // The stream starts with a u32 signature (4 = CodeView C13); records follow, each u16 length (not counting
        // itself) and u16 kind.
        int cursor = 4;
        while (cursor + 4 <= symbolBytes)
        {
            int length = BinaryPrimitives.ReadUInt16LittleEndian(stream.AsSpan(cursor));
            ushort kind = BinaryPrimitives.ReadUInt16LittleEndian(stream.AsSpan(cursor + 2));
            if (kind is 0x1110 or 0x110F or 0x1147 or 0x1146)
            {
                // S_GPROC32 / S_LPROC32 (and _ID forms), after the kind: parent, end, next, CodeSize (+12), DbgStart,
                // DbgEnd, type, Offset (+28), Segment u16 (+32), flags u8, then the name.
                int body = cursor + 4;
                uint codeSize = BinaryPrimitives.ReadUInt32LittleEndian(stream.AsSpan(body + 12));
                uint offset = BinaryPrimitives.ReadUInt32LittleEndian(stream.AsSpan(body + 28));
                int segment = BinaryPrimitives.ReadUInt16LittleEndian(stream.AsSpan(body + 32));
                string name = Encoding.UTF8.GetString(stream.AsSpan(body + 35, Array.IndexOf(stream, (byte)0, body + 35) - (body + 35)));
                bool inside = segment >= 1 && segment <= sections.Count && sections[segment - 1].Executable && offset + (ulong)codeSize <= sections[segment - 1].Size;
                functions.Add(new NativeFunction(name, codeSize, inside));
            }

            cursor += 2 + length;
        }
    }
}
