using System.Buffers.Binary;
using System.Text;

namespace Snip.Api.AotConsumer.Symbols;

/// <summary>One section header of an ELF file.</summary>
/// <param name="Name">The section name.</param>
/// <param name="Type">The <c>sh_type</c>.</param>
/// <param name="Flags">The <c>sh_flags</c>.</param>
/// <param name="Offset">The file offset of the section's contents.</param>
/// <param name="Size">The size of the section.</param>
/// <param name="Link">The <c>sh_link</c> (a symbol table's string table).</param>
internal sealed record ElfSection(string Name, uint Type, ulong Flags, long Offset, long Size, uint Link);

/// <summary>A little-endian 64-bit ELF file (what Native AOT writes for linux-x64 and linux-arm64), read section by section.</summary>
internal sealed class ElfFile
{
    /// <summary>The section flag for executable instructions.</summary>
    public const ulong ExecInstr = 4;

    private const uint SymtabType = 2;
    private const int SymbolSize = 24;

    private ElfFile(byte[] data, IReadOnlyList<ElfSection> sections)
    {
        Data = data;
        Sections = sections;
    }

    /// <summary>Gets the file's bytes.</summary>
    public byte[] Data { get; }

    /// <summary>Gets the section headers, in order.</summary>
    public IReadOnlyList<ElfSection> Sections { get; }

    /// <summary>Parses the ELF header and the section headers.</summary>
    /// <param name="data">The file's bytes.</param>
    /// <returns>The file.</returns>
    /// <exception cref="InvalidDataException">The bytes are not a little-endian ELF64 file.</exception>
    public static ElfFile Parse(byte[] data)
    {
        if (data.Length < 64 || data[0] != 0x7F || data[1] != (byte)'E' || data[2] != (byte)'L' || data[3] != (byte)'F' || data[4] != 2 || data[5] != 1)
        {
            throw new InvalidDataException("Not a little-endian ELF64 file.");
        }

        // e_shoff (u64 at 0x28), e_shentsize (u16 at 0x3A), e_shnum (u16 at 0x3C), e_shstrndx (u16 at 0x3E).
        long sectionTable = (long)BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(0x28));
        int entrySize = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3A));
        int count = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3C));
        int nameTable = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(0x3E));

        // Section header: name u32, type u32, flags u64, addr u64, offset u64, size u64, link u32, info u32, ...
        long nameTableOffset = (long)BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan((int)(sectionTable + (nameTable * entrySize) + 24)));
        List<ElfSection> sections = [];
        for (int i = 0; i < count; i++)
        {
            ReadOnlySpan<byte> header = data.AsSpan((int)(sectionTable + (i * entrySize)), entrySize);
            uint nameIndex = BinaryPrimitives.ReadUInt32LittleEndian(header);
            sections.Add(new ElfSection(
                ReadCString(data, nameTableOffset + nameIndex),
                BinaryPrimitives.ReadUInt32LittleEndian(header[4..]),
                BinaryPrimitives.ReadUInt64LittleEndian(header[8..]),
                (long)BinaryPrimitives.ReadUInt64LittleEndian(header[24..]),
                (long)BinaryPrimitives.ReadUInt64LittleEndian(header[32..]),
                BinaryPrimitives.ReadUInt32LittleEndian(header[40..])));
        }

        return new ElfFile(data, sections);
    }

    /// <summary>Finds the contents of the GNU build-id note.</summary>
    /// <returns>The file offset and length of the id bytes, or null when the file has no such note.</returns>
    public (int Offset, int Length)? FindBuildId()
    {
        ElfSection? note = Sections.FirstOrDefault(s => s.Name == ".note.gnu.build-id");
        if (note is null || note.Size < 16)
        {
            return null;
        }

        // Note: namesz u32, descsz u32, type u32, the name padded to 4 bytes ("GNU\0"), then the descriptor.
        int nameSize = (int)BinaryPrimitives.ReadUInt32LittleEndian(Data.AsSpan((int)note.Offset));
        int descriptorSize = (int)BinaryPrimitives.ReadUInt32LittleEndian(Data.AsSpan((int)note.Offset + 4));
        int descriptor = (int)note.Offset + 12 + ((nameSize + 3) & ~3);
        return descriptorSize == 0 ? null : (descriptor, descriptorSize);
    }

    /// <summary>Lists the function symbols of the symbol table.</summary>
    /// <returns>The functions; empty when the file has no symbol table.</returns>
    public IReadOnlyList<NativeFunction> ReadFunctions()
    {
        ElfSection? symtab = Sections.FirstOrDefault(s => s.Type == SymtabType);
        if (symtab is null)
        {
            return [];
        }

        long names = Sections[(int)symtab.Link].Offset;
        List<NativeFunction> functions = [];
        for (long cursor = symtab.Offset; cursor + SymbolSize <= symtab.Offset + symtab.Size; cursor += SymbolSize)
        {
            // Elf64_Sym: st_name u32, st_info u8, st_other u8, st_shndx u16, st_value u64, st_size u64.
            ReadOnlySpan<byte> symbol = Data.AsSpan((int)cursor, SymbolSize);
            int section = BinaryPrimitives.ReadUInt16LittleEndian(symbol[6..]);
            if ((symbol[4] & 0xF) == 2)
            {
                bool executable = section > 0 && section < Sections.Count && (Sections[section].Flags & ExecInstr) != 0;
                string name = ReadCString(Data, names + BinaryPrimitives.ReadUInt32LittleEndian(symbol));
                functions.Add(new NativeFunction(name, BinaryPrimitives.ReadUInt64LittleEndian(symbol[16..]), executable));
            }
        }

        return functions;
    }

    private static string ReadCString(byte[] data, long start)
    {
        int begin = (int)start;
        return Encoding.UTF8.GetString(data.AsSpan(begin, Array.IndexOf(data, (byte)0, begin) - begin));
    }
}
