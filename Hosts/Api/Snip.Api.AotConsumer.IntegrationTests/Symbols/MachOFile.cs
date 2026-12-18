using System.Buffers.Binary;
using System.Text;

namespace Snip.Api.AotConsumer.Symbols;

/// <summary>A section of a Mach-O file.</summary>
/// <param name="Address">The section's virtual address.</param>
/// <param name="Size">The section's size.</param>
/// <param name="Flags">The section flags.</param>
internal sealed record MachOSection(ulong Address, ulong Size, uint Flags);

/// <summary>A thin little-endian 64-bit Mach-O file (what Native AOT writes for osx-x64 and osx-arm64, and what a dSYM's DWARF file is), read by its load commands.</summary>
internal sealed class MachOFile
{
    private const uint Magic64 = 0xFEEDFACF;
    private const uint LcSymtab = 0x2;
    private const uint LcSegment64 = 0x19;
    private const uint LcUuid = 0x1B;
    private const uint SectionInstructions = 0x80000000 | 0x400;

    private readonly List<(uint Command, int Offset)> _commands = [];

    private MachOFile(byte[] data) => Data = data;

    /// <summary>Gets the file's bytes.</summary>
    public byte[] Data { get; }

    /// <summary>Parses the header and the load command list.</summary>
    /// <param name="data">The file's bytes.</param>
    /// <returns>The file.</returns>
    /// <exception cref="InvalidDataException">The bytes are not a thin 64-bit little-endian Mach-O file.</exception>
    public static MachOFile Parse(byte[] data)
    {
        if (data.Length < 32 || BinaryPrimitives.ReadUInt32LittleEndian(data) != Magic64)
        {
            throw new InvalidDataException("Not a thin 64-bit little-endian Mach-O file.");
        }

        MachOFile file = new(data);

        // Header: magic, cputype, cpusubtype, filetype, ncmds (u32 at 16), sizeofcmds, flags, reserved = 32 bytes.
        // Each load command starts with cmd u32 and cmdsize u32.
        int count = (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(16));
        int cursor = 32;
        for (int i = 0; i < count; i++)
        {
            file._commands.Add((BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(cursor)), cursor));
            cursor += (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(cursor + 4));
        }

        return file;
    }

    /// <summary>Gets the file offset of the 16 UUID bytes of the <c>LC_UUID</c> command, or null when there is none.</summary>
    /// <returns>The offset.</returns>
    public int? FindUuidOffset() => _commands.Where(c => c.Command == LcUuid).Select(c => (int?)(c.Offset + 8)).FirstOrDefault();

    /// <summary>Lists the sections of every segment, in the order <c>n_sect</c> numbers them.</summary>
    /// <returns>The sections.</returns>
    public IReadOnlyList<MachOSection> ReadSections()
    {
        List<MachOSection> sections = [];
        foreach ((uint _, int offset) in _commands.Where(c => c.Command == LcSegment64))
        {
            // segment_command_64: cmd, cmdsize, segname[16], vmaddr, vmsize, fileoff, filesize, maxprot, initprot, nsects (u32 at +64), flags;
            // 72 bytes, then nsects section_64 of 80 bytes: sectname[16], segname[16], addr (+32), size (+40), offset, align, reloff, nreloc, flags (+64).
            int count = (int)BinaryPrimitives.ReadUInt32LittleEndian(Data.AsSpan(offset + 64));
            for (int i = 0; i < count; i++)
            {
                int section = offset + 72 + (i * 80);
                sections.Add(new MachOSection(
                    BinaryPrimitives.ReadUInt64LittleEndian(Data.AsSpan(section + 32)),
                    BinaryPrimitives.ReadUInt64LittleEndian(Data.AsSpan(section + 40)),
                    BinaryPrimitives.ReadUInt32LittleEndian(Data.AsSpan(section + 64))));
            }
        }

        return sections;
    }

    /// <summary>
    /// Lists the symbols defined in a section. A Mach-O symbol table records no size, so a symbol's size is the
    /// distance to the next symbol in the same section (or to the section's end).
    /// </summary>
    /// <returns>The functions; empty when the file has no symbol table.</returns>
    public IReadOnlyList<NativeFunction> ReadFunctions()
    {
        int? symtab = _commands.Where(c => c.Command == LcSymtab).Select(c => (int?)c.Offset).FirstOrDefault();
        if (symtab is null)
        {
            return [];
        }

        // symtab_command: cmd, cmdsize, symoff (+8), nsyms (+12), stroff (+16), strsize.
        int symbolOffset = (int)BinaryPrimitives.ReadUInt32LittleEndian(Data.AsSpan(symtab.Value + 8));
        int symbolCount = (int)BinaryPrimitives.ReadUInt32LittleEndian(Data.AsSpan(symtab.Value + 12));
        int stringOffset = (int)BinaryPrimitives.ReadUInt32LittleEndian(Data.AsSpan(symtab.Value + 16));
        IReadOnlyList<MachOSection> sections = ReadSections();

        // nlist_64: n_strx u32, n_type u8, n_sect u8, n_desc u16, n_value u64. A defined symbol has N_SECT (0xE) in
        // n_type and none of the debugging (stab) bits.
        List<(uint Name, int Section, ulong Value)> symbols = [];
        for (int i = 0; i < symbolCount; i++)
        {
            ReadOnlySpan<byte> entry = Data.AsSpan(symbolOffset + (i * 16), 16);
            if ((entry[4] & 0xEE) == 0x0E && entry[5] >= 1 && entry[5] <= sections.Count)
            {
                symbols.Add((BinaryPrimitives.ReadUInt32LittleEndian(entry), entry[5], BinaryPrimitives.ReadUInt64LittleEndian(entry[8..])));
            }
        }

        return [.. symbols.Select(s => ToFunction(s, symbols, sections, stringOffset))];
    }

    private NativeFunction ToFunction((uint Name, int Section, ulong Value) symbol, List<(uint Name, int Section, ulong Value)> all, IReadOnlyList<MachOSection> sections, int stringOffset)
    {
        MachOSection section = sections[symbol.Section - 1];
        ulong end = all.Where(s => s.Section == symbol.Section && s.Value > symbol.Value).Select(s => s.Value).DefaultIfEmpty(section.Address + section.Size).Min();
        int begin = stringOffset + (int)symbol.Name;
        string name = Encoding.UTF8.GetString(Data.AsSpan(begin, Array.IndexOf(Data, (byte)0, begin) - begin));
        bool executable = (section.Flags & SectionInstructions) != 0;
        bool inside = symbol.Value >= section.Address && symbol.Value < section.Address + section.Size;
        return new NativeFunction(name, end > symbol.Value ? end - symbol.Value : 0, executable && inside);
    }
}
