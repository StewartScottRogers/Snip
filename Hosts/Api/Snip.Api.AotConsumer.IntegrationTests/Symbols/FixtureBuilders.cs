using System.Buffers.Binary;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text;

namespace Snip.Api.AotConsumer.Symbols;

/// <summary>Builds the smallest valid binaries and symbol files of each platform, so every format is covered on every CI OS.</summary>
internal static class FixtureBuilders
{
    /// <summary>The identity every fixture binary carries: sixteen bytes.</summary>
    public static readonly byte[] Id = [0x10, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18, 0x19, 0x1A, 0x1B, 0x1C, 0x1D, 0x1E, 0x1F];

    /// <summary>A PE with a CodeView debug directory entry.</summary>
    /// <param name="guid">The PDB GUID.</param>
    /// <param name="includeDebugDirectory">False for a PE with no debug directory.</param>
    /// <returns>The PE's bytes.</returns>
    public static byte[] Pe(Guid guid, bool includeDebugDirectory = true)
    {
        MetadataBuilder metadata = new();
        metadata.AddModule(0, metadata.GetOrAddString("m"), metadata.GetOrAddGuid(Guid.NewGuid()), default, default);
        metadata.AddAssembly(metadata.GetOrAddString("m"), new Version(1, 0, 0, 0), default, default, 0, AssemblyHashAlgorithm.None);
        metadata.AddTypeDefinition(0, default, metadata.GetOrAddString("<Module>"), default, MetadataTokens.FieldDefinitionHandle(1), MetadataTokens.MethodDefinitionHandle(1));
        DebugDirectoryBuilder debug = new();
        if (includeDebugDirectory)
        {
            // Age 1 and portablePdbVersion 0: an RSDS entry that points at a Windows (MSF) PDB.
            debug.AddCodeViewEntry("m.pdb", new BlobContentId(guid, 0x1234), 0);
        }

        ManagedPEBuilder builder = new(PEHeaderBuilder.CreateLibraryHeader(), new MetadataRootBuilder(metadata), new BlobBuilder(), debugDirectoryBuilder: debug);
        BlobBuilder blob = new();
        builder.Serialize(blob);
        return blob.ToArray();
    }

    /// <summary>A Multi-Stream File with a PDB info stream, a DBI stream and one module symbol stream holding one procedure.</summary>
    /// <param name="guid">The GUID.</param>
    /// <param name="age">The age.</param>
    /// <param name="procedure">The procedure name.</param>
    /// <param name="codeSize">The procedure's code size.</param>
    /// <param name="segment">The procedure's 1-based segment.</param>
    /// <param name="offset">The procedure's offset in the segment.</param>
    /// <returns>The file's bytes.</returns>
    public static byte[] Pdb(Guid guid, uint age, string procedure, uint codeSize, ushort segment, uint offset)
    {
        byte[] info = new byte[28];
        BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(0), 20000404);
        BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(8), age);
        guid.TryWriteBytes(info.AsSpan(12));

        byte[] name = Encoding.UTF8.GetBytes(procedure + "\0");
        byte[] record = new byte[4 + 35 + name.Length];
        BinaryPrimitives.WriteUInt16LittleEndian(record, (ushort)(record.Length - 2));
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(2), 0x1110);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(4 + 12), codeSize);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(4 + 28), offset);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(4 + 32), segment);
        name.CopyTo(record, 4 + 35);
        byte[] end = [0x02, 0x00, 0x06, 0x00];
        byte[] symbols = [.. new byte[] { 4, 0, 0, 0 }, .. end, .. record];

        byte[] moduleNames = Encoding.ASCII.GetBytes("m.obj\0m.obj\0\0\0\0");
        byte[] module = new byte[64 + 12];
        BinaryPrimitives.WriteUInt16LittleEndian(module.AsSpan(34), 4);
        BinaryPrimitives.WriteUInt32LittleEndian(module.AsSpan(36), (uint)symbols.Length);
        moduleNames.AsSpan(0, 12).CopyTo(module.AsSpan(64));
        byte[] dbi = new byte[64 + module.Length];
        BinaryPrimitives.WriteInt32LittleEndian(dbi.AsSpan(24), module.Length);
        module.CopyTo(dbi, 64);

        return Msf([[], info, [], dbi, symbols]);
    }

    /// <summary>A little-endian ELF64 with a build-id note, a text section and a symbol table.</summary>
    /// <param name="id">The build-id bytes.</param>
    /// <param name="function">The function symbol's name.</param>
    /// <param name="size">The function's size.</param>
    /// <param name="section">The function's section index (1 is the executable text section, 2 the note).</param>
    /// <returns>The file's bytes.</returns>
    public static byte[] Elf(byte[] id, string function, ulong size, ushort section)
    {
        byte[] note = new byte[16 + id.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(note, 4);
        BinaryPrimitives.WriteUInt32LittleEndian(note.AsSpan(4), (uint)id.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(note.AsSpan(8), 3);
        Encoding.ASCII.GetBytes("GNU\0").CopyTo(note, 12);
        id.CopyTo(note, 16);

        byte[] strtab = Encoding.ASCII.GetBytes("\0" + function + "\0");
        byte[] symtab = new byte[48];
        BinaryPrimitives.WriteUInt32LittleEndian(symtab.AsSpan(24), 1);
        symtab[28] = 0x12;
        BinaryPrimitives.WriteUInt16LittleEndian(symtab.AsSpan(30), section);
        BinaryPrimitives.WriteUInt64LittleEndian(symtab.AsSpan(32), 0x1000);
        BinaryPrimitives.WriteUInt64LittleEndian(symtab.AsSpan(40), size);

        string names = "\0.text\0.note.gnu.build-id\0.symtab\0.strtab\0.shstrtab\0";
        byte[] shstrtab = Encoding.ASCII.GetBytes(names);
        int noteOffset = 64;
        int symtabOffset = noteOffset + note.Length;
        int strtabOffset = symtabOffset + symtab.Length;
        int shstrtabOffset = strtabOffset + strtab.Length;
        int tableOffset = (shstrtabOffset + shstrtab.Length + 7) & ~7;

        byte[] file = new byte[tableOffset + (6 * 64)];
        file.AsSpan(0, 7).Clear();
        new byte[] { 0x7F, (byte)'E', (byte)'L', (byte)'F', 2, 1, 1 }.CopyTo(file, 0);
        BinaryPrimitives.WriteUInt64LittleEndian(file.AsSpan(0x28), (ulong)tableOffset);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(0x3A), 64);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(0x3C), 6);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(0x3E), 5);
        note.CopyTo(file, noteOffset);
        symtab.CopyTo(file, symtabOffset);
        strtab.CopyTo(file, strtabOffset);
        shstrtab.CopyTo(file, shstrtabOffset);

        ElfHeader(file, tableOffset, 1, names.IndexOf(".text", StringComparison.Ordinal), 8, 6, 0, 0, 0);
        ElfHeader(file, tableOffset, 2, names.IndexOf(".note.gnu", StringComparison.Ordinal), 7, 2, noteOffset, note.Length, 0);
        ElfHeader(file, tableOffset, 3, names.IndexOf(".symtab", StringComparison.Ordinal), 2, 0, symtabOffset, symtab.Length, 4);
        ElfHeader(file, tableOffset, 4, names.IndexOf(".strtab", StringComparison.Ordinal), 3, 0, strtabOffset, strtab.Length, 0);
        ElfHeader(file, tableOffset, 5, names.IndexOf(".shstrtab", StringComparison.Ordinal), 3, 0, shstrtabOffset, shstrtab.Length, 0);
        return file;
    }

    /// <summary>A thin 64-bit Mach-O with a text section, an <c>LC_UUID</c> and a symbol table of one defined symbol.</summary>
    /// <param name="uuid">The UUID bytes.</param>
    /// <param name="symbol">The symbol's name.</param>
    /// <param name="value">The symbol's address.</param>
    /// <param name="executable">Whether the text section is marked as holding instructions.</param>
    /// <returns>The file's bytes.</returns>
    public static byte[] MachO(byte[] uuid, string symbol, ulong value, bool executable = true)
    {
        byte[] strings = Encoding.ASCII.GetBytes("\0" + symbol + "\0");
        byte[] file = new byte[32 + 152 + 24 + 24 + 16 + strings.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(file, 0xFEEDFACF);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(16), 3);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(20), 152 + 24 + 24);

        int segment = 32;
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(segment), 0x19);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(segment + 4), 152);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(segment + 64), 1);
        int section = segment + 72;
        BinaryPrimitives.WriteUInt64LittleEndian(file.AsSpan(section + 32), 0x1000);
        BinaryPrimitives.WriteUInt64LittleEndian(file.AsSpan(section + 40), 0x100);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(section + 64), executable ? 0x80000400u : 0u);

        int uuidCommand = segment + 152;
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(uuidCommand), 0x1B);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(uuidCommand + 4), 24);
        uuid.CopyTo(file, uuidCommand + 8);

        int symtab = uuidCommand + 24;
        int symbols = symtab + 24;
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(symtab), 0x2);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(symtab + 4), 24);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(symtab + 8), (uint)symbols);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(symtab + 12), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(symtab + 16), (uint)(symbols + 16));
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(symtab + 20), (uint)strings.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(symbols), 1);
        file[symbols + 4] = 0x0F;
        file[symbols + 5] = 1;
        BinaryPrimitives.WriteUInt64LittleEndian(file.AsSpan(symbols + 8), value);
        strings.CopyTo(file, symbols + 16);
        return file;
    }

    private static byte[] Msf(byte[][] streams)
    {
        const int blockSize = 512;
        int next = 3;
        List<uint>[] blocks = [.. streams.Select(_ => new List<uint>())];
        for (int i = 0; i < streams.Length; i++)
        {
            for (int b = 0; b < (streams[i].Length + blockSize - 1) / blockSize; b++)
            {
                blocks[i].Add((uint)next++);
            }
        }

        List<byte> directory = [.. BitConverter.GetBytes((uint)streams.Length)];
        directory.AddRange(streams.SelectMany(s => BitConverter.GetBytes((uint)s.Length)));
        directory.AddRange(blocks.SelectMany(l => l).SelectMany(BitConverter.GetBytes));
        int directoryBlock = next++;
        int mapBlock = next++;

        byte[] file = new byte[next * blockSize];
        Encoding.ASCII.GetBytes("Microsoft C/C++ MSF 7.00\r\n\u001aDS\0\0\0").CopyTo(file, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(32), blockSize);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(36), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(40), (uint)next);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(44), (uint)directory.Count);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(52), (uint)mapBlock);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(mapBlock * blockSize), (uint)directoryBlock);
        directory.CopyTo(file, directoryBlock * blockSize);
        for (int i = 0; i < streams.Length; i++)
        {
            for (int b = 0; b < blocks[i].Count; b++)
            {
                int length = Math.Min(blockSize, streams[i].Length - (b * blockSize));
                Array.Copy(streams[i], b * blockSize, file, blocks[i][b] * blockSize, length);
            }
        }

        return file;
    }

    private static void ElfHeader(byte[] file, int table, int index, int name, uint type, ulong flags, int offset, int size, uint link)
    {
        Span<byte> header = file.AsSpan(table + (index * 64), 64);
        BinaryPrimitives.WriteUInt32LittleEndian(header, (uint)name);
        BinaryPrimitives.WriteUInt32LittleEndian(header[4..], type);
        BinaryPrimitives.WriteUInt64LittleEndian(header[8..], flags);
        BinaryPrimitives.WriteUInt64LittleEndian(header[24..], (ulong)offset);
        BinaryPrimitives.WriteUInt64LittleEndian(header[32..], (ulong)size);
        BinaryPrimitives.WriteUInt32LittleEndian(header[40..], link);
    }
}
