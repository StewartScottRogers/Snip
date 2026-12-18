using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.Json;

namespace Snip.Api.Debugging;

/// <summary>Reads packages the way a debugger does: assemblies by PEReader, PDBs by MetadataReader, no package.</summary>
internal static class PackageReaders
{
    /// <summary>The Source Link custom debug information kind.</summary>
    public static readonly Guid SourceLinkKind = new("CC110556-A091-4D38-9FEC-25AB9A351A6A");

    public static byte[] ReadEntry(ZipArchiveEntry entry)
    {
        using Stream stream = entry.Open();
        using MemoryStream memory = new();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    /// <summary>The managed assemblies in a .nupkg: entry name to bytes.</summary>
    public static Dictionary<string, byte[]> ManagedAssemblies(string nupkg)
    {
        Dictionary<string, byte[]> assemblies = new(StringComparer.OrdinalIgnoreCase);
        using ZipArchive zip = ZipFile.OpenRead(nupkg);
        foreach (ZipArchiveEntry entry in zip.Entries.Where(e => e.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)))
        {
            byte[] bytes = ReadEntry(entry);
            using PEReader pe = new(new MemoryStream(bytes));
            if (pe.HasMetadata)
            {
                assemblies[entry.FullName] = bytes;
            }
        }

        return assemblies;
    }

    /// <summary>The CodeView entry of an assembly: the PDB's file name and the id (GUID and stamp) it must match.</summary>
    public static (string PdbName, Guid Guid, uint Stamp, bool IsPortable) CodeView(byte[] assembly)
    {
        using PEReader pe = new(new MemoryStream(assembly));
        DebugDirectoryEntry entry = pe.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.CodeView);
        CodeViewDebugDirectoryData data = pe.ReadCodeViewDebugDirectoryData(entry);
        return (Path.GetFileName(data.Path.Replace('\\', '/')), data.Guid, entry.Stamp, entry.IsPortableCodeView);
    }

    /// <summary>The PDB that sits beside an assembly's entry in a .snupkg, by the name its CodeView entry gives.</summary>
    public static byte[]? FindPdb(ZipArchive snupkg, string assemblyEntry, string pdbName)
    {
        string folder = assemblyEntry.Contains('/') ? assemblyEntry[..(assemblyEntry.LastIndexOf('/') + 1)] : string.Empty;
        ZipArchiveEntry? entry = snupkg.Entries.FirstOrDefault(e => string.Equals(e.FullName, folder + pdbName, StringComparison.OrdinalIgnoreCase));
        return entry is null ? null : ReadEntry(entry);
    }

    public static (Guid Guid, uint Stamp) PdbId(MetadataReader pdb)
    {
        byte[] id = pdb.DebugMetadataHeader!.Id.ToArray();
        return (new Guid(id.AsSpan(0, 16)), BitConverter.ToUInt32(id, 16));
    }

    /// <summary>The Source Link JSON of a PDB, or null.</summary>
    public static string? SourceLinkJson(MetadataReader pdb)
    {
        foreach (CustomDebugInformationHandle handle in pdb.GetCustomDebugInformation(EntityHandle.ModuleDefinition))
        {
            CustomDebugInformation information = pdb.GetCustomDebugInformation(handle);
            if (pdb.GetGuid(information.Kind) == SourceLinkKind)
            {
                return System.Text.Encoding.UTF8.GetString(pdb.GetBlobBytes(information.Value));
            }
        }

        return null;
    }

    /// <summary>The Source Link "documents" map: file pattern (with at most one *) to URL pattern.</summary>
    public static Dictionary<string, string> SourceLinkMap(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        Dictionary<string, string> map = [];
        foreach (JsonProperty property in document.RootElement.GetProperty("documents").EnumerateObject())
        {
            map[property.Name] = property.Value.GetString()!;
        }

        return map;
    }

    /// <summary>Maps a document path through a Source Link map, as a debugger does, or null when no pattern fits.</summary>
    public static string? Resolve(Dictionary<string, string> map, string document)
    {
        foreach ((string pattern, string url) in map)
        {
            int star = pattern.IndexOf('*', StringComparison.Ordinal);
            if (star < 0)
            {
                if (string.Equals(pattern, document, StringComparison.Ordinal))
                {
                    return url;
                }

                continue;
            }

            string prefix = pattern[..star];
            if (document.StartsWith(prefix, StringComparison.Ordinal))
            {
                return url.Replace("*", document[prefix.Length..].Replace('\\', '/'), StringComparison.Ordinal);
            }
        }

        return null;
    }

    /// <summary>The name of every document a PDB lists.</summary>
    public static List<string> DocumentNames(MetadataReader pdb)
    {
        List<string> names = [];
        foreach (DocumentHandle handle in pdb.Documents)
        {
            names.Add(DocumentName(pdb, pdb.GetDocument(handle).Name));
        }

        return names;
    }

    public static string DocumentName(MetadataReader pdb, DocumentNameBlobHandle handle)
    {
        BlobReader reader = pdb.GetBlobReader(handle);
        char separator = (char)reader.ReadByte();
        System.Text.StringBuilder name = new();
        bool first = true;
        while (reader.RemainingBytes > 0)
        {
            if (!first)
            {
                name.Append(separator);
            }

            first = false;
            int part = reader.ReadCompressedInteger();
            if (part != 0)
            {
                BlobReader partReader = pdb.GetBlobReader(MetadataTokens.BlobHandle(part));
                name.Append(partReader.ReadUTF8(partReader.Length));
            }
        }

        return name.ToString();
    }
}
